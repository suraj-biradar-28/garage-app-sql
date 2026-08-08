namespace GarageApp.Api.Models;

public enum CallStatus
{
    Initiated = 0,
    Expired = 1,      // e.g. too much time passed without booking - configurable window
    ConsumedByBooking = 2
}

/// <summary>
/// Proof that a customer called a garage before booking. The Bookings endpoint
/// is required to check for a recent, non-consumed row here before it will
/// create a booking - this is what makes the "call-first" rule server-enforced
/// rather than just a UI affordance.
/// </summary>
public class GarageCall
{
    public int CallId { get; set; }
    public int CustomerId { get; set; }
    public User? Customer { get; set; }

    public int GarageId { get; set; }
    public Garage? Garage { get; set; }

    public DateTime CallInitiatedAt { get; set; } = DateTime.UtcNow;
    public CallStatus CallStatus { get; set; } = CallStatus.Initiated;
}
