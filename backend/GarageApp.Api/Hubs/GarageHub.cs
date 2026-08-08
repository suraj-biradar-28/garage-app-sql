using Microsoft.AspNetCore.SignalR;

namespace GarageApp.Api.Hubs;

/// <summary>
/// Clients join a group per garage ("garage-{id}") while viewing that garage's card/details.
/// Server pushes "AvailabilityChanged" whenever a slot flips FREE<->RESERVED/ENGAGED.
/// </summary>
public class GarageHub : Hub
{
    public async Task JoinGarageGroup(int garageId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(garageId));
    }

    public async Task LeaveGarageGroup(int garageId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(garageId));
    }

    public static string GroupName(int garageId) => $"garage-{garageId}";
}

public interface IGarageNotifier
{
    Task NotifyAvailabilityChanged(int garageId, int available, int total);
    Task NotifyArrival(int garageOwnerUserId, int bookingId, string customerName, string bookingNumber);
}

public class GarageNotifier : IGarageNotifier
{
    private readonly IHubContext<GarageHub> _hub;
    public GarageNotifier(IHubContext<GarageHub> hub) => _hub = hub;

    public Task NotifyAvailabilityChanged(int garageId, int available, int total) =>
        _hub.Clients.Group(GarageHub.GroupName(garageId))
            .SendAsync("AvailabilityChanged", new { garageId, available, total });

    public Task NotifyArrival(int garageOwnerUserId, int bookingId, string customerName, string bookingNumber) =>
        _hub.Clients.Group($"owner-{garageOwnerUserId}")
            .SendAsync("CustomerArrived", new { bookingId, customerName, bookingNumber });
}
