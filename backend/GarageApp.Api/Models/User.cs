namespace GarageApp.Api.Models;

public enum UserRole
{
    Customer = 0,
    GarageOwner = 1,
    Admin = 2
}

public class User
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Customer;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Garage> Garages { get; set; } = new List<Garage>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<GarageCall> Calls { get; set; } = new List<GarageCall>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
