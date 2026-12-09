using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;
using Binsera.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Binsera.API.BackgroundServices
{
    public class MatchingQueueProcessor : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MatchingQueueProcessor> _logger;
        private readonly IConfiguration _configuration;

        public MatchingQueueProcessor(
            IServiceScopeFactory scopeFactory,
            ILogger<MatchingQueueProcessor> logger,
            IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var enabled = _configuration.GetValue("Matching:Queue:Enabled", true);
            if (!enabled)
                return;

            var pollSeconds = Math.Max(1, _configuration.GetValue("Matching:Queue:PollSeconds", 5));
            var batchSize = Math.Max(1, _configuration.GetValue("Matching:Queue:BatchSize", 20));
            var maxAttempts = Math.Max(1, _configuration.GetValue("Matching:Queue:MaxAttempts", 5));

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessBatchAsync(batchSize, maxAttempts, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "MatchingQueueProcessor tick failed");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(pollSeconds), stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }

        private async Task ProcessBatchAsync(int batchSize, int maxAttempts, CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BinseraDbContext>();

            var jobIds = await db.Set<MatchingJob>()
                .Where(x => x.Status == MatchingJobStatus.Pending && x.Attempts < maxAttempts)
                .OrderBy(x => x.EnqueuedAt)
                .Take(batchSize)
                .Select(x => x.Id)
                .ToListAsync(ct);

            if (jobIds.Count == 0)
                return;

            var startedAt = DateTime.UtcNow;
            await db.Set<MatchingJob>()
                .Where(x => jobIds.Contains(x.Id) && x.Status == MatchingJobStatus.Pending)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, MatchingJobStatus.Running)
                    .SetProperty(x => x.StartedAt, startedAt)
                    .SetProperty(x => x.Attempts, x => x.Attempts + 1), ct);

            var jobs = await db.Set<MatchingJob>()
                .Where(x => jobIds.Contains(x.Id) && x.Status == MatchingJobStatus.Running)
                .OrderBy(x => x.EnqueuedAt)
                .ToListAsync(ct);

            var engine = scope.ServiceProvider.GetRequiredService<IMatchingEngine>();

            foreach (var job in jobs)
            {
                try
                {
                    await DispatchAsync(engine, job, ct);
                    job.MarkDone(DateTime.UtcNow);
                    await db.SaveChangesAsync(ct);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Matching job {JobId} failed on attempt {Attempts}",
                        job.Id,
                        job.Attempts);

                    if (job.Attempts >= maxAttempts)
                        job.MarkFailed(DateTime.UtcNow, ex.Message);
                    else
                        job.Retry();

                    await db.SaveChangesAsync(ct);
                }
            }
        }

        private static async Task DispatchAsync(
            IMatchingEngine engine,
            MatchingJob job,
            CancellationToken ct)
        {
            switch (job.Trigger)
            {
                case MatchTrigger.RouteDeactivated:
                    if (job.RouteId.HasValue)
                        await engine.WithdrawForRouteAsync(job.RouteId.Value, ct);
                    break;

                case MatchTrigger.MemberStatusChanged:
                    if (job.MemberAId.HasValue)
                        await engine.WithdrawForMemberAsync(job.MemberAId.Value, ct);
                    break;

                case MatchTrigger.BlockRemoved:
                    if (job.MemberAId.HasValue && job.MemberBId.HasValue)
                        await engine.RunForPairAsync(job.MemberAId.Value, job.MemberBId.Value, ct);
                    break;

                case MatchTrigger.ManualRecalculation:
                    if (job.RunId.HasValue)
                        await engine.ProcessRunAsync(job.RunId.Value, ct);
                    break;

                default:
                    if (job.RouteId.HasValue)
                        await engine.RunForRouteAsync(job.RouteId.Value, job.Trigger, ct);
                    break;
            }
        }
    }
}
