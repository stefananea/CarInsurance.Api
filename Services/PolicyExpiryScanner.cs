using CarInsurance.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Services;

public class PolicyExpiryScanner
{
    private readonly AppDbContext _db;
    private readonly ILogger<PolicyExpiryScanner> _logger;
    private readonly TimeProvider _time;

    // CONSTRUCTOR INJECTION
    public PolicyExpiryScanner(AppDbContext db, ILogger<PolicyExpiryScanner> logger, TimeProvider time) 
    {
        _db = db;   // DB CONTEXT
        _logger = logger;   // LOGGER
        _time = time;   //  TIME PROVIDER FOR TESTABILITY
    }

    public async Task ExecuteOnceAsync(CancellationToken ct = default)  // EXECUTE ONCE
    {
        var nowUtc = _time.GetUtcNow().UtcDateTime; // CURRENT UTC TIME
        var windowStart = nowUtc.AddHours(-1);  // 1 HOUR WINDOW START

        var policies = await _db.Policies   // FETCH POLICIES
            .Select(p => new { p.Id, p.CarId, p.Provider, p.EndDate })
            .ToListAsync(ct);

        foreach (var p in policies)
        {
            var expiryUtc = p.EndDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddDays(1);

            if (expiryUtc <= nowUtc && expiryUtc > windowStart)
            {
                var already = await _db.ProcessedExpirations.AnyAsync(x => x.PolicyId == p.Id, ct);
                if (already) continue;

                _logger.LogInformation( // LOG EXPIRY
                    "Policy {PolicyId} for car {CarId} (provider {Provider}) expired at {ExpiryUtc:u}.",
                    p.Id, p.CarId, p.Provider ?? "Unknown", expiryUtc);

                _db.ProcessedExpirations.Add(new Models.ProcessedExpiration
                {
                    PolicyId = p.Id,
                    LoggedAtUtc = nowUtc
                });

                await _db.SaveChangesAsync(ct);
            }
        }
    }
}
