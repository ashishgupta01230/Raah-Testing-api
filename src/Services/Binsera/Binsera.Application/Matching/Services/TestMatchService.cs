using MatchType = Binsera.Core.Matching.Enums.MatchType;
using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Matching.Models.Raah;
using Binsera.Core.Routes.Enums;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Matching.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class TestMatchService(
        MatchCalculator calculator,
        IMatchConfigProvider configProvider) : ITestMatchService
    {
        public async Task<TestMatchResultDto> RunAsync(TestMatchRequest request, CancellationToken ct = default)
        {
            var result = new TestMatchResultDto();

            if (request?.Saathi == null || request.Raahi == null)
            {
                result.Result = "Enter valid sample legs to run the test.";
                return result;
            }

            if (!TryBuildLeg(request.Saathi, LegType.Going, out var saathiLeg)
                || !TryBuildLeg(request.Raahi, LegType.Going, out var raahiLeg))
            {
                result.Result = "Enter valid sample legs to run the test.";
                return result;
            }

            var config = await configProvider.GetAsync(ct);
            var saathi = new RouteSnapshot
            {
                MemberId = 1,
                RouteId = 1,
                RouteVersionId = 1,
                Role = RouteType.Saathi,
                RouteStatus = RouteStatus.Active,
                MemberStatus = "Active",
                StartCityName = request.Saathi.StartCity?.Trim(),
                EndCityName = request.Saathi.EndCity?.Trim(),
                Going = saathiLeg
            };
            var raahi = new RouteSnapshot
            {
                MemberId = 2,
                RouteId = 2,
                RouteVersionId = 2,
                Role = RouteType.Raahi,
                RouteStatus = RouteStatus.Active,
                MemberStatus = "Active",
                StartCityName = request.Raahi.StartCity?.Trim(),
                EndCityName = request.Raahi.EndCity?.Trim(),
                Going = raahiLeg
            };

            var cityOverlap = HasCityOverlap(saathi, raahi);
            result.EligibilityChecks = new List<TestMatchCheckDto>
            {
                new()
                {
                    Code = "OPPOSITE_ROLES",
                    Label = "One Saathi and one Raahi",
                    Passed = true,
                    Detail = "Saathi and Raahi sample legs supplied."
                },
                new()
                {
                    Code = "ROUTES_ACTIVE",
                    Label = "Both routes active",
                    Passed = true,
                    Detail = "Sample data is treated as active."
                },
                new()
                {
                    Code = "CITY_OVERLAP",
                    Label = "At least one shared city",
                    Passed = cityOverlap,
                    Detail = cityOverlap
                        ? "The routes share a start or end city."
                        : "The routes do not share a start or end city."
                }
            };
            result.Eligible = result.EligibilityChecks.All(x => x.Passed);

            var outcome = calculator.Calculate(saathi, raahi, config);
            var leg = outcome.Legs.FirstOrDefault();
            var daysOverlap = saathiLeg.Days.Overlaps(raahiLeg.Days);
            var rawDiff = Math.Abs(saathiLeg.DepartureMin - raahiLeg.DepartureMin);
            var timeDiff = Math.Min(rawDiff, 1440 - rawDiff);
            var sharedCount = leg?.SharedPoints.Count ?? 0;

            result.Legs.Add(new TestMatchLegDto
            {
                LegType = "Going",
                Passed = leg?.Matched == true,
                Checks = new List<TestMatchCheckDto>
                {
                    new()
                    {
                        Code = "COMMON_DAYS",
                        Label = "At least one common day",
                        Passed = daysOverlap,
                        Detail = daysOverlap
                            ? $"{leg?.CommonDays.Count ?? 0} common day(s)."
                            : "The legs have no common day."
                    },
                    new()
                    {
                        Code = "TIME_TOLERANCE",
                        Label = "Departure gap within tolerance",
                        Passed = timeDiff <= config.TimeToleranceMinutes,
                        Detail = $"{timeDiff} minute(s); allowed {config.TimeToleranceMinutes}."
                    },
                    new()
                    {
                        Code = "ALIGNED_POINTS",
                        Label = "Aligning points found",
                        Passed = sharedCount >= 2,
                        Detail = $"{sharedCount} aligned point(s)."
                    },
                    new()
                    {
                        Code = "MIN_OVERLAP",
                        Label = "Minimum shared points",
                        Passed = sharedCount >= config.MinSharedPoints,
                        Detail = $"{sharedCount} shared; required {config.MinSharedPoints}."
                    }
                },
                PointPairs = (leg?.SharedPoints ?? new List<PointPair>())
                    .Select(x => new TestMatchPointPairDto
                    {
                        ForOrder = x.AOrder,
                        ForName = x.AName,
                        MatchedOrder = x.BOrder,
                        MatchedName = x.BName,
                        Similarity = Math.Round(x.Similarity, 2)
                    })
                    .ToList(),
                Classification = leg == null || !leg.Matched
                    ? MatchType.None.ToString()
                    : leg.MatchType.ToString()
            });

            result.Result = outcome.IsMatch
                ? outcome.FullRouteLegs > 0 ? "Full Route" : "Useful Segment"
                : "No match";

            return result;
        }

        private static bool TryBuildLeg(SampleLegInput input, LegType legType, out LegSnapshot leg)
        {
            leg = null;

            if (input?.Points == null || input.Points.Count < 2)
                return false;

            var points = input.Points
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select((name, index) => new PointSnapshot { Order = index + 1, Name = name.Trim() })
                .ToList();

            if (points.Count < 2)
                return false;

            var days = new HashSet<TravelDay>();
            foreach (var day in input.Days ?? new List<string>())
            {
                if (Enum.TryParse<TravelDay>(day, true, out var parsed))
                    days.Add(parsed);
            }

            if (days.Count == 0)
                return false;

            if (!int.TryParse(input.DepartureTime?.Trim(), out var departureMin))
            {
                if (!TimeSpan.TryParse(input.DepartureTime, out var time))
                    return false;
                departureMin = (int)time.TotalMinutes;
            }

            leg = new LegSnapshot
            {
                LegType = legType,
                Points = points,
                Days = days,
                DepartureMin = departureMin
            };

            return true;
        }

        private static bool HasCityOverlap(RouteSnapshot left, RouteSnapshot right)
        {
            var leftCities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rightCities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(left.StartCityName))
                leftCities.Add(left.StartCityName.Trim());
            if (!string.IsNullOrWhiteSpace(left.EndCityName))
                leftCities.Add(left.EndCityName.Trim());
            if (!string.IsNullOrWhiteSpace(right.StartCityName))
                rightCities.Add(right.StartCityName.Trim());
            if (!string.IsNullOrWhiteSpace(right.EndCityName))
                rightCities.Add(right.EndCityName.Trim());

            return leftCities.Overlaps(rightCities);
        }
    }
}
