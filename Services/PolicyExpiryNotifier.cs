using Microsoft.Extensions.DependencyInjection;

namespace CarInsurance.Api.Services;

public class PolicyExpiryNotifier : BackgroundService
{
    private readonly IServiceProvider _sp;  
    private readonly TimeProvider _time;
    private readonly ILogger<PolicyExpiryNotifier> _logger;

    
    public PolicyExpiryNotifier(IServiceProvider sp, TimeProvider time, ILogger<PolicyExpiryNotifier> logger)  
    {
        _sp = sp;   // SERVICE PROVIDER TO CREATE SCOPES
        _time = time;   // TIME PROVIDER FOR TESTABILITY
        _logger = logger;   // LOGGER
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) // MAIN LOOP
    {
        await SafeRunOnce(stoppingToken); // RUN ONCE IMMEDIATELY ON STARTUP

        var timer = new PeriodicTimer(TimeSpan.FromSeconds(5), _time);  // EVERY 5 SECONDS
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await SafeRunOnce(stoppingToken);
        }
        catch (OperationCanceledException) { /* SHUTDOWN */ }
    }

    private async Task SafeRunOnce(CancellationToken ct)
    {
        try
        {
            using var scope = _sp.CreateScope();    // CREATE A SCOPE
            var scanner = scope.ServiceProvider.GetRequiredService<PolicyExpiryScanner>();  //  GET A SCANNER INSTANCE
            await scanner.ExecuteOnceAsync(ct); // RUN IT
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Policy expiry scan failed."); // LOG AND CONTINUE
        }
    }
}
