using Binsera.Core.Matching.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Matching.Domain.Raah
{
    public class MatchingRun : AuditableDomainBase
    {
        private MatchingRun()
        {
        }

        private MatchingRun(MatchTrigger trigger, long requestedBy)
        {
            Trigger = trigger;
            RequestedBy = requestedBy;
            Status = MatchingRunStatus.Running;
            StartedAt = DateTime.UtcNow;
        }

        public MatchTrigger Trigger { get; private set; }
        public MatchingRunStatus Status { get; private set; }
        public int RoutesEvaluated { get; private set; }
        public int LeadsCreated { get; private set; }
        public int LeadsUpdated { get; private set; }
        public int LeadsWithdrawn { get; private set; }
        public DateTime? StartedAt { get; private set; }
        public DateTime? CompletedAt { get; private set; }
        public long RequestedBy { get; private set; }
        public string ErrorSummary { get; private set; }

        public static MatchingRun Create(MatchTrigger trigger, long requestedBy)
            => new(trigger, requestedBy);

        public void RecordCounters(int routesEvaluated, int leadsCreated, int leadsUpdated, int leadsWithdrawn)
        {
            RoutesEvaluated = routesEvaluated;
            LeadsCreated = leadsCreated;
            LeadsUpdated = leadsUpdated;
            LeadsWithdrawn = leadsWithdrawn;
        }

        public void Complete(DateTime nowUtc)
        {
            Status = MatchingRunStatus.Completed;
            CompletedAt = nowUtc;
        }

        public void Fail(DateTime nowUtc, string errorSummary)
        {
            Status = MatchingRunStatus.Failed;
            CompletedAt = nowUtc;
            ErrorSummary = errorSummary?.Length > 2000 ? errorSummary[..2000] : errorSummary;
        }
    }
}
