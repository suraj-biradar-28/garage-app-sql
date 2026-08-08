using GarageApp.Api.Data;
using GarageApp.Api.DTOs;
using GarageApp.Api.Models;
using GarageApp.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageApp.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;

    public AuthController(AppDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(RegisterRequest req)
    {
        if (await _db.Users.AnyAsync(u => u.Email == req.Email))
            return Conflict("Email already registered.");

        if (!Enum.TryParse<UserRole>(req.Role, true, out var role))
            role = UserRole.Customer;

        var user = new User
        {
            Name = req.Name,
            Phone = req.Phone,
            Email = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = role
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(new AuthResponseDto
        {
            Token = _tokens.CreateToken(user),
            UserId = user.UserId,
            Name = user.Name,
            Role = user.Role.ToString()
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequest req)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized("Invalid credentials.");
        if (!user.IsActive) return Unauthorized("Account disabled.");

        return Ok(new AuthResponseDto
        {
            Token = _tokens.CreateToken(user),
            UserId = user.UserId,
            Name = user.Name,
            Role = user.Role.ToString()
        });
    }
}
