using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Leads.Contracts;
using Binsera.Core.Leads.Contracts.Gateways;
using Binsera.Core.Leads.Enums;
using Binsera.Core.Leads.Models.Raah;
using Binsera.Core.Matching.Contracts.Gateways;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Matching.Models.Raah;
using MatchType = Binsera.Core.Matching.Enums.MatchType;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Domain;
using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Members.Models.Raah;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Application.Attributes;
using LeadHistoryEntity = Binsera.Core.Leads.Domain.Raah.LeadHistory;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Leads.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class LeadQueryService(
        IUnitOfWork unitOfWork,
        IPublicMemberProfileService publicMemberProfileService,
        IRouteSnapshotReader routeSnapshotReader,
        IConnectionRequestGateway connectionRequestGateway,
        IInteractionPolicyGateway interactionPolicyGateway,
        IMemberStatusReader memberStatusReader,
        IAppConfigReader config,
        ILeadHistoryWriter historyWriter) : ILeadQueryService
    {
        private const int DefaultPageSize = 20;
        private const string DefaultRequestMessage = "Hello, I want to connect with you";

        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();
        private readonly IRepository<LeadLegResult> _legRepository = unitOfWork.Repository<LeadLegResult>();
        private readonly IRepository<Member> _memberRepository = unitOfWork.Repository<Member>();
        private readonly IRepository<MemberProfile> _profileRepository = unitOfWork.Repository<MemberProfile>();
        private readonly IRepository<LeadHistoryEntity> _historyRepository = unitOfWork.Repository<Core.Leads.Domain.Raah.LeadHistory>();

        public async Task<ProfileResult<LeadListResponseDto>> GetListAsync(
            long viewerMemberId,
            LeadListQuery query,
            CancellationToken ct = default)
        {
            var pageSize = GetPageSize();
            var legEnabled = IsEnabled(config.GetString(RaahConfigKeys.LegFilterEnabled, "Yes"));
            var genderEnabled = IsEnabled(config.GetString(RaahConfigKeys.GenderFilterEnabled, "Yes"));

            if (!TryParseLeg(query.Leg, out var leg))
                return ProfileResult<LeadListResponseDto>.Fail(400, "LEAD_FILTER_INVALID", "Choose a valid filter.");

            if (!TryParseGender(query.Gender, out var gender))
                return ProfileResult<LeadListResponseDto>.Fail(400, "LEAD_FILTER_INVALID", "Choose a valid filter.");

            if (!legEnabled)
                leg = LegFilter.Any;
            if (!genderEnabled)
                gender = GenderFilter.Any;

            if (query.Limit.HasValue && (query.Limit.Value < 1 || query.Limit.Value > pageSize))
                return ProfileResult<LeadListResponseDto>.Fail(400, "LEAD_LIMIT_INVALID", "Choose a valid page size.");

            var limit = query.Limit ?? pageSize;
            var filterHash = $"list:{leg.ToString().ToLowerInvariant()}:{gender.ToString().ToLowerInvariant()}";

            LeadCursor cursor = null;
            if (!string.IsNullOrWhiteSpace(query.Cursor))
            {
                if (!LeadCursorCodec.TryDecode(query.Cursor, out cursor)
                    || !string.Equals(cursor.Mode, "list", StringComparison.Ordinal)
                    || !string.Equals(cursor.FilterHash, filterHash, StringComparison.Ordinal))
                {
                    return ProfileResult<LeadListResponseDto>.Fail(400, "CURSOR_INVALID", "Refresh the list and try again.");
                }
            }

            var viewerRole = await GetViewerRoleAsync(viewerMemberId, ct);

            var baseQuery = _leadRepository.TableNoTracking
                .Where(x => x.ForMemberId == viewerMemberId
                    && (x.Status == LeadStatus.New
                        || x.Status == LeadStatus.Viewed
                        || x.Status == LeadStatus.Requested));

            var totalAvailable = await baseQuery.CountAsync(ct);

            var filteredQuery = ApplyFilters(baseQuery, leg, gender);
            var totalFiltered = await filteredQuery.CountAsync(ct);

            if (cursor != null)
                filteredQuery = ApplyListCursor(filteredQuery, cursor);

            var leads = await filteredQuery
                .OrderByDescending(x => x.LegsMatched)
                .ThenByDescending(x => x.FullRouteLegs)
                .ThenByDescending(x => x.TotalSharedPoints)
                .ThenBy(x => x.AvgTimeGapMinutes)
                .ThenByDescending(x => x.CommonDaysTotal)
                .ThenBy(x => x.CreatedDate)
                .ThenBy(x => x.LeadNumber)
                .Take(limit + 1)
                .ToListAsync(ct);

            var hasMore = leads.Count > limit;
            var page = hasMore ? leads.Take(limit).ToList() : leads;

            var items = await BuildItemsAsync(viewerMemberId, viewerRole, page, ct);
            var restriction = await GetRestrictionAsync(viewerMemberId, ct);

            return ProfileResult<LeadListResponseDto>.Ok(new LeadListResponseDto
            {
                Items = items,
                Meta = new LeadListMetaDto
                {
                    RoleHeading = viewerRole == "Saathi" ? "Raahis for you" : "Saathis for you",
                    TotalAvailable = totalAvailable,
                    TotalFiltered = totalFiltered,
                    Shown = items.Count,
                    PageSize = pageSize,
                    HasMore = hasMore,
                    NextCursor = hasMore && page.Count > 0
                        ? EncodeListCursor(page[^1], filterHash)
                        : null,
                    Filters = new LeadListFiltersDto
                    {
                        LegEnabled = legEnabled,
                        GenderEnabled = genderEnabled
                    },
                    Applied = new LeadAppliedFiltersDto
                    {
                        Leg = leg.ToString().ToLowerInvariant(),
                        Gender = gender.ToString().ToLowerInvariant()
                    },
                    MemberRestricted = restriction.restricted,
                    RestrictedUntil = restriction.until
                }
            });
        }

        public async Task<ProfileResult<LeadListResponseDto>> GetDismissedAsync(
            long viewerMemberId,
            int? limit,
            string cursorToken,
            CancellationToken ct = default)
        {
            var pageSize = GetPageSize();

            if (limit.HasValue && (limit.Value < 1 || limit.Value > pageSize))
                return ProfileResult<LeadListResponseDto>.Fail(400, "LEAD_LIMIT_INVALID", "Choose a valid page size.");

            var take = limit ?? pageSize;

            LeadCursor cursor = null;
            if (!string.IsNullOrWhiteSpace(cursorToken))
            {
                if (!LeadCursorCodec.TryDecode(cursorToken, out cursor)
                    || !string.Equals(cursor.Mode, "dismissed", StringComparison.Ordinal))
                {
                    return ProfileResult<LeadListResponseDto>.Fail(400, "CURSOR_INVALID", "Refresh the list and try again.");
                }
            }

            var viewerRole = await GetViewerRoleAsync(viewerMemberId, ct);

            var baseQuery = _leadRepository.TableNoTracking
                .Where(x => x.ForMemberId == viewerMemberId
                    && x.Status == LeadStatus.Dismissed);

            var total = await baseQuery.CountAsync(ct);

            if (cursor != null)
            {
                var cursorDate = cursor.DismissedOnUtc;
                var cursorNumber = cursor.LeadNumber;
                baseQuery = baseQuery.Where(x =>
                    (x.DismissedOnUtc ?? x.CreatedDate) < cursorDate
                    || ((x.DismissedOnUtc ?? x.CreatedDate) == cursorDate
                        && x.LeadNumber.CompareTo(cursorNumber) > 0));
            }

            var leads = await baseQuery
                .OrderByDescending(x => x.DismissedOnUtc ?? x.CreatedDate)
                .ThenBy(x => x.LeadNumber)
                .Take(take + 1)
                .ToListAsync(ct);

            var hasMore = leads.Count > take;
            var page = hasMore ? leads.Take(take).ToList() : leads;

            var items = await BuildItemsAsync(viewerMemberId, viewerRole, page, ct);
            var restriction = await GetRestrictionAsync(viewerMemberId, ct);

            return ProfileResult<LeadListResponseDto>.Ok(new LeadListResponseDto
            {
                Items = items,
                Meta = new LeadListMetaDto
                {
                    RoleHeading = "Dismissed leads",
                    TotalAvailable = total,
                    TotalFiltered = total,
                    Shown = items.Count,
                    PageSize = pageSize,
                    HasMore = hasMore,
                    NextCursor = hasMore && page.Count > 0
                        ? EncodeDismissedCursor(page[^1])
                        : null,
                    Filters = new LeadListFiltersDto(),
                    Applied = new LeadAppliedFiltersDto(),
                    MemberRestricted = restriction.restricted,
                    RestrictedUntil = restriction.until
                }
            });
        }

        public async Task<ProfileResult<LeadDetailDto>> GetDetailAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            var lead = await _leadRepository.Table
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == viewerMemberId, ct);

            if (lead == null)
                return ProfileResult<LeadDetailDto>.Fail(404, "LEAD_NOT_FOUND", "This lead is not available.");

            if (lead.Status == LeadStatus.WithdrawnBySystem)
                return ProfileResult<LeadDetailDto>.Fail(409, "LEAD_WITHDRAWN", "This person is no longer available.");

            var viewerRole = await GetViewerRoleAsync(viewerMemberId, ct);

            if (lead.Status == LeadStatus.New)
            {
                lead.MarkViewed(DateTime.UtcNow);
                await _leadRepository.Save(lead);
                await historyWriter.AppendAsync(
                    lead.Id,
                    LeadHistoryEventType.Viewed,
                    viewerMemberId,
                    "Lead viewed",
                    ct);
            }

            var legsByLead = await LeadLegBuilder.BuildAsync(unitOfWork, new[] { lead.Id }, viewerRole, ct);
            var legs = legsByLead.TryGetValue(lead.Id, out var builtLegs)
                ? builtLegs
                : new List<LeadLegSummaryDto>();

            var profile = await publicMemberProfileService.GetAsync(lead.MatchedMemberId, viewerMemberId, ct);
            var eligibility = await connectionRequestGateway.GetEligibilityAsync(
                viewerMemberId,
                lead.MatchedMemberId,
                lead.Id,
                ct);

            var canReport = await interactionPolicyGateway.CanReportAsync(viewerMemberId, lead.MatchedMemberId, ct);
            var canBlock = await interactionPolicyGateway.CanBlockAsync(viewerMemberId, lead.MatchedMemberId, ct);

            var viewerRoute = await LoadRouteAsync(lead.ForRouteId, ct);
            var matchedRoute = await LoadRouteAsync(lead.MatchedRouteId, ct);

            var why = BuildWhyThisMatch(legs);

            return ProfileResult<LeadDetailDto>.Ok(new LeadDetailDto
            {
                LeadId = lead.Id,
                LeadNumber = lead.LeadNumber,
                Status = lead.Status.ToString(),
                MatchedMember = profile.Success ? profile.Data : null,
                Cities = new LeadCitiesDto
                {
                    StartCity = lead.MatchedStartCity,
                    EndCity = lead.MatchedEndCity
                },
                ViewerRole = viewerRole,
                Legs = legs,
                Connection = MapEligibility(eligibility),
                ViewerRoute = viewerRoute,
                MatchedRoute = matchedRoute,
                WhyThisMatch = why,
                Actions = new LeadActionsDto
                {
                    CanDismiss = lead.Status == LeadStatus.New
                        || lead.Status == LeadStatus.Viewed,
                    CanUndoDismiss = lead.Status == LeadStatus.Dismissed,
                    CanConnect = eligibility.CanConnect,
                    CanReport = canReport,
                    CanBlock = canBlock
                }
            });
        }

        public async Task<ProfileResult<IReadOnlyList<LeadHistoryItemDto>>> GetHistoryAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            var lead = await _leadRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == viewerMemberId, ct);

            if (lead == null)
                return ProfileResult<IReadOnlyList<LeadHistoryItemDto>>.Fail(
                    404, "LEAD_NOT_FOUND", "This lead is not available.");

            var events = await _historyRepository.TableNoTracking
                .Where(x => x.LeadId == leadId)
                .OrderBy(x => x.OccurredOnUtc)
                .ToListAsync(ct);

            var items = new List<LeadHistoryItemDto>();
            if (!events.Any(x => x.EventType == LeadHistoryEventType.Created))
            {
                items.Add(new LeadHistoryItemDto
                {
                    OccurredOnUtc = lead.CreatedDate,
                    EventType = LeadHistoryEventType.Created.ToString(),
                    Actor = "System",
                    Detail = "Lead created"
                });
            }

            foreach (var item in events)
            {
                items.Add(new LeadHistoryItemDto
                {
                    OccurredOnUtc = item.OccurredOnUtc,
                    EventType = item.EventType.ToString(),
                    Actor = item.ActorMemberId == viewerMemberId ? "You" : "System",
                    Detail = item.Detail
                });
            }

            return ProfileResult<IReadOnlyList<LeadHistoryItemDto>>.Ok(items);
        }

        private IQueryable<Lead> ApplyFilters(IQueryable<Lead> query, LegFilter leg, GenderFilter gender)
        {
            if (leg != LegFilter.Any)
            {
                var legType = leg == LegFilter.Going ? LegType.Going : LegType.Return;
                query = query.Where(x => _legRepository.TableNoTracking.Any(r =>
                    r.LeadId == x.Id
                    && r.LegType == legType
                    && r.MatchType != MatchType.None));
            }

            if (gender != GenderFilter.Any)
            {
                var genderValue = (int)gender;
                query = query.Where(x => _memberRepository.TableNoTracking.Any(m =>
                    m.Id == x.MatchedMemberId && m.Gender == genderValue));
            }

            return query;
        }

        private static IQueryable<Lead> ApplyListCursor(IQueryable<Lead> query, LeadCursor cursor)
        {
            var cm = cursor.LegsMatched;
            var cf = cursor.FullRouteLegs;
            var cp = cursor.TotalSharedPoints;
            var cg = cursor.AvgTimeGapMinutes;
            var cd = cursor.CommonDaysTotal;
            var cc = cursor.CreatedDateUtc;
            var cn = cursor.LeadNumber;

            return query.Where(x =>
                x.LegsMatched < cm
                || (x.LegsMatched == cm && x.FullRouteLegs < cf)
                || (x.LegsMatched == cm && x.FullRouteLegs == cf && x.TotalSharedPoints < cp)
                || (x.LegsMatched == cm && x.FullRouteLegs == cf && x.TotalSharedPoints == cp && x.AvgTimeGapMinutes > cg)
                || (x.LegsMatched == cm && x.FullRouteLegs == cf && x.TotalSharedPoints == cp && x.AvgTimeGapMinutes == cg && x.CommonDaysTotal < cd)
                || (x.LegsMatched == cm && x.FullRouteLegs == cf && x.TotalSharedPoints == cp && x.AvgTimeGapMinutes == cg && x.CommonDaysTotal == cd && x.CreatedDate > cc)
                || (x.LegsMatched == cm && x.FullRouteLegs == cf && x.TotalSharedPoints == cp && x.AvgTimeGapMinutes == cg && x.CommonDaysTotal == cd && x.CreatedDate == cc && x.LeadNumber.CompareTo(cn) > 0));
        }

        private async Task<List<LeadListItemDto>> BuildItemsAsync(
            long viewerMemberId,
            string viewerRole,
            List<Lead> leads,
            CancellationToken ct)
        {
            var matchedIds = leads.Select(x => x.MatchedMemberId).Distinct().ToList();
            var states = await connectionRequestGateway.GetStatesAsync(viewerMemberId, matchedIds, ct);
            var legsByLead = await LeadLegBuilder.BuildAsync(unitOfWork, leads.Select(x => x.Id), viewerRole, ct);

            var items = new List<LeadListItemDto>(leads.Count);
            foreach (var lead in leads)
            {
                var profile = await publicMemberProfileService.GetAsync(lead.MatchedMemberId, viewerMemberId, ct);
                var card = profile.Success
                    ? MapCard(profile.Data)
                    : new PublicMemberCardDto { MemberId = lead.MatchedMemberId };

                states.TryGetValue(lead.MatchedMemberId, out var state);

                items.Add(new LeadListItemDto
                {
                    LeadId = lead.Id,
                    LeadNumber = lead.LeadNumber,
                    Status = lead.Status.ToString(),
                    MatchedMember = card,
                    Cities = new LeadCitiesDto
                    {
                        StartCity = lead.MatchedStartCity,
                        EndCity = lead.MatchedEndCity
                    },
                    ViewerRole = viewerRole,
                    Legs = legsByLead.TryGetValue(lead.Id, out var legs)
                        ? legs
                        : new List<LeadLegSummaryDto>(),
                    Connection = new LeadConnectionStateDto
                    {
                        State = state.ToString(),
                        CanConnect = false
                    }
                });
            }

            return items;
        }

        private static PublicMemberCardDto MapCard(PublicMemberProfileDto profile)
        {
            if (profile == null)
                return null;

            return new PublicMemberCardDto
            {
                MemberId = profile.MemberId,
                FullName = profile.FullName,
                PhotoUrl = profile.PhotoUrl,
                Gender = profile.Gender,
                JourneyRole = profile.JourneyRole,
                Vehicle = profile.Vehicle,
                EmailVerifiedBadge = profile.EmailVerifiedBadge,
                Rating = profile.Rating,
                MemberSince = profile.MemberSince
            };
        }

        private static LeadConnectionStateDto MapEligibility(ConnectionEligibility eligibility)
        {
            return new LeadConnectionStateDto
            {
                State = eligibility.State.ToString(),
                CanConnect = eligibility.CanConnect,
                DaysLeft = eligibility.DaysLeft,
                DisabledReasonCode = eligibility.DisabledReasonCode,
                DisabledReasonMessage = eligibility.DisabledReasonMessage,
                IncomingConnectionId = eligibility.IncomingConnectionId,
                OutgoingConnectionId = eligibility.OutgoingConnectionId
            };
        }

        private static LeadWhyThisMatchDto BuildWhyThisMatch(List<LeadLegSummaryDto> legs)
        {
            var perLeg = legs.Select(leg => new LeadWhyMatchDto
            {
                LegType = leg.LegType,
                MatchType = leg.MatchType,
                MatchLabel = leg.MatchLabel,
                SharedPoints = leg.SharedPoints,
                CommonDays = leg.CommonDays,
                ViewerDepartureTime = leg.ViewerDepartureTime,
                MatchedDepartureTime = leg.MatchedDepartureTime,
                TimeDifferenceMinutes = leg.TimeDifferenceMinutes,
                SummaryLine = LeadLegBuilder.BuildSummaryLine(leg)
            }).ToList();

            var summaryLines = perLeg
                .Where(x => string.Equals(x.MatchType, "FullRoute", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(x.MatchType, "UsefulSegment", StringComparison.OrdinalIgnoreCase))
                .Select(x => x.SummaryLine)
                .ToList();

            if (summaryLines.Count == 0)
                summaryLines.Add("No shared route on this lead.");

            return new LeadWhyThisMatchDto
            {
                PerLeg = perLeg,
                SummaryLines = summaryLines
            };
        }

        private async Task<PublicRouteSummaryDto> LoadRouteAsync(long routeId, CancellationToken ct)
        {
            if (routeId <= 0)
                return null;

            var snapshot = await routeSnapshotReader.GetRouteSnapshotAsync(routeId, ct);
            if (snapshot == null)
                return null;

            return new PublicRouteSummaryDto
            {
                RouteNumber = null,
                StartCity = snapshot.StartCityName,
                EndCity = snapshot.EndCityName,
                Going = MapLeg(snapshot.Going),
                Return = MapLeg(snapshot.Return)
            };
        }

        private static PublicLegDto MapLeg(LegSnapshot leg)
        {
            if (leg == null)
                return null;

            return new PublicLegDto
            {
                Points = leg.Points
                    .OrderBy(p => p.Order)
                    .Select(p => new PublicPointDto { Order = p.Order, Name = p.Name })
                    .ToList(),
                Days = leg.Days
                    .OrderBy(d => d)
                    .Select(d => d.ToString())
                    .ToList(),
                DepartureTime = LeadLegBuilder.FormatMinutes(leg.DepartureMin)
            };
        }

        private async Task<string> GetViewerRoleAsync(long viewerMemberId, CancellationToken ct)
        {
            var profile = await _profileRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.MemberId == viewerMemberId, ct);

            return profile?.JourneyRole.ToString() ?? "Saathi";
        }

        private async Task<(bool restricted, DateTime? until)> GetRestrictionAsync(long viewerMemberId, CancellationToken ct)
        {
            var statuses = await memberStatusReader.GetStatusesAsync(new[] { viewerMemberId }, ct);
            statuses.TryGetValue(viewerMemberId, out var status);

            var restricted = string.Equals(status, "Restricted", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Suspended", StringComparison.OrdinalIgnoreCase);

            return (restricted, null);
        }

        private int GetPageSize()
        {
            var configured = config.GetInt(RaahConfigKeys.LeadPageSize, DefaultPageSize);
            return configured is >= 5 and <= 100 ? configured : DefaultPageSize;
        }

        private static string EncodeListCursor(Lead lead, string filterHash)
        {
            return LeadCursorCodec.Encode(new LeadCursor
            {
                Mode = "list",
                FilterHash = filterHash,
                LegsMatched = lead.LegsMatched,
                FullRouteLegs = lead.FullRouteLegs,
                TotalSharedPoints = lead.TotalSharedPoints,
                AvgTimeGapMinutes = lead.AvgTimeGapMinutes,
                CommonDaysTotal = lead.CommonDaysTotal,
                CreatedDateUtc = lead.CreatedDate,
                LeadNumber = lead.LeadNumber
            });
        }

        private static string EncodeDismissedCursor(Lead lead)
        {
            return LeadCursorCodec.Encode(new LeadCursor
            {
                Mode = "dismissed",
                FilterHash = "dismissed",
                DismissedOnUtc = lead.DismissedOnUtc ?? lead.CreatedDate,
                LeadNumber = lead.LeadNumber
            });
        }

        private static bool TryParseLeg(string raw, out LegFilter leg)
        {
            leg = LegFilter.Any;
            if (string.IsNullOrWhiteSpace(raw))
                return true;

            switch (raw.Trim().ToLowerInvariant())
            {
                case "any":
                    leg = LegFilter.Any;
                    return true;
                case "going":
                    leg = LegFilter.Going;
                    return true;
                case "return":
                    leg = LegFilter.Return;
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryParseGender(string raw, out GenderFilter gender)
        {
            gender = GenderFilter.Any;
            if (string.IsNullOrWhiteSpace(raw))
                return true;

            switch (raw.Trim().ToLowerInvariant())
            {
                case "any":
                    gender = GenderFilter.Any;
                    return true;
                case "male":
                    gender = GenderFilter.Male;
                    return true;
                case "female":
                    gender = GenderFilter.Female;
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsEnabled(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            return value.Trim().ToLowerInvariant() is "yes" or "true" or "1" or "enabled";
        }
    }
}
