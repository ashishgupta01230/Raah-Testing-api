using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Contracts.Gateways;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Matching.Models.Raah;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Matching.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class MatchingEngine(
        IRouteSnapshotReader snapshotReader,
        IBlockGateway blockGateway,
        IMatchConfigProvider configProvider,
        MatchCalculator calculator,
        ILeadWriter leadWriter,
        IUnitOfWork unitOfWork) : IMatchingEngine
    {
        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();
        private readonly IRepository<MatchingRun> _runRepository = unitOfWork.Repository<MatchingRun>();

        public async Task<int> RunForRouteAsync(
            long routeId,
            MatchTrigger trigger,
            CancellationToken ct = default)
        {
            var route = await snapshotReader.GetRouteSnapshotAsync(routeId, ct);
            if (route == null)
                return 0;

            if (trigger == MatchTrigger.RouteDeactivated || route.RouteStatus != RouteStatus.Active)
                return await leadWriter.WithdrawForRouteAsync(routeId, ct);

            var candidates = await snapshotReader.GetCandidateSnapshotsAsync(route, ct);
            var config = await configProvider.GetAsync(ct);
            var matchedMembers = new HashSet<long>();
            var written = 0;

            foreach (var candidate in candidates.OrderBy(x => x.RouteId))
            {
                var blocked = await blockGateway.IsBlockedPairAsync(route.MemberId, candidate.MemberId, ct);
                var outcome = calculator.Calculate(route, candidate, config, blocked);

                if (!outcome.IsMatch)
                {
                    await leadWriter.WithdrawPairAsync(route.MemberId, candidate.MemberId, ct);
                    continue;
                }

                written += await WritePairAsync(route, candidate, outcome, ct);
                matchedMembers.Add(candidate.MemberId);
            }

            await WithdrawOrphansAsync(route, matchedMembers, ct);
            return written;
        }

        public async Task<int> RunForPairAsync(
            long memberAId,
            long memberBId,
            CancellationToken ct = default)
        {
            var firstRoutes = await snapshotReader.GetActiveSnapshotsForMemberAsync(memberAId, ct);
            var secondRoutes = await snapshotReader.GetActiveSnapshotsForMemberAsync(memberBId, ct);

            if (firstRoutes.Count == 0 || secondRoutes.Count == 0)
                return await leadWriter.WithdrawPairAsync(memberAId, memberBId, ct);

            var config = await configProvider.GetAsync(ct);
            var blocked = await blockGateway.IsBlockedPairAsync(memberAId, memberBId, ct);

            RouteSnapshot? bestFirst = null;
            RouteSnapshot? bestSecond = null;
            MatchOutcome? bestOutcome = null;

            foreach (var first in firstRoutes.OrderBy(x => x.RouteId))
            {
                foreach (var second in secondRoutes.OrderBy(x => x.RouteId))
                {
                    if (first.Role == second.Role)
                        continue;

                    var outcome = calculator.Calculate(first, second, config, blocked);
                    if (!outcome.IsMatch)
                        continue;

                    if (bestOutcome == null || IsBetter(outcome, bestOutcome))
                    {
                        bestOutcome = outcome;
                        bestFirst = first;
                        bestSecond = second;
                    }
                }
            }

            if (bestOutcome == null || bestFirst == null || bestSecond == null)
                return await leadWriter.WithdrawPairAsync(memberAId, memberBId, ct);

            return await WritePairAsync(bestFirst, bestSecond, bestOutcome, ct);
        }

        public async Task<MatchingRun> RunAllAsync(long requestedBy, CancellationToken ct = default)
        {
            var run = MatchingRun.Create(MatchTrigger.ManualRecalculation, requestedBy);
            await _runRepository.Save(run);

            await ProcessRunAsync(run.Id, ct);
            return run;
        }

        public async Task ProcessRunAsync(long runId, CancellationToken ct = default)
        {
            var run = await _runRepository.Table.FirstOrDefaultAsync(x => x.Id == runId, ct);
            if (run == null)
                return;

            var created = 0;
            var updated = 0;
            var withdrawn = 0;
            var evaluated = 0;
            var matchedRoutePairs = new HashSet<string>(StringComparer.Ordinal);

            try
            {
                var snapshots = (await snapshotReader.GetAllActiveSnapshotsAsync(ct))
                    .OrderBy(x => x.RouteId)
                    .ToList();
                var config = await configProvider.GetAsync(ct);

                for (var i = 0; i < snapshots.Count; i++)
                {
                    var first = snapshots[i];
                    evaluated++;

                    for (var j = i + 1; j < snapshots.Count; j++)
                    {
                        var second = snapshots[j];
                        if (first.Role == second.Role)
                            continue;
                        if (!HasCityOverlap(first, second))
                            continue;

                        var key = PairRouteKey(first.RouteId, second.RouteId);
                        if (!matchedRoutePairs.Add(key))
                            continue;

                        var blocked = await blockGateway.IsBlockedPairAsync(
                            first.MemberId,
                            second.MemberId,
                            ct);
                        var outcome = calculator.Calculate(first, second, config, blocked);

                        if (!outcome.IsMatch)
                        {
                            withdrawn += await leadWriter.WithdrawPairAsync(
                                first.MemberId,
                                second.MemberId,
                                ct);
                            continue;
                        }

                        var forSideIsSaathi = first.Role == RouteType.Saathi;
                        var firstAction = await leadWriter.UpsertSideAsync(
                            first,
                            second,
                            outcome,
                            forSideIsSaathi,
                            ct);
                        var secondAction = await leadWriter.UpsertSideAsync(
                            second,
                            first,
                            outcome,
                            !forSideIsSaathi,
                            ct);

                        CountAction(firstAction, ref created, ref updated);
                        CountAction(secondAction, ref created, ref updated);
                    }
                }

                withdrawn += await WithdrawUnmatchedAsync(matchedRoutePairs, ct);

                run.RecordCounters(evaluated, created, updated, withdrawn);
                run.Complete(DateTime.UtcNow);
                await _runRepository.Save(run);
            }
            catch (Exception ex)
            {
                run.Fail(DateTime.UtcNow, ex.Message);
                await _runRepository.Save(run);
                throw;
            }
        }

        public Task<int> WithdrawForRouteAsync(long routeId, CancellationToken ct = default)
            => leadWriter.WithdrawForRouteAsync(routeId, ct);

        public Task<int> WithdrawForMemberAsync(long memberId, CancellationToken ct = default)
            => leadWriter.WithdrawForMemberAsync(memberId, ct);

        private async Task<int> WritePairAsync(
            RouteSnapshot first,
            RouteSnapshot second,
            MatchOutcome outcome,
            CancellationToken ct)
        {
            var forSideIsSaathi = first.Role == RouteType.Saathi;
            var firstAction = await leadWriter.UpsertSideAsync(first, second, outcome, forSideIsSaathi, ct);
            var secondAction = await leadWriter.UpsertSideAsync(second, first, outcome, !forSideIsSaathi, ct);

            var written = 0;
            if (firstAction != LeadWriteAction.Skipped)
                written++;
            if (secondAction != LeadWriteAction.Skipped)
                written++;
            return written;
        }

        private async Task WithdrawOrphansAsync(
            RouteSnapshot route,
            HashSet<long> matchedMembers,
            CancellationToken ct)
        {
            var leads = await _leadRepository.TableNoTracking
                .Where(x => (x.ForRouteId == route.RouteId || x.MatchedRouteId == route.RouteId)
                    && x.Status != LeadStatus.WithdrawnBySystem)
                .ToListAsync(ct);

            foreach (var lead in leads)
            {
                var otherMemberId = lead.ForRouteId == route.RouteId
                    ? lead.MatchedMemberId
                    : lead.ForMemberId;

                if (matchedMembers.Contains(otherMemberId))
                    continue;

                await leadWriter.WithdrawPairAsync(route.MemberId, otherMemberId, ct);
            }
        }

        private async Task<int> WithdrawUnmatchedAsync(
            HashSet<string> matchedRoutePairs,
            CancellationToken ct)
        {
            var leads = await _leadRepository.TableNoTracking
                .Where(x => x.Status != LeadStatus.WithdrawnBySystem)
                .ToListAsync(ct);

            var withdrawn = 0;
            foreach (var lead in leads)
            {
                var key = PairRouteKey(lead.ForRouteId, lead.MatchedRouteId);
                if (matchedRoutePairs.Contains(key))
                    continue;

                withdrawn += await leadWriter.WithdrawPairAsync(
                    lead.ForMemberId,
                    lead.MatchedMemberId,
                    ct);
            }

            return withdrawn;
        }

        private static bool IsBetter(MatchOutcome candidate, MatchOutcome current)
        {
            if (candidate.LegsMatched != current.LegsMatched)
                return candidate.LegsMatched > current.LegsMatched;

            if (candidate.FullRouteLegs != current.FullRouteLegs)
                return candidate.FullRouteLegs > current.FullRouteLegs;

            if (candidate.TotalSharedPoints != current.TotalSharedPoints)
                return candidate.TotalSharedPoints > current.TotalSharedPoints;

            if (candidate.AvgTimeGapMinutes != current.AvgTimeGapMinutes)
                return candidate.AvgTimeGapMinutes < current.AvgTimeGapMinutes;

            if (candidate.CommonDaysTotal != current.CommonDaysTotal)
                return candidate.CommonDaysTotal > current.CommonDaysTotal;

            return false;
        }

        private static void CountAction(LeadWriteAction action, ref int created, ref int updated)
        {
            if (action == LeadWriteAction.Created)
                created++;
            else if (action == LeadWriteAction.Updated)
                updated++;
        }

        private static string PairRouteKey(long first, long second)
            => first < second ? $"{first}:{second}" : $"{second}:{first}";

        private static bool HasCityOverlap(RouteSnapshot left, RouteSnapshot right)
            => CityKeys(left).Overlaps(CityKeys(right));

        private static HashSet<string> CityKeys(RouteSnapshot snapshot)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (snapshot.StartCityId.HasValue)
                set.Add($"id:{snapshot.StartCityId.Value}");
            else if (!string.IsNullOrWhiteSpace(snapshot.StartCityName))
                set.Add($"name:{snapshot.StartCityName.Trim()}");

            if (snapshot.EndCityId.HasValue)
                set.Add($"id:{snapshot.EndCityId.Value}");
            else if (!string.IsNullOrWhiteSpace(snapshot.EndCityName))
                set.Add($"name:{snapshot.EndCityName.Trim()}");

            return set;
        }
    }
}
