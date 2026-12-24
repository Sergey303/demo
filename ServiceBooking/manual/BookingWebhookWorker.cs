using System.Text;
using Demo.ServiceBooking;
using Demo.ServiceBooking.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

[assembly: HostingStartup(typeof(ServiceBooking.Manual.BookingWebhookStartup))]

namespace ServiceBooking.Manual;

public sealed class BookingWebhookStartup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services => services.AddHostedService<BookingWebhookWorker>());
    }
}

// Local demo integration, no destination from an untrusted booking request.
public sealed class BookingWebhookWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<BookingWebhookWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var target = config["Booking:WebhookUrl"];
        if (string.IsNullOrWhiteSpace(target)) return; // retained Pending events until enabled
        if (!Uri.TryCreate(target, UriKind.Absolute, out var uri) || uri.Scheme != "http" || uri.Host != "127.0.0.1" || !string.IsNullOrEmpty(uri.UserInfo))
        {
            logger.LogError("Booking webhook demo target must be an explicit loopback HTTP URL.");
            return;
        }
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false }) { Timeout = TimeSpan.FromSeconds(5) };
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var delivery = await Claim(ct);
                if (delivery is null) { await Task.Delay(500, ct); continue; }
                var delivered = false;
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new StringContent(delivery.PayloadJson, Encoding.UTF8, "application/json") };
                    request.Headers.Add("Idempotency-Key", delivery.Id.ToString("D"));
                    using var response = await http.SendAsync(request, ct);
                    delivered = response.IsSuccessStatusCode;
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException && !ct.IsCancellationRequested)
                { logger.LogWarning("Booking webhook delivery failed for {EventId}", delivery.Id); }
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ServiceBookingDbContext>();
                var next = delivered ? "Delivered" : delivery.Attempts >= 5 ? "Failed" : "Pending";
                var retry = DateTime.UtcNow.AddSeconds(Math.Min(60, 1 << delivery.Attempts));
                await db.WebhookDeliveries.Where(x => x.Id == delivery.Id && x.Attempts == delivery.Attempts && x.Status == "Delivering")
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, next).SetProperty(x => x.StatusSearch, next.ToLowerInvariant()).SetProperty(x => x.NextAttemptAtUtc, retry), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Booking webhook polling failed");
                await Task.Delay(1000, ct);
            }
        }
    }

    private async Task<WebhookDelivery?> Claim(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ServiceBookingDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({"booking-webhook-claim"}, 0))", ct);
        var now = DateTime.UtcNow;
        var item = await db.WebhookDeliveries.Where(x => (x.Status == "Pending" || x.Status == "Delivering") && x.NextAttemptAtUtc <= now)
            .OrderBy(x => x.NextAttemptAtUtc).FirstOrDefaultAsync(ct);
        if (item is null) return null;
        if (item.Attempts >= 5)
        {
            item.Status = "Failed"; item.StatusSearch = "failed";
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return null;
        }
        item.Attempts++; item.Status = "Delivering"; item.StatusSearch = "delivering"; item.NextAttemptAtUtc = now.AddSeconds(30);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return item;
    }
}
