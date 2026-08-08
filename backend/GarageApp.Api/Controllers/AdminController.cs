using GarageApp.Api.Data;
using GarageApp.Api.DTOs;
using GarageApp.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GarageApp.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;

    /// <summary>GET /api/admin/stats - the counters from spec section 39.</summary>
    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> Stats()
    {
        var today = DateTime.UtcNow.Date;

        var stats = new AdminStatsDto
        {
            TotalGarages = await _db.Garages.CountAsync(),
            ActiveGarages = await _db.Garages.CountAsync(g => g.IsActive && g.IsApproved),
            TotalCustomers = await _db.Users.CountAsync(u => u.Role == UserRole.Customer),
            TodaysBookings = await _db.Bookings.CountAsync(b => b.BookedAt >= today),
            ActiveServices = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.ENGAGED),
            CompletedServices = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.SERVICE_COMPLETED),
            AverageRating = await _db.Reviews.AnyAsync() ? Math.Round(await _db.Reviews.AverageAsync(r => r.Rating), 2) : 0
        };

        return Ok(stats);
    }

    /// <summary>GET /api/admin/garages - all garages including pending approval.</summary>
    [HttpGet("garages")]
    public async Task<ActionResult<List<AdminGarageRowDto>>> Garages([FromQuery] bool? pendingOnly = false)
    {
        var query = _db.Garages.Include(g => g.Owner).AsQueryable();
        if (pendingOnly == true) query = query.Where(g => !g.IsApproved);

        var rows = await query.Select(g => new AdminGarageRowDto
        {
            GarageId = g.GarageId,
            GarageName = g.GarageName,
            OwnerName = g.Owner!.Name,
            City = g.City,
            IsApproved = g.IsApproved,
            IsActive = g.IsActive,
            IsOpen = g.IsOpen,
            AverageRating = g.AverageRating,
            CompletedServices = g.CompletedServices
        }).ToListAsync();

        return Ok(rows);
    }

    /// <summary>POST /api/admin/garages/{id}/approve</summary>
    [HttpPost("garages/{garageId}/approve")]
    public async Task<IActionResult> Approve(int garageId)
    {
        var garage = await _db.Garages.FindAsync(garageId);
        if (garage == null) return NotFound();

        var slotCount = await _db.GarageSlots.CountAsync(s => s.GarageId == garageId);
        if (slotCount != 4)
            return BadRequest("Garage does not have exactly 4 slots and cannot be approved.");

        garage.IsApproved = true;
        await _db.SaveChangesAsync();
        return Ok(new { garage.GarageId, garage.IsApproved });
    }

    /// <summary>POST /api/admin/garages/{id}/disable</summary>
    [HttpPost("garages/{garageId}/disable")]
    public async Task<IActionResult> Disable(int garageId)
    {
        var garage = await _db.Garages.FindAsync(garageId);
        if (garage == null) return NotFound();

        garage.IsActive = false;
        await _db.SaveChangesAsync();
        return Ok(new { garage.GarageId, garage.IsActive });
    }

    /// <summary>POST /api/admin/garages/{id}/enable</summary>
    [HttpPost("garages/{garageId}/enable")]
    public async Task<IActionResult> Enable(int garageId)
    {
        var garage = await _db.Garages.FindAsync(garageId);
        if (garage == null) return NotFound();

        garage.IsActive = true;
        await _db.SaveChangesAsync();
        return Ok(new { garage.GarageId, garage.IsActive });
    }

    /// <summary>GET /api/admin/users</summary>
    [HttpGet("users")]
    public async Task<ActionResult<List<AdminUserRowDto>>> Users()
    {
        var users = await _db.Users.Select(u => new AdminUserRowDto
        {
            UserId = u.UserId,
            Name = u.Name,
            Email = u.Email,
            Phone = u.Phone,
            Role = u.Role.ToString(),
            IsActive = u.IsActive
        }).ToListAsync();

        return Ok(users);
    }

    /// <summary>POST /api/admin/users/{id}/disable - e.g. for abuse/fraud.</summary>
    [HttpPost("users/{userId}/disable")]
    public async Task<IActionResult> DisableUser(int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound();
        user.IsActive = false;
        await _db.SaveChangesAsync();
        return Ok(new { user.UserId, user.IsActive });
    }

    /// <summary>GET /api/admin/bookings - recent bookings across the whole platform.</summary>
    [HttpGet("bookings")]
    public async Task<ActionResult<List<AdminBookingRowDto>>> Bookings([FromQuery] int take = 50)
    {
        var rows = await _db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Garage)
            .OrderByDescending(b => b.BookedAt)
            .Take(take)
            .Select(b => new AdminBookingRowDto
            {
                BookingId = b.BookingId,
                BookingNumber = b.BookingNumber,
                CustomerName = b.Customer!.Name,
                GarageName = b.Garage!.GarageName,
                Status = b.Status.ToString(),
                BookedAt = b.BookedAt
            }).ToListAsync();

        return Ok(rows);
    }
}
