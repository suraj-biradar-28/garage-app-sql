namespace GarageApp.Api.Models;

public class Review
{
    public int ReviewId { get; set; }
    public int CustomerId { get; set; }
    public User? Customer { get; set; }

    public int GarageId { get; set; }
    public Garage? Garage { get; set; }

    /// <summary>One review per booking, and only for SERVICE_COMPLETED bookings - enforced in service layer + unique index.</summary>
    public int BookingId { get; set; }
    public Booking? Booking { get; set; }

    public int Rating { get; set; } // 1-5
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
