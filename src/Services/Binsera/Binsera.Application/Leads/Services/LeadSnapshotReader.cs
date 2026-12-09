using Binsera.Core.Leads.Contracts;
using Binsera.Core.Leads.Models.Raah;
using Binsera.Core.Matching.Domain.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Leads.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class LeadSnapshotReader(IUnitOfWork unitOfWork) : ILeadSnapshotReader
    {
        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();

        public async Task<LeadRequestSnapshot> GetForRequestAsync(
            long leadId,
            long senderMemberId,
            CancellationToken ct = default)
        {
            var lead = await _leadRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == senderMemberId, ct);

            if (lead == null)
                return null;

            var legs = await LeadLegBuilder.BuildAsync(unitOfWork, new[] { lead.Id }, "Member", ct);

            return new LeadRequestSnapshot
            {
                LeadId = lead.Id,
                LeadNumber = lead.LeadNumber,
                Status = lead.Status.ToString(),
                ForMemberId = lead.ForMemberId,
                MatchedMemberId = lead.MatchedMemberId,
                ForRouteId = lead.ForRouteId,
                MatchedRouteId = lead.MatchedRouteId,
                ForRouteVersionId = lead.ForRouteVersionId,
                MatchedRouteVersionId = lead.MatchedRouteVersionId,
                ForStartCity = lead.ForStartCity,
                ForEndCity = lead.ForEndCity,
                MatchedStartCity = lead.MatchedStartCity,
                MatchedEndCity = lead.MatchedEndCity,
                LegsMatched = lead.LegsMatched,
                FullRouteLegs = lead.FullRouteLegs,
                TotalSharedPoints = lead.TotalSharedPoints,
                AvgTimeGapMinutes = lead.AvgTimeGapMinutes,
                CommonDaysTotal = lead.CommonDaysTotal,
                Legs = legs.TryGetValue(lead.Id, out var list) ? list : new List<LeadLegSummaryDto>()
            };
        }
    }
}
