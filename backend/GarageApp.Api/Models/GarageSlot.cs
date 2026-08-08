namespace GarageApp.Api.Models;

public enum SlotStatus
{
    FREE = 0,
    RESERVED = 1,
    ENGAGED = 2
}

/// <summary>
/// Internal capacity slot. Never exposed by SlotNumber to customers - only
/// aggregate counts (Available / Total) are ever returned to the customer-facing API.
/// Optimistic concurrency is handled via Postgres's built-in "xmin" system column
/// (configured in AppDbContext with UseXminAsConcurrencyToken()), not a mapped
/// CLR property - that's what lets BookingsController's slot-assignment retry
/// loop safely handle two simultaneous BOOK requests.
/// </summary>
public class GarageSlot
{
    public int SlotId { get; set; }
    public int GarageId { get; set; }
    public Garage? Garage { get; set; }

    /// <summary>1-4 only. Enforced by DB CHECK constraint.</summary>
    public int SlotNumber { get; set; }

    public SlotStatus Status { get; set; } = SlotStatus.FREE;

    public int? CurrentBookingId { get; set; }
    public Booking? CurrentBooking { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
