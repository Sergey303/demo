using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ServiceBooking.Manual;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("internal/demo-webhook")]
[AllowAnonymous]
public sealed class DemoWebhookReceiver(IConfiguration config, ILogger<DemoWebhookReceiver> logger) : ControllerBase
{
    [HttpPost]
    public IActionResult Receive([FromBody] JsonElement payload)
    {
        if (!config.GetValue<bool>("Booking:EnableLocalWebhookReceiver") ||
            HttpContext.Connection.RemoteIpAddress is not { } ip ||
            !IPAddress.IsLoopback(ip)) return NotFound();
        if (!payload.TryGetProperty("eventId", out var id) || !Guid.TryParse(id.GetString(), out var eventId))
            return BadRequest();
        logger.LogInformation("Demo webhook received {EventId}", eventId);
        return Ok();
    }
}
