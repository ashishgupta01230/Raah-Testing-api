using Binsera.Core.Matching.Enums;
using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Matching.Domain.Raah
{
    public class MatchingJob : AuditableDomainBase
    {
        private MatchingJob()
        {
        }

        private MatchingJob(MatchTrigger trigger, long? routeId, long? memberAId, long? memberBId, long? runId, string dedupeKey)
        {
            Trigger = trigger;
            RouteId = routeId;
            MemberAId = memberAId;
            MemberBId = memberBId;
            RunId = runId;
            DedupeKey = dedupeKey;
            Status = MatchingJobStatus.Pending;
            EnqueuedAt = DateTime.UtcNow;
        }

        public MatchTrigger Trigger { get; private set; }
        public long? RouteId { get; private set; }
        public long? MemberAId { get; private set; }
        public long? MemberBId { get; private set; }
        public long? RunId { get; private set; }
        public MatchingJobStatus Status { get; private set; }
        public int Attempts { get; private set; }
        public DateTime? EnqueuedAt { get; private set; }
        public DateTime? StartedAt { get; private set; }
        public DateTime? CompletedAt { get; private set; }
        public string LastError { get; private set; }
        public string DedupeKey { get; private set; }

        public static MatchingJob Create(MatchTrigger trigger, long? routeId, long? memberAId, long? memberBId, long? runId, string dedupeKey)
            => new(trigger, routeId, memberAId, memberBId, runId, dedupeKey);

        public void MarkRunning(DateTime nowUtc)
        {
            Status = MatchingJobStatus.Running;
            StartedAt = nowUtc;
            Attempts++;
        }

        public void MarkDone(DateTime nowUtc)
        {
            Status = MatchingJobStatus.Done;
            CompletedAt = nowUtc;
            LastError = null;
        }

        public void MarkFailed(DateTime nowUtc, string error)
        {
            Status = MatchingJobStatus.Failed;
            CompletedAt = nowUtc;
            LastError = error?.Length > 1000 ? error[..1000] : error;
        }

        public void Retry()
        {
            Status = MatchingJobStatus.Pending;
            StartedAt = null;
            CompletedAt = null;
        }
    }
}
