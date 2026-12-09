using System.Security.Cryptography;
using System.Text;
using Binsera.Core.Leads.Contracts;
using Binsera.Core.Leads.Enums;
using Binsera.Core.Matching.Contracts;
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
    public class LeadWriter(
        IUnitOfWork unitOfWork,
        ILeadNumberGenerator leadNumberGenerator,
        ILeadHistoryWriter historyWriter) : ILeadWriter
    {
        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();
        private readonly IRepository<LeadLegResult> _legRepository = unitOfWork.Repository<LeadLegResult>();
        private readonly IRepository<LeadPointPair> _pointRepository = unitOfWork.Repository<LeadPointPair>();
        private readonly IRepository<LeadCommonDay> _dayRepository = unitOfWork.Repository<LeadCommonDay>();

        public async Task<LeadWriteAction> UpsertSideAsync(
            RouteSnapshot forSnapshot,
            RouteSnapshot matchedSnapshot,
            MatchOutcome outcome,
            bool forSideIsSaathi,
            CancellationToken ct = default)
        {
            var existing = await _leadRepository.Table
                .FirstOrDefaultAsync(
                    x => x.ForMemberId == forSnapshot.MemberId
                        && x.MatchedMemberId == matchedSnapshot.MemberId,
                    ct);

            var wasWithdrawn = existing?.Status == LeadStatus.WithdrawnBySystem;
            if (existing != null
                && !wasWithdrawn
                && string.Equals(existing.InputsHash, outcome.InputsHash, StringComparison.Ordinal)
                && existing.ForRouteVersionId == forSnapshot.RouteVersionId
                && existing.MatchedRouteVersionId == matchedSnapshot.RouteVersionId)
            {
                return LeadWriteAction.Skipped;
            }

            var isNew = existing == null;
            var lead = existing ?? Lead.Create(
                await leadNumberGenerator.NextAsync(ct),
                CreateMatchGroupId(forSnapshot.MemberId, matchedSnapshot.MemberId),
                forSnapshot.MemberId,
                matchedSnapshot.MemberId);

            lead.ApplyCalculation(
                forSnapshot.RouteId,
                matchedSnapshot.RouteId,
                forSnapshot.RouteVersionId,
                matchedSnapshot.RouteVersionId,
                forSnapshot.StartCityName,
                forSnapshot.EndCityName,
                matchedSnapshot.StartCityName,
                matchedSnapshot.EndCityName,
                outcome.LegsMatched,
                outcome.FullRouteLegs,
                outcome.TotalSharedPoints,
                outcome.AvgTimeGapMinutes,
                outcome.CommonDaysTotal,
                outcome.InputsHash,
                outcome.ConfigFingerprint,
                DateTime.UtcNow);

            if (wasWithdrawn)
                lead.Revive();

            await _leadRepository.Save(lead);

            await ReplaceLegDetailsAsync(lead.Id, outcome, forSideIsSaathi, ct);

            if (isNew)
                await historyWriter.AppendAsync(lead.Id, LeadHistoryEventType.Created, null, "Lead created", ct);
            else if (wasWithdrawn)
                await historyWriter.AppendAsync(lead.Id, LeadHistoryEventType.Revived, null, "Lead revived", ct);
            else
                await historyWriter.AppendAsync(lead.Id, LeadHistoryEventType.Updated, null, "Lead updated", ct);

            return isNew ? LeadWriteAction.Created : LeadWriteAction.Updated;
        }

        public async Task<int> WithdrawForRouteAsync(long routeId, CancellationToken ct = default)
        {
            var leads = await _leadRepository.Table
                .Where(x => (x.ForRouteId == routeId || x.MatchedRouteId == routeId)
                    && x.Status != LeadStatus.WithdrawnBySystem)
                .ToListAsync(ct);

            return await WithdrawAsync(leads, ct);
        }

        public async Task<int> WithdrawForMemberAsync(long memberId, CancellationToken ct = default)
        {
            var leads = await _leadRepository.Table
                .Where(x => (x.ForMemberId == memberId || x.MatchedMemberId == memberId)
                    && x.Status != LeadStatus.WithdrawnBySystem)
                .ToListAsync(ct);

            return await WithdrawAsync(leads, ct);
        }

        public async Task<int> WithdrawPairAsync(long memberAId, long memberBId, CancellationToken ct = default)
        {
            var leads = await _leadRepository.Table
                .Where(x => x.Status != LeadStatus.WithdrawnBySystem
                    && ((x.ForMemberId == memberAId && x.MatchedMemberId == memberBId)
                        || (x.ForMemberId == memberBId && x.MatchedMemberId == memberAId)))
                .ToListAsync(ct);

            return await WithdrawAsync(leads, ct);
        }

        public Task<int> WithdrawNoLongerMatchingAsync(
            long routeId,
            long routeVersionId,
            CancellationToken ct = default)
        {
            return Task.FromResult(0);
        }

        public async Task<int> WithdrawReturnOnlyLeadsAsync(
            long routeId,
            long routeVersionId,
            CancellationToken ct = default)
        {
            var leads = await _leadRepository.Table
                .Where(x => (x.ForRouteId == routeId || x.MatchedRouteId == routeId)
                    && x.Status != LeadStatus.WithdrawnBySystem)
                .ToListAsync(ct);

            if (leads.Count == 0)
                return 0;

            var leadIds = leads.Select(x => x.Id).ToList();
            var legResults = await _legRepository.Table
                .Where(x => leadIds.Contains(x.LeadId))
                .ToListAsync(ct);

            var toWithdraw = leads.Where(lead =>
            {
                var legs = legResults.Where(x => x.LeadId == lead.Id).ToList();
                var hasReturn = legs.Any(x => x.Matched && x.LegType == LegType.Return);
                var hasGoing = legs.Any(x => x.Matched && x.LegType == LegType.Going);
                return hasReturn && !hasGoing;
            }).ToList();

            return await WithdrawAsync(toWithdraw, ct);
        }

        private async Task<int> WithdrawAsync(List<Lead> leads, CancellationToken ct)
        {
            if (leads.Count == 0)
                return 0;

            foreach (var lead in leads)
                lead.Withdraw();

            await _leadRepository.SaveAll(leads);

            foreach (var lead in leads)
                await historyWriter.AppendAsync(
                    lead.Id,
                    LeadHistoryEventType.WithdrawnBySystem,
                    null,
                    "Lead withdrawn by the system",
                    ct);

            return leads.Count;
        }

        private async Task ReplaceLegDetailsAsync(
            long leadId,
            MatchOutcome outcome,
            bool forSideIsSaathi,
            CancellationToken ct)
        {
            var oldLegs = await _legRepository.Table
                .Where(x => x.LeadId == leadId)
                .ToListAsync(ct);

            if (oldLegs.Count > 0)
            {
                var oldLegIds = oldLegs.Select(x => x.Id).ToList();

                var oldPairs = await _pointRepository.Table
                    .Where(x => oldLegIds.Contains(x.LeadLegResultId))
                    .ToListAsync(ct);
                if (oldPairs.Count > 0)
                    await _pointRepository.DeleteRangeAsyn(oldPairs);

                var oldDays = await _dayRepository.Table
                    .Where(x => oldLegIds.Contains(x.LeadLegResultId))
                    .ToListAsync(ct);
                if (oldDays.Count > 0)
                    await _dayRepository.DeleteRangeAsyn(oldDays);

                await _legRepository.DeleteRangeAsyn(oldLegs);
            }

            if (outcome.Legs.Count == 0)
                return;

            var newLegs = new List<LeadLegResult>();
            foreach (var leg in outcome.Legs)
            {
                var row = LeadLegResult.Create(leadId, leg.LegType);
                row.Apply(
                    leg.Matched,
                    leg.MatchType,
                    leg.SharedPoints.Count,
                    leg.TimeDifferenceMinutes,
                    leg.CommonDaysCount,
                    forSideIsSaathi ? leg.ForDepartureMinutes : leg.MatchedDepartureMinutes,
                    forSideIsSaathi ? leg.MatchedDepartureMinutes : leg.ForDepartureMinutes);
                newLegs.Add(row);
            }

            await _legRepository.SaveAll(newLegs);

            var pointRows = new List<LeadPointPair>();
            var dayRows = new List<LeadCommonDay>();

            foreach (var leg in outcome.Legs)
            {
                var legRow = newLegs.First(x => x.LegType == leg.LegType);

                var sequence = 0;
                foreach (var point in leg.SharedPoints)
                {
                    sequence++;
                    pointRows.Add(forSideIsSaathi
                        ? LeadPointPair.Create(
                            legRow.Id,
                            sequence,
                            point.AOrder,
                            point.AName,
                            point.BOrder,
                            point.BName,
                            (decimal)Math.Round(point.Similarity, 2))
                        : LeadPointPair.Create(
                            legRow.Id,
                            sequence,
                            point.BOrder,
                            point.BName,
                            point.AOrder,
                            point.AName,
                            (decimal)Math.Round(point.Similarity, 2)));
                }

                foreach (var day in leg.CommonDays)
                    dayRows.Add(LeadCommonDay.Create(legRow.Id, day));
            }

            if (pointRows.Count > 0)
                await _pointRepository.SaveAll(pointRows);
            if (dayRows.Count > 0)
                await _dayRepository.SaveAll(dayRows);
        }

        private static Guid CreateMatchGroupId(long memberAId, long memberBId)
        {
            var first = Math.Min(memberAId, memberBId);
            var second = Math.Max(memberAId, memberBId);
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"match:{first}:{second}"));
            return new Guid(bytes[..16]);
        }
    }
}
