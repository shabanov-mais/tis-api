using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Presentation.Hubs;

[Authorize]
public class RealtimeHub(IPresenceService presenceService) : Hub<IRealtimeClient>
{
    private string Login => Context.User?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

    public override async Task OnConnectedAsync()
    {
        await base.OnConnectedAsync();
        if (string.IsNullOrWhiteSpace(Login))
            return;

        presenceService.ConnectionOpened(Login);
        await BroadcastPresenceAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (!string.IsNullOrWhiteSpace(Login))
        {
            presenceService.ConnectionClosed(Login);
            await BroadcastPresenceAsync();
        }

        await base.OnDisconnectedAsync(exception);
    }

    private async Task BroadcastPresenceAsync()
    {
        try
        {
            await Clients.All.PresenceChanged(presenceService.GetOnlineLogins());
        }
        catch
        {
            // Presence yayımı qoşulma axınını poza bilməz.
        }
    }
}
