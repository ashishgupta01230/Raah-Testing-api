using Binsera.Core.Foundation.Models;
using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Matching.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Matching.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class AdminMatchingService(IUnitOfWork unitOfWork) : IAdminMatchingService
    {
        private readonly IRepository<MatchingRun> _runRepository = unitOfWork.Repository<MatchingRun>();
        private readonly IRepository<MatchingJob> _jobRepository = unitOfWork.Repository<MatchingJob>();

        public async Task<ProfileResult<RecalculateResultDto>> RecalculateAsync(
            long adminId,
            CancellationToken ct = default)
        {
            var running = await _runRepository.TableNoTracking.AnyAsync(
                x => x.Status == MatchingRunStatus.Running,
                ct);

            if (running)
            {
                return ProfileResult<RecalculateResultDto>.Fail(
                    409,
                    "RECALC_ALREADY_RUNNING",
                    "A recalculation is already running.");
            }

            var run = MatchingRun.Create(MatchTrigger.ManualRecalculation, adminId);
            await _runRepository.Save(run);

            var job = MatchingJob.Create(
                MatchTrigger.ManualRecalculation,
                null,
                null,
                null,
                run.Id,
                $"Run:{run.Id}");
            await _jobRepository.Save(job);

            return ProfileResult<RecalculateResultDto>.Ok(
                new RecalculateResultDto
                {
                    RunId = run.Id,
                    Status = run.Status.ToString(),
                    Message = "Recalculation queued."
                },
                202);
        }

        public async Task<ProfileResult<MatchingRunDto>> GetRunAsync(
            long runId,
            CancellationToken ct = default)
        {
            var run = await _runRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == runId, ct);

            if (run == null)
            {
                return ProfileResult<MatchingRunDto>.Fail(
                    404,
                    "RUN_NOT_FOUND",
                    "Run not found.");
            }

            return ProfileResult<MatchingRunDto>.Ok(Map(run));
        }

        private static MatchingRunDto Map(MatchingRun run)
        {
            return new MatchingRunDto
            {
                RunId = run.Id,
                Status = run.Status.ToString(),
                RoutesEvaluated = run.RoutesEvaluated,
                LeadsCreated = run.LeadsCreated,
                LeadsUpdated = run.LeadsUpdated,
                LeadsWithdrawn = run.LeadsWithdrawn,
                StartedAt = run.StartedAt,
                CompletedAt = run.CompletedAt,
                ErrorSummary = run.ErrorSummary
            };
        }
    }
}
