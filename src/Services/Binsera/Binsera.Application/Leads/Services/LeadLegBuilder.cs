using Binsera.Core.Leads.Models.Raah;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;
using MatchType = Binsera.Core.Matching.Enums.MatchType;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Leads.Services
{
    internal static class LeadLegBuilder
    {
        private static readonly LegType[] LegOrder = { LegType.Going, LegType.Return };

        public static async Task<Dictionary<long, List<LeadLegSummaryDto>>> BuildAsync(
            IUnitOfWork unitOfWork,
            IEnumerable<long> leadIds,
            string viewerRole,
            CancellationToken ct)
        {
            var ids = leadIds.Distinct().ToList();
            var result = new Dictionary<long, List<LeadLegSummaryDto>>();
            if (ids.Count == 0)
                return result;

            var legRepository = unitOfWork.Repository<LeadLegResult>();
            var pointRepository = unitOfWork.Repository<LeadPointPair>();
            var dayRepository = unitOfWork.Repository<LeadCommonDay>();

            var legs = await legRepository.TableNoTracking
                .Where(x => ids.Contains(x.LeadId))
                .ToListAsync(ct);

            var legIds = legs.Select(x => x.Id).ToList();

            var points = legIds.Count == 0
                ? new List<LeadPointPair>()
                : await pointRepository.TableNoTracking
                    .Where(x => legIds.Contains(x.LeadLegResultId))
                    .ToListAsync(ct);

            var days = legIds.Count == 0
                ? new List<LeadCommonDay>()
                : await dayRepository.TableNoTracking
                    .Where(x => legIds.Contains(x.LeadLegResultId))
                    .ToListAsync(ct);

            var pointsByLeg = points
                .GroupBy(x => x.LeadLegResultId)
                .ToDictionary(x => x.Key, x => x.OrderBy(p => p.Sequence).ToList());
            var daysByLeg = days
                .GroupBy(x => x.LeadLegResultId)
                .ToDictionary(x => x.Key, x => x.OrderBy(d => d.DayOfWeek).Select(d => d.DayOfWeek).ToList());

            foreach (var leadId in ids)
            {
                var leadLegs = legs.Where(x => x.LeadId == leadId).ToList();
                var list = new List<LeadLegSummaryDto>();

                foreach (var legType in LegOrder)
                {
                    var row = leadLegs.FirstOrDefault(x => x.LegType == legType);
                    if (row == null)
                    {
                        list.Add(new LeadLegSummaryDto
                        {
                            LegType = legType.ToString(),
                            LegState = "NotEntered",
                            MatchType = "NoMatch",
                            SharedPoints = new List<LeadSharedPointDto>(),
                            CommonDays = new List<string>()
                        });
                        continue;
                    }

                    var matched = row.Matched && row.MatchType != MatchType.None;
                    var sharedPoints = pointsByLeg.TryGetValue(row.Id, out var pts)
                        ? pts.Select(p => new LeadSharedPointDto
                        {
                            Order = p.ForPointOrder,
                            Name = p.ForPointName,
                            MatchedName = p.MatchedPointName
                        }).ToList()
                        : new List<LeadSharedPointDto>();

                    var commonDays = daysByLeg.TryGetValue(row.Id, out var ds)
                        ? ds.Select(FormatDay).ToList()
                        : new List<string>();

                    list.Add(new LeadLegSummaryDto
                    {
                        LegType = legType.ToString(),
                        LegState = matched ? "Matched" : "NoMatch",
                        MatchType = matched ? row.MatchType.ToString() : "NoMatch",
                        MatchLabel = matched ? BuildMatchLabel(viewerRole, row.MatchType) : null,
                        SharedPoints = sharedPoints,
                        CommonDays = commonDays,
                        ViewerDepartureTime = FormatMinutes(row.ForDepartureMinutes),
                        MatchedDepartureTime = FormatMinutes(row.MatchedDepartureMinutes),
                        TimeDifferenceMinutes = row.TimeDifferenceMinutes
                    });
                }

                result[leadId] = list;
            }

            return result;
        }

        public static string BuildMatchLabel(string viewerRole, MatchType matchType)
        {
            var viewerIsSaathi = string.Equals(viewerRole, "Saathi", StringComparison.OrdinalIgnoreCase);

            return matchType switch
            {
                MatchType.FullRoute => viewerIsSaathi
                    ? "This Raahi covers your whole route"
                    : "Your route covers this Saathi's whole route",
                MatchType.UsefulSegment => viewerIsSaathi
                    ? "This Raahi shares part of your route"
                    : "You share part of this Saathi's route",
                _ => null
            };
        }

        public static string FormatMinutes(int minutes)
        {
            var normalized = ((minutes % 1440) + 1440) % 1440;
            return $"{normalized / 60:D2}:{normalized % 60:D2}";
        }

        public static string FormatDay(TravelDay day)
        {
            return day.ToString();
        }

        public static string BuildSummaryLine(LeadLegSummaryDto leg)
        {
            if (!string.Equals(leg.LegState, "Matched", StringComparison.OrdinalIgnoreCase))
                return $"No shared {leg.LegType.ToLowerInvariant()} route.";

            var points = leg.SharedPoints.Count == 0
                ? "none"
                : string.Join(", ", leg.SharedPoints.Select(x => x.Name));
            var days = leg.CommonDays.Count == 0
                ? "none"
                : FormatDayRange(leg.CommonDays);

            return $"Shared points: {points}. Common days: {days}. Time gap: {leg.TimeDifferenceMinutes} minutes.";
        }

        private static string FormatDayRange(IReadOnlyList<string> dayNames)
        {
            var order = new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            var indexes = dayNames
                .Select(d => Array.IndexOf(order, d))
                .Where(i => i >= 0)
                .OrderBy(i => i)
                .ToList();

            if (indexes.Count == 0)
                return string.Join(", ", dayNames);

            if (indexes.Count == 1)
                return order[indexes[0]];

            var consecutive = true;
            for (var i = 1; i < indexes.Count; i++)
            {
                if (indexes[i] != indexes[i - 1] + 1)
                {
                    consecutive = false;
                    break;
                }
            }

            return consecutive
                ? $"{order[indexes[0]]}–{order[indexes[^1]]}"
                : string.Join(", ", indexes.Select(i => order[i]));
        }
    }
}
