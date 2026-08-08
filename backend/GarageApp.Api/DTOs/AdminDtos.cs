namespace GarageApp.Api.DTOs;

public class AdminStatsDto
{
    public int TotalGarages { get; set; }
    public int ActiveGarages { get; set; }
    public int TotalCustomers { get; set; }
    public int TodaysBookings { get; set; }
    public int ActiveServices { get; set; }
    public int CompletedServices { get; set; }
    public double AverageRating { get; set; }
}

public class AdminGarageRowDto
{
    public int GarageId { get; set; }
    public string GarageName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public bool IsActive { get; set; }
    public bool IsOpen { get; set; }
    public double AverageRating { get; set; }
    public int CompletedServices { get; set; }
}

public class AdminUserRowDto
{
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class AdminBookingRowDto
{
    public int BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string GarageName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime BookedAt { get; set; }
}
