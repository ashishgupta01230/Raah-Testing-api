using Binsera.Core.Members.Models.Raah;

namespace Binsera.Core.Leads.Models.Raah
{
    public class PublicMemberCardDto
    {
        public long MemberId { get; set; }
        public string FullName { get; set; }
        public string PhotoUrl { get; set; }
        public string Gender { get; set; }
        public string JourneyRole { get; set; }
        public string Vehicle { get; set; }
        public bool EmailVerifiedBadge { get; set; }
        public RatingSummaryDto Rating { get; set; }
        public DateTime MemberSince { get; set; }
    }

    public class LeadCitiesDto
    {
        public string StartCity { get; set; }
        public string EndCity { get; set; }
    }

    public class LeadSharedPointDto
    {
        public int Order { get; set; }
        public string Name { get; set; }
        public string MatchedName { get; set; }
    }

    public class LeadLegSummaryDto
    {
        public string LegType { get; set; }
        public string LegState { get; set; }
        public string MatchType { get; set; }
        public string MatchLabel { get; set; }
        public List<LeadSharedPointDto> SharedPoints { get; set; } = new();
        public List<string> CommonDays { get; set; } = new();
        public string ViewerDepartureTime { get; set; }
        public string MatchedDepartureTime { get; set; }
        public int TimeDifferenceMinutes { get; set; }
    }

    public class LeadConnectionStateDto
    {
        public string State { get; set; }
        public bool CanConnect { get; set; }
        public int? DaysLeft { get; set; }
        public string DisabledReasonCode { get; set; }
        public string DisabledReasonMessage { get; set; }
        public long? IncomingConnectionId { get; set; }
        public long? OutgoingConnectionId { get; set; }
    }

    public class LeadListItemDto
    {
        public long LeadId { get; set; }
        public string LeadNumber { get; set; }
        public string Status { get; set; }
        public PublicMemberCardDto MatchedMember { get; set; }
        public LeadCitiesDto Cities { get; set; }
        public string ViewerRole { get; set; }
        public List<LeadLegSummaryDto> Legs { get; set; } = new();
        public LeadConnectionStateDto Connection { get; set; }
    }

    public class LeadListFiltersDto
    {
        public bool LegEnabled { get; set; }
        public bool GenderEnabled { get; set; }
    }

    public class LeadAppliedFiltersDto
    {
        public string Leg { get; set; }
        public string Gender { get; set; }
    }

    public class LeadListMetaDto
    {
        public string RoleHeading { get; set; }
        public int TotalAvailable { get; set; }
        public int TotalFiltered { get; set; }
        public int Shown { get; set; }
        public int PageSize { get; set; }
        public bool HasMore { get; set; }
        public string NextCursor { get; set; }
        public LeadListFiltersDto Filters { get; set; }
        public LeadAppliedFiltersDto Applied { get; set; }
        public bool MemberRestricted { get; set; }
        public DateTime? RestrictedUntil { get; set; }
    }

    public class LeadListResponseDto
    {
        public List<LeadListItemDto> Items { get; set; } = new();
        public LeadListMetaDto Meta { get; set; }
    }

    public class LeadWhyMatchDto
    {
        public string LegType { get; set; }
        public string MatchType { get; set; }
        public string MatchLabel { get; set; }
        public List<LeadSharedPointDto> SharedPoints { get; set; } = new();
        public List<string> CommonDays { get; set; } = new();
        public string ViewerDepartureTime { get; set; }
        public string MatchedDepartureTime { get; set; }
        public int TimeDifferenceMinutes { get; set; }
        public string SummaryLine { get; set; }
    }

    public class LeadWhyThisMatchDto
    {
        public List<LeadWhyMatchDto> PerLeg { get; set; } = new();
        public List<string> SummaryLines { get; set; } = new();
    }

    public class LeadActionsDto
    {
        public bool CanDismiss { get; set; }
        public bool CanUndoDismiss { get; set; }
        public bool CanConnect { get; set; }
        public bool CanReport { get; set; }
        public bool CanBlock { get; set; }
    }

    public class LeadDetailDto
    {
        public long LeadId { get; set; }
        public string LeadNumber { get; set; }
        public string Status { get; set; }
        public PublicMemberProfileDto MatchedMember { get; set; }
        public LeadCitiesDto Cities { get; set; }
        public string ViewerRole { get; set; }
        public List<LeadLegSummaryDto> Legs { get; set; } = new();
        public LeadConnectionStateDto Connection { get; set; }
        public PublicRouteSummaryDto ViewerRoute { get; set; }
        public PublicRouteSummaryDto MatchedRoute { get; set; }
        public LeadWhyThisMatchDto WhyThisMatch { get; set; }
        public LeadActionsDto Actions { get; set; }
    }

    public class DismissResultDto
    {
        public long LeadId { get; set; }
        public string Status { get; set; }
    }

    public class UndoDismissResultDto
    {
        public long LeadId { get; set; }
        public string Status { get; set; }
    }

    public class ConnectPreflightDto
    {
        public bool CanConnect { get; set; }
        public string State { get; set; }
        public string DisabledReasonCode { get; set; }
        public string DisabledReasonMessage { get; set; }
        public string RequestMessage { get; set; }
        public string MatchedMemberName { get; set; }
        public long? IncomingConnectionId { get; set; }
        public long? OutgoingConnectionId { get; set; }
        public int? DaysLeft { get; set; }
    }

    public class ConnectResultDto
    {
        public long ConnectionId { get; set; }
        public string ConnectionNumber { get; set; }
        public string ConnectionStatus { get; set; }
        public string LeadStatus { get; set; }
    }

    public class LeadHistoryItemDto
    {
        public DateTime OccurredOnUtc { get; set; }
        public string EventType { get; set; }
        public string Actor { get; set; }
        public string Detail { get; set; }
    }

    public class LeadListQuery
    {
        public string Leg { get; set; }
        public string Gender { get; set; }
        public int? Limit { get; set; }
        public string Cursor { get; set; }
    }
}
