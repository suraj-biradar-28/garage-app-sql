using GarageApp.Api.Data;
using GarageApp.Api.DTOs;
using GarageApp.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GarageApp.Api.Controllers;

[ApiController]
[Route("api/garages")]
[Authorize]
public class CallsController : ControllerBase
{
    private readonly AppDbContext _db;
    public CallsController(AppDbContext db) => _db = db;

    /// <summary>
    /// POST /api/garages/{garageId}/call
    /// Records that the customer clicked CALL. This is the row that BookingsController
    /// checks for before it will allow a booking - the call-first rule lives here,
    /// server-side, not in the Angular UI state.
    /// </summary>
    [HttpPost("{garageId}/call")]
    public async Task<ActionResult<CallResponseDto>> Call(int garageId)
    {
        var customerId = GetUserId();

        var garage = await _db.Garages.FirstOrDefaultAsync(g => g.GarageId == garageId);
        if (garage == null || !garage.IsApproved || !garage.IsActive)
            return NotFound("Garage not available.");

        var call = new GarageCall
        {
            CustomerId = customerId,
            GarageId = garageId,
            CallInitiatedAt = DateTime.UtcNow,
            CallStatus = CallStatus.Initiated
        };
        _db.GarageCalls.Add(call);
        await _db.SaveChangesAsync();

        var hasCapacity = await _db.GarageSlots.AnyAsync(s => s.GarageId == garageId && s.Status == SlotStatus.FREE);

        return Ok(new CallResponseDto
        {
            CallInitiated = true,
            CanBook = garage.IsOpen && hasCapacity
        });
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}
