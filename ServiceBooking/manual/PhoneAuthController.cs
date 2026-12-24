using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Demo.ServiceBooking;
using Demo.ServiceBooking.Api.FrontendActions;
using Demo.ServiceBooking.Auth;
using Demo.ServiceBooking.Api.Contracts;
using Demo.ServiceBooking.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ServiceBooking.Manual;

public sealed record PhoneCodeRequest([Required] string Phone);
public sealed record PhoneVerifyRequest([Required] string Phone, [Required] string Code, string? FirstName, string? LastName);
public sealed record PhoneCodeResponse(bool Demo);

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class PhoneAuthController(ServiceBookingDbContext db, AuthTokenService tokens, IConfiguration config) : ControllerBase
{
    private static string? Normalize(string phone)
    {
        var value = Regex.Replace(phone, @"[\s()\-]", "");
        if (Regex.IsMatch(value, @"^8\d{10}$")) value = "+7" + value[1..];
        return Regex.IsMatch(value, @"^\+[1-9][0-9]{7,14}$") ? value : null;
    }

    private string? DemoPhone(string phone)
    {
        var normalized = Normalize(phone);
        if (normalized is null) return null;
        return config.GetValue<bool>("Booking:RestrictDemoPhones") && !Regex.IsMatch(normalized, @"^\+1000\d{7}$") ? null : normalized;
    }

    [ApiOperation(ApiOperationKind.Command)]
    [HttpPost("request-code")]
    public ActionResult<PhoneCodeResponse> RequestCode(PhoneCodeRequest request)
    {
        if (!config.GetValue<bool>("Booking:EnableDemoPhoneAuth")) return NotFound();
        if (DemoPhone(request.Phone) is null) return BadRequest();
        return Ok(new PhoneCodeResponse(true));
    }

    [ApiOperation(ApiOperationKind.Command)]
    [HttpPost("verify-code")]
    public async Task<ActionResult<AuthResponse>> VerifyCode(PhoneVerifyRequest request, CancellationToken ct)
    {
        if (!config.GetValue<bool>("Booking:EnableDemoPhoneAuth")) return NotFound();
        var phone = DemoPhone(request.Phone);
        if (phone is null || request.Code != "0000") return Unauthorized();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Serialize registration by phone, including the first request.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({phone}, 0))", ct);
        var account = await db.BookingAccounts.SingleOrDefaultAsync(x => x.Phone == phone && !x.IsDeleted, ct);
        var now = DateTime.UtcNow;
        if (account is null)
        {
            var first = request.FirstName?.Trim();
            var last = request.LastName?.Trim();
            if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(last) || first.Length > 80 || last.Length > 80) return BadRequest();
            account = new BookingAccount { Id = Guid.NewGuid(), Phone = phone, FirstName = first, LastName = last, CreationTime = now, PhoneSearch = phone, FirstNameSearch = first.ToLowerInvariant(), LastNameSearch = last.ToLowerInvariant() };
            db.BookingAccounts.Add(account);
            var createdUser = new AppUser { Id = account.Id, Email = account.Id.ToString("N") + "@booking.invalid", UserName = "booking-" + account.Id.ToString("N"), IsActive = true, CreatedAtUtc = now, UpdatedAtUtc = now };
            createdUser.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>().HashPassword(createdUser, Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            db.AppUsers.Add(createdUser);
            await db.SaveChangesAsync(ct);
        }
        var user = await db.AppUsers.SingleOrDefaultAsync(x => x.Id == account.Id && x.IsActive && x.UserName == "booking-" + account.Id.ToString("N"), ct);
        if (user is null || await db.AppUserRoles.AnyAsync(x => x.AppUserId == user.Id, ct)) return Unauthorized();
        var response = await tokens.CreateResponseAsync(user, ct);
        await tx.CommitAsync(ct);
        return Ok(response);
    }
}
