# Multi-stage build: SDK image compiles the app, then only the compiled output
# ships in the final runtime image (much smaller, no build tools in production).

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY GarageApp.Api/GarageApp.Api.csproj GarageApp.Api/
RUN dotnet restore GarageApp.Api/GarageApp.Api.csproj

COPY GarageApp.Api/ GarageApp.Api/
WORKDIR /src/GarageApp.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Render sets PORT at runtime and routes traffic to it - Program.cs reads this
# env var and binds Kestrel accordingly. This EXPOSE is documentation only,
# it doesn't itself change what port the app listens on.
EXPOSE 8080

ENTRYPOINT ["dotnet", "GarageApp.Api.dll"]
