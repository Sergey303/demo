using System.Security.Claims;
using System.Text.Json;
using Demo.ServiceBooking;
using Demo.ServiceBooking.Persistence;
using Demo.ServiceBooking.Api.FrontendActions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ServiceBooking.Manual;

public sealed record CreateBusinessInput(string? Name, string? TimeZoneId);
public sealed record BusinessView(Guid Id, string Name, string Slug, string TimeZoneId);
public sealed record AccountView(Guid Id, string FirstName, string LastName, string Phone, BusinessView? Business);
public sealed record ScheduleRuleInput(int Weekday, int StartMinute, int EndMinute, string Mode, int Capacity);
public sealed record ScheduleInput(ScheduleRuleInput[] Rules);
public sealed record ScheduleView(BusinessView Business, ScheduleRuleInput[] Rules);
public sealed record SlotView(Guid Id, DateTime StartsAtUtc, string Mode, int Capacity, int Available);
public sealed record CalendarView(string Name, string Slug, string TimeZoneId, SlotView[] Slots);
public sealed record CreateBookingInput(Guid SlotId);
public sealed record BookingView(Guid Id, Guid SlotId, string BusinessName, string Slug, string TimeZoneId, DateTime StartsAtUtc, string Mode, string Status);
public sealed record ClientBookingList(BookingView[] Bookings);
public sealed record OwnerBookingView(Guid Id, Guid SlotId, DateTime StartsAtUtc, string FirstName, string LastName, string Phone, string Status);
public sealed record OwnerBookingList(OwnerBookingView[] Bookings);

