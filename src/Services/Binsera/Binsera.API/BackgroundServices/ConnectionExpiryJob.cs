using Binsera.Core.Connections.Contracts;
using Cronos;

namespace Binsera.API.BackgroundServices
{
    public class ConnectionExpiryJob : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ConnectionExpiryJob> _logger;
        private readonly IConfiguration _configuration;

        public ConnectionExpiryJob(
            IServiceScopeFactory scopeFactory,
            ILogger<ConnectionExpiryJob> logger,
            IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var enabled = _configuration.GetValue("ConnectionExpiry:Enabled", true);
            if (!enabled)
                return;

            var cronExpression = _configuration.GetValue("ConnectionExpiry:Cron", "0 1 * * *");
            var timeZoneId = _configuration.GetValue("ConnectionExpiry:TimeZone", "UTC");

            if (!CronExpression.TryParse(cronExpression, out var cron))
            {
                _logger.LogWarning("Invalid ConnectionExpiry cron '{Cron}'. Expiry job will not run.", cronExpression);
                return;
            }

            TimeZoneInfo timeZone;
            try
            {
                timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch
            {
                timeZone = TimeZoneInfo.Utc;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.UtcNow;
                var next = cron.GetNextOccurrence(now, timeZone);
                if (!next.HasValue)
                    break;

                var delay = next.Value - now;
                if (delay > TimeSpan.Zero)
                {
                    try
                    {
                        await Task.Delay(delay, stoppingToken);
                    }
                    catch (TaskCanceledException)
                    {
                        break;
                    }
                }

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var expiryService = scope.ServiceProvider.GetRequiredService<IConnectionExpiryService>();
                    var expired = await expiryService.ExpireDueAsync(stoppingToken);
                    if (expired > 0)
                        _logger.LogInformation("ConnectionExpiryJob expired {Count} pending requests.", expired);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ConnectionExpiryJob tick failed");
                }
            }
        }
    }
}
