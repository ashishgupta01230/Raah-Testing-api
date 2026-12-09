using Binsera.Core.Leads.Contracts;
using Binsera.Core.Leads.Domain.Raah;
using Binsera.Core.Leads.Enums;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;

namespace Binsera.Application.Leads.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class LeadHistoryWriter(IUnitOfWork unitOfWork) : ILeadHistoryWriter
    {
        private readonly IRepository<LeadHistory> _repository = unitOfWork.Repository<LeadHistory>();

        public async Task AppendAsync(
            long leadId,
            LeadHistoryEventType eventType,
            long? actorMemberId,
            string detail,
            CancellationToken ct = default)
        {
            var actorType = actorMemberId.HasValue
                ? LeadHistoryActorType.Member
                : LeadHistoryActorType.System;

            var entry = LeadHistory.Create(
                leadId,
                eventType,
                actorType,
                actorMemberId,
                detail,
                DateTime.UtcNow);

            await _repository.Save(entry);
        }
    }
}
