using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Contracts.Gateways;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Routes.Contracts.Gateways;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Matching.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class MatchingEngineGateway(
        IUnitOfWork unitOfWork,
        IRouteSnapshotReader snapshotReader) : IMatchingEngineGateway
    {
        private readonly IRepository<MatchingJob> _jobRepository = unitOfWork.Repository<MatchingJob>();

        public async Task<bool> RecalculateAsync(
            long memberId,
            long routeId,
            CancellationToken ct = default)
        {
            var snapshot = await snapshotReader.GetRouteSnapshotAsync(routeId, ct);
            var versionId = snapshot?.RouteVersionId ?? 0;
            var dedupeKey = $"Route:{routeId}:{versionId}";

            var pendingExists = await _jobRepository.TableNoTracking.AnyAsync(
                x => x.Status == MatchingJobStatus.Pending && x.DedupeKey == dedupeKey,
                ct);

            if (pendingExists)
                return true;

            var job = MatchingJob.Create(
                MatchTrigger.RouteEdited,
                routeId,
                memberId,
                null,
                null,
                dedupeKey);

            try
            {
                await _jobRepository.Save(job);
            }
            catch (DbUpdateException)
            {
            }

            return true;
        }
    }
}
