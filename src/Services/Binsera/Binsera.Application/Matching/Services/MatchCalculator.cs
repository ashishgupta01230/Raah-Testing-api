using System.Security.Cryptography;
using System.Text;
using Binsera.Core.Matching.Models.Raah;
using Binsera.Core.Routes.Contracts;
using Binsera.Core.Routes.Enums;
using Binsera.Core.Routes.Models.Raah;
using MatchType = Binsera.Core.Matching.Enums.MatchType;

namespace Binsera.Application.Matching.Services
{
    public class MatchCalculator(IPointMatchService pointMatchService)
    {
        public MatchOutcome Calculate(
            RouteSnapshot first,
            RouteSnapshot second,
            MatchConfig config,
            bool isBlocked = false)
        {
            var outcome = new MatchOutcome
            {
                InputsHash = ComputeInputsHash(first, second, config),
                ConfigFingerprint = config.Fingerprint
            };

            if (first.Role == second.Role)
                return Fail(outcome, EligibilityReasons.SameRole);

            var saathi = first.Role == RouteType.Saathi ? first : second;
            var raahi = first.Role == RouteType.Saathi ? second : first;

            if (saathi.RouteStatus != RouteStatus.Active || raahi.RouteStatus != RouteStatus.Active)
                return Fail(outcome, EligibilityReasons.RouteNotActive);

            if (!IsMatchableMemberStatus(saathi.MemberStatus) || !IsMatchableMemberStatus(raahi.MemberStatus))
                return Fail(outcome, EligibilityReasons.MemberNotActive);

            if (!HasCityOverlap(saathi, raahi))
                return Fail(outcome, EligibilityReasons.NoCityOverlap);

            if (isBlocked)
                return Fail(outcome, EligibilityReasons.Blocked);

            var legResults = new List<LegMatchResult>();
            legResults.AddRange(EvaluateLeg(saathi.Going, raahi.Going, config));
            legResults.AddRange(EvaluateLeg(saathi.Return, raahi.Return, config));

            outcome.Legs = legResults;

            var matchedLegs = legResults.Where(x => x.Matched).ToList();
            if (matchedLegs.Count == 0)
                return Fail(outcome, EligibilityReasons.NoLegMatch);

            outcome.IsMatch = true;
            outcome.EligibilityReason = EligibilityReasons.Eligible;
            outcome.LegsMatched = matchedLegs.Count;
            outcome.FullRouteLegs = matchedLegs.Count(x => x.MatchType == MatchType.FullRoute);
            outcome.TotalSharedPoints = matchedLegs.Sum(x => x.SharedPoints.Count);
            outcome.CommonDaysTotal = matchedLegs.Sum(x => x.CommonDaysCount);
            outcome.AvgTimeGapMinutes = Math.Round(
                (decimal)matchedLegs.Average(x => (double)x.TimeDifferenceMinutes), 2);

            return outcome;
        }

        private IEnumerable<LegMatchResult> EvaluateLeg(
            LegSnapshot saathiLeg,
            LegSnapshot raahiLeg,
            MatchConfig config)
        {
            if (saathiLeg == null || raahiLeg == null)
                yield break;

            var result = new LegMatchResult
            {
                LegType = saathiLeg.LegType,
                ForDepartureMinutes = saathiLeg.DepartureMin,
                MatchedDepartureMinutes = raahiLeg.DepartureMin
            };

            var commonDays = saathiLeg.Days.Intersect(raahiLeg.Days).OrderBy(x => x).ToList();
            result.CommonDays = commonDays;
            if (commonDays.Count == 0)
            {
                yield return result;
                yield break;
            }

            var rawDiff = Math.Abs(saathiLeg.DepartureMin - raahiLeg.DepartureMin);
            var timeDiff = Math.Min(rawDiff, 1440 - rawDiff);
            result.TimeDifferenceMinutes = timeDiff;
            if (timeDiff > config.TimeToleranceMinutes)
            {
                yield return result;
                yield break;
            }

            var paired = BuildPointPairs(saathiLeg.Points, raahiLeg.Points, config.TextThresholdPercent);
            var sharedStretch = LongestOrderedSubsequence(paired);

            if (sharedStretch.Count < 2)
            {
                result.SharedPoints = sharedStretch;
                yield return result;
                yield break;
            }

            if (sharedStretch.Count < config.MinSharedPoints)
            {
                result.SharedPoints = sharedStretch;
                yield return result;
                yield break;
            }

            result.SharedPoints = sharedStretch;
            result.Matched = true;
            result.MatchType = IsFullRoute(saathiLeg.Points, sharedStretch)
                ? MatchType.FullRoute
                : MatchType.UsefulSegment;

            yield return result;
        }

