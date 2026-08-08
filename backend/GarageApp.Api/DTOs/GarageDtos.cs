namespace GarageApp.Api.DTOs;

/// <summary>What a customer sees on a garage card. No SlotNumber / slot list anywhere.</summary>
public class GarageCardDto
{
    public int GarageId { get; set; }
    public string GarageName { get; set; } = string.Empty;
    public int CompletedServices { get; set; }
    public double Rating { get; set; }
    public int AvailableCapacity { get; set; }   // 0-4
    public int TotalCapacity { get; set; } = 4;
    public double DistanceKm { get; set; }
    public int EstimatedMinutes { get; set; }
    public string Phone { get; set; } = string.Empty;
    public bool IsFull => AvailableCapacity <= 0;

    // Populated only for the requesting customer, based on their call/booking state.
    public bool CallInitiated { get; set; }
    public bool CanBook { get; set; }
    public int? ActiveBookingId { get; set; }
}

public class NearbyGaragesRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double RadiusKm { get; set; } = 15;
}

/// <summary>What the garage OWNER sees - slot-level detail is allowed here.</summary>
public class OwnerSlotDto
{
    public int SlotId { get; set; }
    public int SlotNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public int? BookingId { get; set; }
    public string? CustomerName { get; set; }
    public string? BookingNumber { get; set; }
    public string? BookingStatus { get; set; }
}

public class GarageDashboardDto
{
    public int GarageId { get; set; }
    public string GarageName { get; set; } = string.Empty;
    public List<OwnerSlotDto> Slots { get; set; } = new();
    public int Available { get; set; }
    public int Engaged { get; set; }
    public int Total { get; set; } = 4;
}

public class CreateGarageRequest
{
    public string GarageName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

public class UpdateGarageRequest
{
    public string? GarageName { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public bool? IsOpen { get; set; }
}

/// <summary>Full record as seen by its owner or an admin - unlike GarageCardDto, this is allowed to include approval/active flags.</summary>
public class GarageDetailDto
{
    public int GarageId { get; set; }
    public string GarageName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int CompletedServices { get; set; }
    public double AverageRating { get; set; }
    public bool IsApproved { get; set; }
    public bool IsActive { get; set; }
    public bool IsOpen { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
