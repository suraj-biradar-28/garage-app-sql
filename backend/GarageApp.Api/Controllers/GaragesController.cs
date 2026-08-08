using GarageApp.Api.Data;
using GarageApp.Api.DTOs;
using GarageApp.Api.Models;
using GarageApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GarageApp.Api.Controllers;

[ApiController]
[Route("api/garages")]
public class GaragesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IGeoService _geo;
    private readonly IRankingService _ranking;

    public GaragesController(AppDbContext db, IGeoService geo, IRankingService ranking)
    {
        _db = db;
        _geo = geo;
        _ranking = ranking;
    }

    /// <summary>
    /// GET /api/garages/nearby?latitude=..&longitude=..&radius=..
    /// Returns the top 20 ranked, eligible garages. Approved/active/open/non-full only.
    /// Never returns individual slot data - only AvailableCapacity / TotalCapacity.
    /// </summary>
    [HttpGet("nearby")]
    [Authorize] // customer must be authenticated so we can attach call/booking state
    public async Task<ActionResult<List<GarageCardDto>>> Nearby(
        [FromQuery] double latitude, [FromQuery] double longitude, [FromQuery] double radius = 15)
    {
        var customerId = GetUserId();

        var candidates = await _db.Garages
            .Where(g => g.IsApproved && g.IsActive && g.IsOpen)
            .Include(g => g.Slots)
            .ToListAsync();

        var cards = new List<GarageCardDto>();

        foreach (var g in candidates)
        {
            var distanceKm = _geo.DistanceKm(latitude, longitude, g.Latitude, g.Longitude);
            if (distanceKm > radius) continue;

            var available = g.Slots.Count(s => s.Status == SlotStatus.FREE);
            if (available <= 0) continue; // FULL garages excluded from discovery per spec section 22

            cards.Add(new GarageCardDto
            {
                GarageId = g.GarageId,
                GarageName = g.GarageName,
                CompletedServices = g.CompletedServices,
                Rating = g.AverageRating,
                AvailableCapacity = available,
                TotalCapacity = g.Slots.Count == 0 ? 4 : g.Slots.Count,
                DistanceKm = Math.Round(distanceKm, 1),
                EstimatedMinutes = _geo.EstimateMinutes(distanceKm),
                Phone = g.Phone
            });
        }

        var ranked = _ranking.RankAndTake(cards, 20);

        // Attach this customer's call/booking state to each card (server-derived, not trusted from client).
        var garageIds = ranked.Select(c => c.GarageId).ToList();

        var recentCalls = await _db.GarageCalls
            .Where(c => c.CustomerId == customerId && garageIds.Contains(c.GarageId) && c.CallStatus == CallStatus.Initiated)
            .ToListAsync();

        var activeBookings = await _db.Bookings
            .Where(b => b.CustomerId == customerId && garageIds.Contains(b.GarageId) &&
                        (b.Status == BookingStatus.BOOKED || b.Status == BookingStatus.ON_THE_WAY ||
                         b.Status == BookingStatus.ARRIVED || b.Status == BookingStatus.ENGAGED))
            .ToListAsync();

        foreach (var card in ranked)
        {
            var booking = activeBookings.FirstOrDefault(b => b.GarageId == card.GarageId);
            if (booking != null)
            {
                card.ActiveBookingId = booking.BookingId;
                card.CallInitiated = true;
                card.CanBook = false; // already booked - show TRACK, not BOOK
                continue;
            }

            var called = recentCalls.Any(c => c.GarageId == card.GarageId);
            card.CallInitiated = called;
            card.CanBook = called && !card.IsFull;
        }

        return Ok(ranked);
    }

    /// <summary>
    /// POST /api/garages - garage owner onboarding. Seeds exactly 4 GarageSlots rows
    /// (spec section 7) and starts unapproved/pending admin review (spec section 39).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "GarageOwner")]
    public async Task<ActionResult<GarageDetailDto>> Create([FromBody] CreateGarageRequest req)
    {
        var ownerId = GetUserId();

        var garage = new Garage
        {
            OwnerId = ownerId,
            GarageName = req.GarageName,
            Phone = req.Phone,
            Address = req.Address,
            City = req.City,
            State = req.State,
            Pincode = req.Pincode,
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            IsApproved = false, // must be approved by an admin before it appears in nearby search
            IsActive = true,
            IsOpen = true
        };
        _db.Garages.Add(garage);
        await _db.SaveChangesAsync(); // need GarageId before seeding slots

        // Exactly four slots, SlotNumber 1-4, all FREE - never more, never fewer.
        for (int i = 1; i <= 4; i++)
        {
            _db.GarageSlots.Add(new GarageSlot
            {
                GarageId = garage.GarageId,
                SlotNumber = i,
                Status = SlotStatus.FREE
            });
        }
        await _db.SaveChangesAsync();

        var owner = await _db.Users.FindAsync(ownerId);
        return Ok(ToDetailDto(garage, owner?.Name ?? string.Empty));
    }

    /// <summary>GET /api/garages/mine - garage owner's own garages, including unapproved/closed ones.</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "GarageOwner")]
    public async Task<ActionResult<List<GarageDetailDto>>> Mine()
    {
        var ownerId = GetUserId();
        var owner = await _db.Users.FindAsync(ownerId);
        var garages = await _db.Garages.Where(g => g.OwnerId == ownerId).ToListAsync();
        return Ok(garages.Select(g => ToDetailDto(g, owner?.Name ?? string.Empty)).ToList());
    }

    /// <summary>PATCH /api/garages/{id} - owner can update basic details and open/close the garage.</summary>
    [HttpPatch("{garageId}")]
    [Authorize(Roles = "GarageOwner")]
    public async Task<ActionResult<GarageDetailDto>> Update(int garageId, [FromBody] UpdateGarageRequest req)
    {
        var ownerId = GetUserId();
        var garage = await _db.Garages.FirstOrDefaultAsync(g => g.GarageId == garageId);
        if (garage == null) return NotFound();
        if (garage.OwnerId != ownerId) return Forbid();

        if (req.GarageName != null) garage.GarageName = req.GarageName;
        if (req.Phone != null) garage.Phone = req.Phone;
        if (req.Address != null) garage.Address = req.Address;
        if (req.IsOpen.HasValue) garage.IsOpen = req.IsOpen.Value;

        await _db.SaveChangesAsync();
        var owner = await _db.Users.FindAsync(ownerId);
        return Ok(ToDetailDto(garage, owner?.Name ?? string.Empty));
    }

    private static GarageDetailDto ToDetailDto(Garage g, string ownerName) => new()
    {
        GarageId = g.GarageId,
        GarageName = g.GarageName,
        Phone = g.Phone,
        Address = g.Address,
        City = g.City,
        State = g.State,
        Pincode = g.Pincode,
        Latitude = g.Latitude,
        Longitude = g.Longitude,
        CompletedServices = g.CompletedServices,
        AverageRating = g.AverageRating,
        IsApproved = g.IsApproved,
        IsActive = g.IsActive,
        IsOpen = g.IsOpen,
        OwnerName = ownerName,
        CreatedAt = g.CreatedAt
    };

    /// <summary>
    /// GET /api/garages/{id}/dashboard - garage-owner-only view of internal slots.
    /// </summary>
    [HttpGet("{garageId}/dashboard")]
    [Authorize(Roles = "GarageOwner")]
    public async Task<ActionResult<GarageDashboardDto>> Dashboard(int garageId)
    {
        var ownerId = GetUserId();
        var garage = await _db.Garages
            .Include(g => g.Slots).ThenInclude(s => s.CurrentBooking).ThenInclude(b => b!.Customer)
            .FirstOrDefaultAsync(g => g.GarageId == garageId);

        if (garage == null) return NotFound();
        if (garage.OwnerId != ownerId) return Forbid();

        var dto = new GarageDashboardDto
        {
            GarageId = garage.GarageId,
            GarageName = garage.GarageName,
            Slots = garage.Slots.OrderBy(s => s.SlotNumber).Select(s => new OwnerSlotDto
            {
                SlotId = s.SlotId,
                SlotNumber = s.SlotNumber,
                Status = s.Status.ToString(),
                BookingId = s.CurrentBookingId,
                CustomerName = s.CurrentBooking?.Customer?.Name,
                BookingNumber = s.CurrentBooking?.BookingNumber,
                BookingStatus = s.CurrentBooking?.Status.ToString()
            }).ToList()
        };
        dto.Available = dto.Slots.Count(s => s.Status == nameof(SlotStatus.FREE));
        dto.Engaged = dto.Slots.Count(s => s.Status == nameof(SlotStatus.ENGAGED));

        return Ok(dto);
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}
