namespace GarageApp.Api.Models;

public enum BookingStatus
{
    CALL_INITIATED = 0,
    BOOKED = 1,
    ON_THE_WAY = 2,
    ARRIVED = 3,
    ENGAGED = 4,
    SERVICE_COMPLETED = 5,
    CANCELLED = 6
}

public class Booking
{
    public int BookingId { get; set; }

    /// <summary>Human-facing booking number, e.g. GAR-2026-000123.</summary>
    public string BookingNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public User? Customer { get; set; }

    public int GarageId { get; set; }
    public Garage? Garage { get; set; }

    public int SlotId { get; set; }
    public GarageSlot? Slot { get; set; }

    public int CallId { get; set; }
    public GarageCall? Call { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.BOOKED;

    public double? CustomerLatAtBooking { get; set; }
    public double? CustomerLngAtBooking { get; set; }

    public DateTime BookedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ArrivedAt { get; set; }
    public DateTime? EngagedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public Review? Review { get; set; }
}
