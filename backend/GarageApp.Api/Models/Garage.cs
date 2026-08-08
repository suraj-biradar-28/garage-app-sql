namespace GarageApp.Api.Models;

public class Garage
{
    public int GarageId { get; set; }
    public int OwnerId { get; set; }
    public User? Owner { get; set; }

    public string GarageName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public int CompletedServices { get; set; } = 0;
    public double AverageRating { get; set; } = 0;

    public bool IsApproved { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public bool IsOpen { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Always exactly 4 - enforced in application logic + DB check constraint.
    public ICollection<GarageSlot> Slots { get; set; } = new List<GarageSlot>();
    public ICollection<GarageCall> Calls { get; set; } = new List<GarageCall>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
