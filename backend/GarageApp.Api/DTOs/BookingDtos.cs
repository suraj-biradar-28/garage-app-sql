namespace GarageApp.Api.DTOs;

public class CreateBookingRequest
{
    public int GarageId { get; set; }
    public double CustomerLatitude { get; set; }
    public double CustomerLongitude { get; set; }
}

public class BookingGarageInfoDto
{
    public string Name { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Phone { get; set; } = string.Empty;
}

public class NavigationInfoDto
{
    public double DistanceKm { get; set; }
    public int EstimatedMinutes { get; set; }
}

public class BookingResponseDto
{
    public int BookingId { get; set; }
    public string BookingNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public BookingGarageInfoDto Garage { get; set; } = new();
    public NavigationInfoDto Navigation { get; set; } = new();
    // Intentionally no SlotNumber / SlotId field.
}

public class CallRequest
{
    public int GarageId { get; set; }
}

public class CallResponseDto
{
    public bool CallInitiated { get; set; }
    public bool CanBook { get; set; }
}

public class TrackResponseDto
{
    public int BookingId { get; set; }
    public string Status { get; set; } = string.Empty;
    public double GarageLatitude { get; set; }
    public double GarageLongitude { get; set; }
    public double? CustomerLatitude { get; set; }
    public double? CustomerLongitude { get; set; }
    public double DistanceKm { get; set; }
    public int EstimatedMinutes { get; set; }
}

public class ArrivalConfirmRequest
{
    public double CustomerLatitude { get; set; }
    public double CustomerLongitude { get; set; }
}

public class SubmitReviewRequest
{
    public int BookingId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
}