[ApiController]
[Authorize]
[Route("api")]
public sealed class BookingWorkflowController(ServiceBookingDbContext db) : ControllerBase
{
    private const string Confirmed = "Confirmed";
    private const string Cancelled = "Cancelled";
    private Guid AccountId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
    private Task<BookingAccount?> CurrentAccount(CancellationToken ct) =>
        db.BookingAccounts.SingleOrDefaultAsync(x => x.Id == AccountId, ct);
    private Task<Business?> OwnerBusiness(CancellationToken ct) =>
        db.Businesses.Include(x => x.OwnerAccount).SingleOrDefaultAsync(x => x.OwnerAccountId == AccountId, ct);
    private static string BusinessName(Business b) => b.Name ?? (b.OwnerAccount.FirstName + " " + b.OwnerAccount.LastName);
    private static BusinessView View(Business b) => new(b.Id, BusinessName(b), b.Slug, b.TimeZoneId);
    private static BookingView ViewBooking(Booking b, BookingSlot slot, Business business) =>
        new(b.Id, slot.Id, BusinessName(business), business.Slug, business.TimeZoneId, slot.StartsAtUtc, slot.Mode, b.Status);
    private Task Lock(string key, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", ct);
    private Task LockBusiness(Guid id, CancellationToken ct) => Lock("booking-business:" + id.ToString("N"), ct);

    [ApiOperation(ApiOperationKind.Query)]
    [HttpGet("me")]
    public async Task<ActionResult<AccountView>> Me(CancellationToken ct)
    {
        var account = await CurrentAccount(ct);
        if (account is null) return Forbid();
        var business = await OwnerBusiness(ct);
        return Ok(new AccountView(account.Id, account.FirstName, account.LastName, account.Phone, business is null ? null : View(business)));
    }

    [ApiOperation(ApiOperationKind.Command)]
    [HttpPost("business")]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(Me))]
    public async Task<ActionResult<BusinessView>> CreateBusiness(CreateBusinessInput request, CancellationToken ct)
    {
        var account = await CurrentAccount(ct);
        if (account is null) return Forbid();
        var name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();
        var tz = string.IsNullOrWhiteSpace(request.TimeZoneId) ? "Asia/Novosibirsk" : request.TimeZoneId.Trim();
        if (name?.Length > 140 || tz.Length > 80 || !TryZone(tz, out _)) return BadRequest("Invalid business name or timezone.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await Lock("booking-owner:" + account.Id.ToString("N"), ct);
        var existing = await OwnerBusiness(ct);
        if (existing is not null) return Ok(View(existing));
        var slug = Guid.NewGuid().ToString("N");
        var business = new Business { Id = Guid.NewGuid(), OwnerAccountId = account.Id, OwnerAccount = account, Name = name, NameSearch = name?.ToLowerInvariant() ?? "", Slug = slug, SlugSearch = slug, TimeZoneId = tz, TimeZoneIdSearch = tz.ToLowerInvariant(), CreationTime = DateTime.UtcNow };
        db.Businesses.Add(business);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(View(business));
    }

    [ApiOperation(ApiOperationKind.Query)]
    [HttpGet("business/schedule")]
    public async Task<ActionResult<ScheduleView>> GetSchedule(CancellationToken ct)
    {
        var business = await OwnerBusiness(ct);
        if (business is null) return NotFound();
        var rules = await db.ScheduleRules.Where(x => x.BusinessId == business.Id).OrderBy(x => x.Weekday).ThenBy(x => x.StartMinute)
            .Select(x => new ScheduleRuleInput(x.Weekday, x.StartMinute, x.EndMinute, x.Mode, x.Capacity)).ToArrayAsync(ct);
        return Ok(new ScheduleView(View(business), rules));
    }

    [ApiOperation(ApiOperationKind.Command)]
    [HttpPut("business/schedule")]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(GetSchedule))]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(Calendar))]
    public async Task<ActionResult<ScheduleView>> PutSchedule(ScheduleInput request, CancellationToken ct)
    {
        var rules = request.Rules;
        if (rules is null || rules.Length > 70 || rules.Any(r => r is null || r.Weekday is < 1 or > 7 || r.StartMinute < 0 || r.EndMinute > 1440 || r.EndMinute <= r.StartMinute || (r.EndMinute-r.StartMinute)%60 != 0 ||
            !(r.Mode == "Individual" && r.Capacity == 1 || r.Mode == "Group" && r.Capacity is >= 2 and <= 100))) return BadRequest("Invalid schedule rule.");
        foreach (var day in rules.GroupBy(x => x.Weekday))
        {
            var end = -1;
            foreach (var r in day.OrderBy(x => x.StartMinute))
            {
                if (r.StartMinute < end) return BadRequest("Schedule overlaps.");
                end = r.EndMinute;
            }
        }
        var business = await OwnerBusiness(ct);
        if (business is null) return NotFound();
        if (!TryZone(business.TimeZoneId, out var zone)) return BadRequest("Invalid timezone.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockBusiness(business.Id, ct);
        var now = DateTime.UtcNow;
        var start = TimeZoneInfo.ConvertTimeFromUtc(now, zone).Date;
        var desired = new Dictionary<DateTime, ScheduleRuleInput>();
        for (var day = 0; day < 30; day++)
        {
            var date = start.AddDays(day);
            var iso = ((int)date.DayOfWeek + 6) % 7 + 1;
            foreach (var rule in rules.Where(r => r.Weekday == iso))
            for (var minute = rule.StartMinute; minute < rule.EndMinute; minute += 60)
            {
                var local = DateTime.SpecifyKind(date.AddMinutes(minute), DateTimeKind.Unspecified);
                if (zone.IsInvalidTime(local) || zone.IsAmbiguousTime(local)) continue;
                var utc = TimeZoneInfo.ConvertTimeToUtc(local, zone);
                if (utc > now) desired[utc] = rule;
            }
        }
        var slots = await db.BookingSlots.Where(x => x.BusinessId == business.Id && x.StartsAtUtc > now).ToListAsync(ct);
        var active = await db.Bookings.Where(x => x.Slot.BusinessId == business.Id && x.Slot.StartsAtUtc > now && x.Status == Confirmed)
            .GroupBy(x => x.SlotId).Select(g => new { SlotId = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.SlotId, x => x.Count, ct);
        foreach (var slot in slots)
        {
            var count = active.GetValueOrDefault(slot.Id);
            if (desired.TryGetValue(slot.StartsAtUtc, out var rule))
            {
                if (rule.Capacity < count || count > 0 && rule.Mode != slot.Mode) return Conflict("Existing bookings conflict with the new capacity or mode.");
                slot.Capacity = rule.Capacity; slot.Mode = rule.Mode; slot.ModeSearch = rule.Mode.ToLowerInvariant(); slot.IsOpen = true;
            }
            else
            {
                // Keep historical and booked slots, never silently cancel an appointment.
                if (count > 0 && desired.Keys.Any(t => (t - slot.StartsAtUtc).Duration() < TimeSpan.FromHours(1))) return Conflict("New schedule overlaps an existing booking.");
                slot.IsOpen = false;
            }
            slot.LastModificationTime = now;
        }
        var existingStarts = slots.Select(s => s.StartsAtUtc).ToHashSet();
        foreach (var (utc, r) in desired.Where(x => !existingStarts.Contains(x.Key)))
            db.BookingSlots.Add(new BookingSlot { Id = Guid.NewGuid(), BusinessId = business.Id, StartsAtUtc = utc, Capacity = r.Capacity, Mode = r.Mode, ModeSearch = r.Mode.ToLowerInvariant(), IsOpen = true, CreationTime = now });
        await db.ScheduleRules.Where(x => x.BusinessId == business.Id).ExecuteDeleteAsync(ct);
        foreach (var r in rules)
            db.ScheduleRules.Add(new ScheduleRule { Id = Guid.NewGuid(), BusinessId = business.Id, Weekday = r.Weekday, StartMinute = r.StartMinute, EndMinute = r.EndMinute, Mode = r.Mode, ModeSearch = r.Mode.ToLowerInvariant(), Capacity = r.Capacity, CreationTime = now });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new ScheduleView(View(business), rules));
    }

    [AllowAnonymous]
    [ApiOperation(ApiOperationKind.Query)]
    [HttpGet("calendar/{slug}")]
    public async Task<ActionResult<CalendarView>> Calendar(string slug, CancellationToken ct)
    {
        var business = await db.Businesses.Include(x => x.OwnerAccount).SingleOrDefaultAsync(x => x.Slug == slug, ct);
        if (business is null) return NotFound();
        var now = DateTime.UtcNow;
        var slots = await db.BookingSlots.Where(x => x.BusinessId == business.Id && x.IsOpen && x.StartsAtUtc > now)
            .OrderBy(x => x.StartsAtUtc).Select(x => new SlotView(x.Id,x.StartsAtUtc,x.Mode,x.Capacity,x.Capacity-x.Bookings.Count(b => b.Status == Confirmed))).ToArrayAsync(ct);
        return Ok(new CalendarView(BusinessName(business),business.Slug,business.TimeZoneId,slots));
    }

    [ApiOperation(ApiOperationKind.Command)]
    [HttpPost("calendar/{slug}/bookings")]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(Calendar))]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(MyBookings))]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(OwnerBookings))]
    public async Task<ActionResult<BookingView>> Book(string slug, CreateBookingInput request, CancellationToken ct)
    {
        var account = await CurrentAccount(ct);
        if (account is null) return Forbid();
        var business = await db.Businesses.Include(x => x.OwnerAccount).SingleOrDefaultAsync(x => x.Slug == slug, ct);
        if (business is null) return NotFound();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockBusiness(business.Id, ct);
        var slot = await db.BookingSlots.SingleOrDefaultAsync(x => x.Id == request.SlotId && x.BusinessId == business.Id, ct);
        if (slot is null) return NotFound();
        var old = await db.Bookings.SingleOrDefaultAsync(x => x.SlotId == slot.Id && x.ClientAccountId == account.Id, ct);
        if (old?.Status == Confirmed) return Ok(ViewBooking(old, slot, business));
        var now = DateTime.UtcNow;
        if (!slot.IsOpen || slot.StartsAtUtc <= now || await db.Bookings.CountAsync(x => x.SlotId == slot.Id && x.Status == Confirmed, ct) >= slot.Capacity)
            return Conflict("No available places.");
        var booking = old ?? new Booking { Id = Guid.NewGuid(), SlotId = slot.Id, ClientAccountId = account.Id, CreationTime = now };
        booking.Status = Confirmed; booking.StatusSearch = Confirmed.ToLowerInvariant(); booking.CreatedAtUtc = now; booking.CancelledAtUtc = null;
        if (old is null) db.Bookings.Add(booking);
        var eventId = Guid.NewGuid();
        var payload = JsonSerializer.Serialize(new { eventId, eventType = "booking.created", bookingId = booking.Id, slotId = slot.Id, businessId = business.Id, startsAtUtc = slot.StartsAtUtc, createdAtUtc = now });
        db.WebhookDeliveries.Add(new WebhookDelivery { Id = eventId, BookingId = booking.Id, EventType = "booking.created", EventTypeSearch = "booking.created", Status = "Pending", StatusSearch = "pending", PayloadJson = payload, PayloadJsonSearch = "", CreatedAtUtc = now, CreationTime = now, NextAttemptAtUtc = now });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(ViewBooking(booking,slot,business));
    }

    [ApiOperation(ApiOperationKind.Query)]
    [HttpGet("me/bookings")]
    public async Task<ActionResult<ClientBookingList>> MyBookings(CancellationToken ct)
    {
        if (await CurrentAccount(ct) is null) return Forbid();
        var rows = await db.Bookings.Include(x=>x.Slot).ThenInclude(x=>x.Business).ThenInclude(x=>x.OwnerAccount)
            .Where(x => x.ClientAccountId == AccountId).OrderBy(x=>x.Slot.StartsAtUtc).ToListAsync(ct);
        return Ok(new ClientBookingList(rows.Select(x=>ViewBooking(x,x.Slot,x.Slot.Business)).ToArray()));
    }

    [ApiOperation(ApiOperationKind.Command)]
    [HttpPost("me/bookings/{id}/cancel")]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(MyBookings))]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(Calendar))]
    [InvalidatesApiEndpoint(typeof(BookingWorkflowController), nameof(OwnerBookings))]
    public async Task<ActionResult<BookingView>> Cancel(Guid id, CancellationToken ct)
    {
        if (await CurrentAccount(ct) is null) return Forbid();
        var businessId = await db.Bookings.Where(x=>x.Id==id && x.ClientAccountId==AccountId).Select(x=>(Guid?)x.Slot.BusinessId).SingleOrDefaultAsync(ct);
        if (businessId is null) return NotFound();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockBusiness(businessId.Value, ct);
        var b = await db.Bookings.Include(x=>x.Slot).ThenInclude(x=>x.Business).ThenInclude(x=>x.OwnerAccount).SingleOrDefaultAsync(x => x.Id == id && x.ClientAccountId == AccountId, ct);
        if (b is null) return NotFound();
        if (b.Status != Cancelled)
        {
            if (b.Slot.StartsAtUtc <= DateTime.UtcNow) return Conflict("Past bookings cannot be cancelled.");
            b.Status = Cancelled; b.StatusSearch = Cancelled.ToLowerInvariant(); b.CancelledAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Ok(ViewBooking(b,b.Slot,b.Slot.Business));
    }

    [ApiOperation(ApiOperationKind.Query)]
    [HttpGet("business/bookings")]
    public async Task<ActionResult<OwnerBookingList>> OwnerBookings(CancellationToken ct)
    {
        var business = await OwnerBusiness(ct);
        if (business is null) return NotFound();
        var rows = await db.Bookings.Where(x=>x.Slot.BusinessId==business.Id).OrderBy(x=>x.Slot.StartsAtUtc)
            .Select(x=>new OwnerBookingView(x.Id,x.SlotId,x.Slot.StartsAtUtc,x.ClientAccount.FirstName,x.ClientAccount.LastName,x.ClientAccount.Phone,x.Status)).ToArrayAsync(ct);
        return Ok(new OwnerBookingList(rows));
    }

    private static bool TryZone(string id, out TimeZoneInfo zone)
    {
        try { zone = TimeZoneInfo.FindSystemTimeZoneById(id); return true; }
        catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.Utc; return false; }
        catch (InvalidTimeZoneException) { zone = TimeZoneInfo.Utc; return false; }
    }
}
