using GarageApp.Api.Data;
using GarageApp.Api.DTOs;
using GarageApp.Api.Hubs;
using GarageApp.Api.Models;
using GarageApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GarageApp.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IGeoService _geo;
    private readonly IGarageNotifier _notifier;

    public BookingsController(AppDbContext db, IGeoService geo, IGarageNotifier notifier)
    {
        _db = db;
        _geo = geo;
        _notifier = notifier;
    }

    /// <summary>
    /// POST /api/bookings
    /// Server-side sequence (spec section 9 &amp; 31):
    ///   1. Verify a live call exists for this customer+garage.
    ///   2. Verify garage open/active/approved.
    ///   3. Find a FREE slot and reserve it inside a transaction, retrying on
    ///      concurrency conflict so two simultaneous BOOK calls can never win the same slot.
    ///   4. Create the booking, consume the call, return booking + navigation info (no slot number).
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<BookingResponseDto>> Create([FromBody] CreateBookingRequest req)
    {
        var customerId = GetUserId();

        // A customer cannot have two active bookings at once (also enforced by unique index).
        var alreadyActive = await _db.Bookings.AnyAsync(b => b.CustomerId == customerId &&
            (b.Status == BookingStatus.BOOKED || b.Status == BookingStatus.ON_THE_WAY ||
             b.Status == BookingStatus.ARRIVED || b.Status == BookingStatus.ENGAGED));
        if (alreadyActive) return Conflict("You already have an active booking.");

        var garage = await _db.Garages.FirstOrDefaultAsync(g => g.GarageId == req.GarageId);
        if (garage == null || !garage.IsApproved || !garage.IsActive)
            return NotFound("Garage not available.");
        if (!garage.IsOpen) return BadRequest("Garage is currently closed.");

        var call = await _db.GarageCalls
            .Where(c => c.CustomerId == customerId && c.GarageId == req.GarageId && c.CallStatus == CallStatus.Initiated)
            .OrderByDescending(c => c.CallInitiatedAt)
            .FirstOrDefaultAsync();
        if (call == null)
            return BadRequest("You must call the garage before booking.");

        const int maxRetries = 5;
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var freeSlot = await _db.GarageSlots
                    .Where(s => s.GarageId == req.GarageId && s.Status == SlotStatus.FREE)
                    .OrderBy(s => s.SlotNumber)
                    .FirstOrDefaultAsync();

                if (freeSlot == null)
                {
                    await tx.RollbackAsync();
                    return Conflict("Garage became full.");
                }

                var bookingNumber = $"GAR-{DateTime.UtcNow:yyyy}-{Random.Shared.Next(100000, 999999)}";

                var booking = new Booking
                {
                    BookingNumber = bookingNumber,
                    CustomerId = customerId,
                    GarageId = req.GarageId,
                    SlotId = freeSlot.SlotId,
                    CallId = call.CallId,
                    Status = BookingStatus.BOOKED,
                    CustomerLatAtBooking = req.CustomerLatitude,
                    CustomerLngAtBooking = req.CustomerLongitude,
                    BookedAt = DateTime.UtcNow
                };
                _db.Bookings.Add(booking);
                await _db.SaveChangesAsync(); // get BookingId

                freeSlot.Status = SlotStatus.RESERVED;
                freeSlot.UpdatedAt = DateTime.UtcNow;
                // CurrentBookingId set after booking exists; RowVersion changes here -
                // this UPDATE is where a concurrent competing transaction will conflict.
                freeSlot.CurrentBookingId = booking.BookingId;

                call.CallStatus = CallStatus.ConsumedByBooking;

                await _db.SaveChangesAsync();   // throws DbUpdateConcurrencyException on RowVersion clash
                await tx.CommitAsync();

                var distanceKm = _geo.DistanceKm(req.CustomerLatitude, req.CustomerLongitude, garage.Latitude, garage.Longitude);
                var eta = _geo.EstimateMinutes(distanceKm);

                var available = await _db.GarageSlots.CountAsync(s => s.GarageId == req.GarageId && s.Status == SlotStatus.FREE);
                await _notifier.NotifyAvailabilityChanged(req.GarageId, available, 4);

                return Ok(new BookingResponseDto
                {
                    BookingId = booking.BookingId,
                    BookingNumber = booking.BookingNumber,
                    Status = booking.Status.ToString(),
                    Garage = new BookingGarageInfoDto
                    {
                        Name = garage.GarageName,
                        Latitude = garage.Latitude,
                        Longitude = garage.Longitude,
                        Phone = garage.Phone
                    },
                    Navigation = new NavigationInfoDto
                    {
                        DistanceKm = Math.Round(distanceKm, 1),
                        EstimatedMinutes = eta
                    }
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another request grabbed the same slot's RowVersion first - roll back and retry
                // against whatever is still FREE. This is what makes concurrent BOOK calls safe.
                await tx.RollbackAsync();
                foreach (var entry in _db.ChangeTracker.Entries().ToList()) entry.State = EntityState.Detached;
                continue;
            }
            catch (DbUpdateException)
            {
                // Unique index (UX_Booking_OneActivePerSlot) tripped - same safety net, different DB error shape.
                await tx.RollbackAsync();
                foreach (var entry in _db.ChangeTracker.Entries().ToList()) entry.State = EntityState.Detached;
                continue;
            }
        }

        return Conflict("Garage became full.");
    }

    /// <summary>GET /api/bookings/{id}/track</summary>
    [HttpGet("{bookingId}/track")]
    public async Task<ActionResult<TrackResponseDto>> Track(int bookingId, [FromQuery] double? lat, [FromQuery] double? lng)
    {
        var customerId = GetUserId();
        var booking = await _db.Bookings.Include(b => b.Garage).FirstOrDefaultAsync(b => b.BookingId == bookingId);
        if (booking == null) return NotFound();
        if (booking.CustomerId != customerId) return Forbid();

        double distanceKm = 0; int eta = 0;
        if (lat.HasValue && lng.HasValue)
        {
            distanceKm = _geo.DistanceKm(lat.Value, lng.Value, booking.Garage!.Latitude, booking.Garage.Longitude);
            eta = _geo.EstimateMinutes(distanceKm);
        }

        return Ok(new TrackResponseDto
        {
            BookingId = booking.BookingId,
            Status = booking.Status.ToString(),
            GarageLatitude = booking.Garage!.Latitude,
            GarageLongitude = booking.Garage.Longitude,
            CustomerLatitude = lat,
            CustomerLongitude = lng,
            DistanceKm = Math.Round(distanceKm, 1),
            EstimatedMinutes = eta
        });
    }

    /// <summary>
    /// POST /api/bookings/{id}/arrive
    /// Customer-triggered, but the server independently verifies proximity (geofence)
    /// before accepting the arrival - per spec section 16, frontend coordinates alone are not trusted.
    /// </summary>
    [HttpPost("{bookingId}/arrive")]
    public async Task<IActionResult> Arrive(int bookingId, [FromBody] ArrivalConfirmRequest req)
    {
        var customerId = GetUserId();
        var booking = await _db.Bookings.Include(b => b.Garage).FirstOrDefaultAsync(b => b.BookingId == bookingId);
        if (booking == null) return NotFound();
        if (booking.CustomerId != customerId) return Forbid();
        if (booking.Status != BookingStatus.BOOKED && booking.Status != BookingStatus.ON_THE_WAY)
            return BadRequest("Booking is not in a state that can be marked arrived.");

        var withinRadius = _geo.IsWithinArrivalRadius(
            req.CustomerLatitude, req.CustomerLongitude, booking.Garage!.Latitude, booking.Garage.Longitude, radiusMeters: 100);

        if (!withinRadius)
            return BadRequest("You do not appear to be at the garage yet.");

        booking.Status = BookingStatus.ARRIVED;
        booking.ArrivedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _notifier.NotifyArrival(booking.Garage.OwnerId, booking.BookingId,
            (await _db.Users.FindAsync(customerId))?.Name ?? "Customer", booking.BookingNumber);

        return Ok(new { status = booking.Status.ToString() });
    }

    /// <summary>
    /// POST /api/bookings/{id}/confirm-arrival - garage owner confirms; only now does the slot become ENGAGED.
    /// </summary>
    [HttpPost("{bookingId}/confirm-arrival")]
    [Authorize(Roles = "GarageOwner")]
    public async Task<IActionResult> ConfirmArrival(int bookingId)
    {
        var ownerId = GetUserId();
        var booking = await _db.Bookings.Include(b => b.Garage).Include(b => b.Slot).FirstOrDefaultAsync(b => b.BookingId == bookingId);
        if (booking == null) return NotFound();
        if (booking.Garage!.OwnerId != ownerId) return Forbid();
        if (booking.Status != BookingStatus.ARRIVED) return BadRequest("Customer has not been marked arrived yet.");

        booking.Status = BookingStatus.ENGAGED;
        booking.EngagedAt = DateTime.UtcNow;
        booking.Slot!.Status = SlotStatus.ENGAGED;
        booking.Slot.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var available = await _db.GarageSlots.CountAsync(s => s.GarageId == booking.GarageId && s.Status == SlotStatus.FREE);
        await _notifier.NotifyAvailabilityChanged(booking.GarageId, available, 4);

        return Ok(new { status = booking.Status.ToString() });
    }

    /// <summary>
    /// POST /api/bookings/{id}/complete - garage owner marks service done.
    /// Slot -> FREE, CompletedServices +1, notify all viewers via SignalR.
    /// </summary>
    [HttpPost("{bookingId}/complete")]
    [Authorize(Roles = "GarageOwner")]
    public async Task<IActionResult> Complete(int bookingId)
    {
        var ownerId = GetUserId();
        var booking = await _db.Bookings.Include(b => b.Garage).Include(b => b.Slot).FirstOrDefaultAsync(b => b.BookingId == bookingId);
        if (booking == null) return NotFound();
        if (booking.Garage!.OwnerId != ownerId) return Forbid();
        if (booking.Status != BookingStatus.ENGAGED) return BadRequest("Booking is not currently engaged.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        booking.Status = BookingStatus.SERVICE_COMPLETED;
        booking.CompletedAt = DateTime.UtcNow;

        booking.Slot!.Status = SlotStatus.FREE;
        booking.Slot.CurrentBookingId = null;
        booking.Slot.UpdatedAt = DateTime.UtcNow;

        booking.Garage.CompletedServices += 1; // only SERVICE_COMPLETED increments this

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var available = await _db.GarageSlots.CountAsync(s => s.GarageId == booking.GarageId && s.Status == SlotStatus.FREE);
        await _notifier.NotifyAvailabilityChanged(booking.GarageId, available, 4);

        return Ok(new { status = booking.Status.ToString(), completedServices = booking.Garage.CompletedServices });
    }

    /// <summary>POST /api/bookings/{id}/review - only after SERVICE_COMPLETED, only once.</summary>
    [HttpPost("{bookingId}/review")]
    public async Task<IActionResult> Review(int bookingId, [FromBody] SubmitReviewRequest req)
    {
        var customerId = GetUserId();
        if (req.Rating < 1 || req.Rating > 5) return BadRequest("Rating must be 1-5.");

        var booking = await _db.Bookings.Include(b => b.Garage).FirstOrDefaultAsync(b => b.BookingId == bookingId);
        if (booking == null) return NotFound();
        if (booking.CustomerId != customerId) return Forbid();
        if (booking.Status != BookingStatus.SERVICE_COMPLETED) return BadRequest("Only completed bookings can be reviewed.");

        var alreadyReviewed = await _db.Reviews.AnyAsync(r => r.BookingId == bookingId);
        if (alreadyReviewed) return Conflict("This booking has already been reviewed.");

        var review = new Review
        {
            CustomerId = customerId,
            GarageId = booking.GarageId,
            BookingId = bookingId,
            Rating = req.Rating,
            Comment = req.Comment
        };
        _db.Reviews.Add(review);

        var garage = booking.Garage!;
        var stats = await _db.Reviews.Where(r => r.GarageId == garage.GarageId).ToListAsync();
        var newAverage = (stats.Sum(r => r.Rating) + req.Rating) / (double)(stats.Count + 1);
        garage.AverageRating = Math.Round(newAverage, 2);

        await _db.SaveChangesAsync();

        return Ok(new { garageRating = garage.AverageRating });
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}
