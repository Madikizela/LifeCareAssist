using Microsoft.AspNetCore.SignalR;
using RuralHealthcare.Services;

namespace RuralHealthcare.Web.Hubs;

/// <summary>
/// SignalR hub for real-time clinic queue updates.
/// Clients join a clinic group to receive queue events.
/// </summary>
public class QueueHub : Hub<IQueueHubClient>
{
    public async Task JoinClinicQueue(string clinicId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"clinic_{clinicId}");
    }

    public async Task LeaveClinicQueue(string clinicId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"clinic_{clinicId}");
    }
}

/// <summary>
/// Strongly-typed client interface. Lives in Web layer since it is a SignalR concern.
/// Services layer returns plain DTOs; this interface uses them.
/// </summary>
public interface IQueueHubClient
{
    Task PositionUpdated(Guid queueEntryId, int newPosition, int estimatedWaitMinutes);
    Task PatientCalled(Guid queueEntryId, string patientName);
    Task QueueRefresh();
}

/// <summary>
/// Web-layer bridge that wraps IQueueService calls and broadcasts SignalR notifications.
/// Injected into API controllers/pages instead of IQueueService directly.
/// </summary>
public class QueueBroadcastService
{
    private readonly IQueueService _queueService;
    private readonly IHubContext<QueueHub, IQueueHubClient> _hubContext;

    public QueueBroadcastService(IQueueService queueService, IHubContext<QueueHub, IQueueHubClient> hubContext)
    {
        _queueService = queueService;
        _hubContext = hubContext;
    }

    public async Task<Core.Entities.ClinicQueueEntry> CheckInPatientAsync(Guid clinicId, Guid patientId, Guid? appointmentId = null)
    {
        var entry = await _queueService.CheckInPatientAsync(clinicId, patientId, appointmentId);
        await BroadcastPositionsAsync(clinicId);
        await _hubContext.Clients.Group($"clinic_{clinicId}").QueueRefresh();
        return entry;
    }

    public async Task CallNextPatientAsync(Guid clinicId)
    {
        var notification = await _queueService.CallNextPatientAsync(clinicId);
        if (notification != null)
        {
            await _hubContext.Clients.Group($"clinic_{clinicId}")
                .PatientCalled(notification.QueueEntryId, notification.PatientName);
        }
        await BroadcastPositionsAsync(clinicId);
    }

    private async Task BroadcastPositionsAsync(Guid clinicId)
    {
        var positions = await _queueService.CalculateQueuePositionsAsync(clinicId);
        foreach (var update in positions)
        {
            await _hubContext.Clients.Group($"clinic_{clinicId}")
                .PositionUpdated(update.QueueEntryId, update.NewPosition, update.EstimatedWaitMinutes);
        }
    }
}
