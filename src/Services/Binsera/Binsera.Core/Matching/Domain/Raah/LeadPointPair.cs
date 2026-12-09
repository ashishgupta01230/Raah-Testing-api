using HautSphere.BuildingBlocks.Domain;

namespace Binsera.Core.Matching.Domain.Raah
{
    public class LeadPointPair : DomainBase
    {
        private LeadPointPair()
        {
        }

        private LeadPointPair(
            long leadLegResultId,
            int sequence,
            int forPointOrder,
            string forPointName,
            int matchedPointOrder,
            string matchedPointName,
            decimal similarity)
        {
            LeadLegResultId = leadLegResultId;
            Sequence = sequence;
            ForPointOrder = forPointOrder;
            ForPointName = forPointName;
            MatchedPointOrder = matchedPointOrder;
            MatchedPointName = matchedPointName;
            Similarity = similarity;
        }

        public long LeadLegResultId { get; private set; }
        public int Sequence { get; private set; }
        public int ForPointOrder { get; private set; }
        public string ForPointName { get; private set; }
        public int MatchedPointOrder { get; private set; }
        public string MatchedPointName { get; private set; }
        public decimal Similarity { get; private set; }

        public static LeadPointPair Create(
            long leadLegResultId,
            int sequence,
            int forPointOrder,
            string forPointName,
            int matchedPointOrder,
            string matchedPointName,
            decimal similarity)
            => new(leadLegResultId, sequence, forPointOrder, forPointName, matchedPointOrder, matchedPointName, similarity);
    }
}