        private List<PointPair> BuildPointPairs(
            IReadOnlyList<PointSnapshot> saathiPoints,
            IReadOnlyList<PointSnapshot> raahiPoints,
            int thresholdPercent)
        {
            var candidates = new List<PointPair>();
            foreach (var left in saathiPoints)
            {
                foreach (var right in raahiPoints)
                {
                    if (string.Equals(left.Name, right.Name, StringComparison.Ordinal))
                    {
                        candidates.Add(new PointPair
                        {
                            AOrder = left.Order,
                            AName = left.Name,
                            BOrder = right.Order,
                            BName = right.Name,
                            Similarity = 100
                        });
                        continue;
                    }

                    if (!pointMatchService.AreSamePlace(left.Name, right.Name, thresholdPercent))
                        continue;

                    candidates.Add(new PointPair
                    {
                        AOrder = left.Order,
                        AName = left.Name,
                        BOrder = right.Order,
                        BName = right.Name,
                        Similarity = pointMatchService.Similarity(left.Name, right.Name)
                    });
                }
            }

            var usedLeft = new HashSet<int>();
            var usedRight = new HashSet<int>();
            var assigned = new List<PointPair>();

            foreach (var candidate in candidates
                .OrderByDescending(x => x.Similarity)
                .ThenBy(x => x.AOrder)
                .ThenBy(x => x.BOrder)
                .ThenBy(x => x.BName, StringComparer.Ordinal))
            {
                if (!usedLeft.Add(candidate.AOrder))
                    continue;
                if (!usedRight.Add(candidate.BOrder))
                {
                    usedLeft.Remove(candidate.AOrder);
                    continue;
                }

                assigned.Add(candidate);
            }

            return assigned
                .OrderBy(x => x.AOrder)
                .ThenBy(x => x.BOrder)
                .ToList();
        }

        private static List<PointPair> LongestOrderedSubsequence(IReadOnlyList<PointPair> paired)
        {
            if (paired.Count == 0)
                return new List<PointPair>();

            var count = paired.Count;
            var lengths = new int[count];
            var sums = new double[count];
            var starts = new int[count];
            var previous = new int[count];

            for (var i = 0; i < count; i++)
            {
                lengths[i] = 1;
                sums[i] = paired[i].Similarity;
                starts[i] = i;
                previous[i] = -1;

                for (var j = 0; j < i; j++)
                {
                    if (paired[j].BOrder >= paired[i].BOrder)
                        continue;

                    var candidateLength = lengths[j] + 1;
                    var candidateSum = sums[j] + paired[i].Similarity;
                    var candidateStart = starts[j];

                    var better = candidateLength > lengths[i]
                        || (candidateLength == lengths[i] && candidateSum > sums[i])
                        || (candidateLength == lengths[i]
                            && Math.Abs(candidateSum - sums[i]) < 0.000001
                            && candidateStart < starts[i]);

                    if (!better)
                        continue;

                    lengths[i] = candidateLength;
                    sums[i] = candidateSum;
                    starts[i] = candidateStart;
                    previous[i] = j;
                }
            }

            var best = 0;
            for (var i = 1; i < count; i++)
            {
                if (lengths[i] > lengths[best]
                    || (lengths[i] == lengths[best] && sums[i] > sums[best])
                    || (lengths[i] == lengths[best]
                        && Math.Abs(sums[i] - sums[best]) < 0.000001
                        && starts[i] < starts[best]))
                {
                    best = i;
                }
            }

            var chain = new List<PointPair>();
            for (var index = best; index >= 0; index = previous[index])
                chain.Add(paired[index]);

            chain.Reverse();
            return chain;
        }

        private static bool IsFullRoute(IReadOnlyList<PointSnapshot> saathiPoints, IReadOnlyList<PointPair> shared)
        {
            if (saathiPoints.Count < 2 || shared.Count < 2)
                return false;

            var startOrder = saathiPoints.Min(x => x.Order);
            var endOrder = saathiPoints.Max(x => x.Order);

            var start = shared.FirstOrDefault(x => x.AOrder == startOrder);
            var end = shared.FirstOrDefault(x => x.AOrder == endOrder);

            return start != null && end != null && start.BOrder < end.BOrder;
        }

        private static bool HasCityOverlap(RouteSnapshot left, RouteSnapshot right)
        {
            var leftCities = CityKeys(left);
            var rightCities = CityKeys(right);
            return leftCities.Overlaps(rightCities);
        }

        private static HashSet<string> CityKeys(RouteSnapshot snapshot)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (snapshot.StartCityId.HasValue)
                set.Add($"id:{snapshot.StartCityId.Value}");
            else if (!string.IsNullOrWhiteSpace(snapshot.StartCityName))
                set.Add($"name:{snapshot.StartCityName.Trim()}");

            if (snapshot.EndCityId.HasValue)
                set.Add($"id:{snapshot.EndCityId.Value}");
            else if (!string.IsNullOrWhiteSpace(snapshot.EndCityName))
                set.Add($"name:{snapshot.EndCityName.Trim()}");

            return set;
        }

        private static bool IsMatchableMemberStatus(string status)
            => string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Restricted", StringComparison.OrdinalIgnoreCase);

        private static MatchOutcome Fail(MatchOutcome outcome, string reason)
        {
            outcome.IsMatch = false;
            outcome.EligibilityReason = reason;
            return outcome;
        }

        private static string ComputeInputsHash(RouteSnapshot first, RouteSnapshot second, MatchConfig config)
        {
            var versions = new[] { first.RouteVersionId, second.RouteVersionId }
                .OrderBy(x => x);
            var payload = $"{string.Join(":", versions)}|{config.Fingerprint}";
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
