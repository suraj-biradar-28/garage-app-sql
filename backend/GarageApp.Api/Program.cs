using GarageApp.Api.Data;
using GarageApp.Api.Hubs;
using GarageApp.Api.Middleware;
using GarageApp.Api.Services;
using AspNetCoreRateLimit;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Render assigns a port dynamically via the PORT env var and routes external
// traffic to it - the app must listen there, not on a hardcoded port. Falls
// back to launchSettings.json ports for local dev, where PORT isn't set.
var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(renderPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{renderPort}");
}

// ---------- Services ----------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IGeoService, GeoService>();
builder.Services.AddScoped<IRankingService, RankingService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IGarageNotifier, GarageNotifier>();

builder.Services.AddSignalR();

// ---------- Request validation (spec section 40 - "Input validation" / "DTO validation") ----------
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// ---------- Rate limiting (spec section 40) ----------
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
builder.Services.Configure<IpRateLimitPolicies>(builder.Configuration.GetSection("IpRateLimitPolicies"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("AngularClient", policy =>
        policy.WithOrigins(builder.Configuration["ClientUrl"] ?? "http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };

    // Allow SignalR to receive the JWT via query string (browsers can't set headers on WS handshake).
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                context.Token = accessToken;
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Azure App Service (like most PaaS hosts) terminates HTTPS at its edge and
// forwards plain HTTP to the app - this tells ASP.NET Core to trust the
// X-Forwarded-* headers it adds, so HttpContext.Request.Scheme and the
// client IP (used by rate limiting) reflect the real values instead of
// "http" and the proxy's own internal IP.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Exception handling must wrap everything else so it can catch downstream failures.
app.UseGlobalExceptionHandling();

app.UseIpRateLimiting();

// Only force an HTTPS redirect for local `dotnet run` - in Production, the
// hosting platform's edge proxy already handles HTTPS, and redirecting again
// here would create a loop.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("AngularClient");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<GarageHub>("/hubs/garage");

app.Run();
