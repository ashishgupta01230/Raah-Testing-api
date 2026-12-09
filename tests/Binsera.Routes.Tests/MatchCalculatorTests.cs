using Binsera.Application.Matching.Services;
using Binsera.Application.Routes.Services;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Matching.Models.Raah;
using Binsera.Core.Routes.Enums;
using MatchType = Binsera.Core.Matching.Enums.MatchType;

namespace Binsera.Routes.Tests;

public class MatchCalculatorTests
{
    private static readonly MatchCalculator Calculator = new(new PointMatchService());

    private static readonly MatchConfig Config = new()
    {
        TimeToleranceMinutes = 30,
        MinSharedPoints = 2,
        TextThresholdPercent = 70
    };

    private static RouteSnapshot Route(
        RouteType role,
        int version,
        string startCity,
        string endCity,
        string[] points,
        int departure,
        TravelDay[]? days = null,
        long memberId = 1)
    {
        return new RouteSnapshot
        {
            MemberId = memberId,
            RouteId = memberId,
            RouteVersionId = version,
            Role = role,
            RouteStatus = RouteStatus.Active,
            MemberStatus = "Active",
            StartCityName = startCity,
            EndCityName = endCity,
            Going = new LegSnapshot
            {
                LegType = LegType.Going,
                DepartureMin = departure,
                Days = (days ?? new[] { TravelDay.Mon, TravelDay.Tue, TravelDay.Wed }).ToHashSet(),
                Points = points
                    .Select((name, index) => new PointSnapshot { Order = index + 1, Name = name })
                    .ToList()
            }
        };
    }

    private static RouteSnapshot Saathi(string[] points, int departure = 540, string[]? days = null, string start = "Delhi", string end = "Jaipur", int version = 1)
        => Route(RouteType.Saathi, version, start, end, points, departure,
            (days ?? new[] { "Mon", "Tue", "Wed" }).Select(x => Enum.Parse<TravelDay>(x)).ToArray());

    private static RouteSnapshot Raahi(string[] points, int departure = 540, string[]? days = null, string start = "Delhi", string end = "Jaipur", int version = 2)
        => Route(RouteType.Raahi, version, start, end, points, departure,
            (days ?? new[] { "Mon", "Tue", "Wed" }).Select(x => Enum.Parse<TravelDay>(x)).ToArray());

    [Fact]
    public void Neha_FullRoute_WithFourSharedPointsAndTenMinuteGap()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 540);
        var raahi = Raahi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 550);

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
        Assert.Equal(1, outcome.LegsMatched);
        Assert.Equal(1, outcome.FullRouteLegs);
        Assert.Equal(4, outcome.TotalSharedPoints);
        Assert.Equal(10, outcome.Legs[0].TimeDifferenceMinutes);
        Assert.Equal(MatchType.FullRoute, outcome.Legs[0].MatchType);
        Assert.Equal(3, outcome.CommonDaysTotal);
    }

    [Fact]
    public void Rohit_UsefulSegment_WithTwoPoints()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 540, start: "Delhi", end: "Jaipur");
        var raahi = Raahi(new[] { "Agra", "Jaipur" }, 540, start: "Agra", end: "Jaipur");

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
        Assert.Equal(1, outcome.LegsMatched);
        Assert.Equal(0, outcome.FullRouteLegs);
        Assert.Equal(2, outcome.TotalSharedPoints);
        Assert.Equal(MatchType.UsefulSegment, outcome.Legs[0].MatchType);
    }

    [Fact]
    public void Amit_UsefulSegment_FiveMinuteGap()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 540);
        var raahi = Raahi(new[] { "Mathura", "Agra", "Jaipur" }, 545);

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
        Assert.Equal(MatchType.UsefulSegment, outcome.Legs[0].MatchType);
        Assert.Equal(5, outcome.Legs[0].TimeDifferenceMinutes);
        Assert.True(outcome.TotalSharedPoints > 0);
    }

    [Fact]
    public void Sunil_OppositeDirection_NoMatch()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" });
        var raahi = Raahi(new[] { "Jaipur", "Agra", "Mathura", "Delhi" });

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.False(outcome.IsMatch);
        Assert.Equal(EligibilityReasons.NoLegMatch, outcome.EligibilityReason);
    }

    [Fact]
    public void Pooja_SixtyMinutes_NoMatch()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 540);
        var raahi = Raahi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 600);

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.False(outcome.IsMatch);
    }

    [Fact]
    public void Karan_OneSharedPoint_NoMatch()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra" }, start: "Delhi", end: "Agra");
        var raahi = Raahi(new[] { "Delhi", "Noida", "Kolkata" }, start: "Delhi", end: "Kolkata");

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.False(outcome.IsMatch);
        Assert.Single(outcome.Legs[0].SharedPoints);
    }

    [Theory]
    [InlineData(570, true)]
    [InlineData(571, false)]
    public void TimeTolerance_IsInclusiveAtThirtyMinutes(int raahiDeparture, bool expected)
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 540);
        var raahi = Raahi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, raahiDeparture);

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.Equal(expected, outcome.IsMatch);
    }

    [Fact]
    public void MidnightDifference_IsWrapped()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 23 * 60 + 50);
        var raahi = Raahi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 10);

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
        Assert.Equal(20, outcome.Legs[0].TimeDifferenceMinutes);
    }

    [Fact]
    public void FuzzyNames_PairButDifferentNumbersDoNot()
    {
        var saathi = Saathi(new[] { "Badarpur Metro", "Sector 12", "Agra" }, start: "Delhi", end: "Agra");
        var raahi = Raahi(new[] { "bdarpur metro", "Sector 15", "Agra" }, start: "Delhi", end: "Agra");

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
        Assert.Contains(outcome.Legs[0].SharedPoints, x => x.AName == "Badarpur Metro");
        Assert.DoesNotContain(outcome.Legs[0].SharedPoints, x => x.AName == "Sector 12");
    }

    [Fact]
    public void FullRoute_AllowsMissingIntermediatePoints()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" });
        var raahi = Raahi(new[] { "Delhi", "Agra", "Jaipur" });

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
        Assert.Equal(1, outcome.FullRouteLegs);
        Assert.Equal(MatchType.FullRoute, outcome.Legs[0].MatchType);
    }

    [Fact]
    public void SameRole_IsExcluded()
    {
        var first = Saathi(new[] { "Delhi", "Agra", "Jaipur" });
        var second = Saathi(new[] { "Delhi", "Agra", "Jaipur" }, version: 2);

        var outcome = Calculator.Calculate(first, second, Config);

        Assert.False(outcome.IsMatch);
        Assert.Equal(EligibilityReasons.SameRole, outcome.EligibilityReason);
    }

    [Fact]
    public void NoCityOverlap_IsExcluded()
    {
        var saathi = Saathi(new[] { "Delhi", "Agra" }, start: "Delhi", end: "Agra");
        var raahi = Raahi(new[] { "Mumbai", "Pune" }, start: "Mumbai", end: "Pune");

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.False(outcome.IsMatch);
        Assert.Equal(EligibilityReasons.NoCityOverlap, outcome.EligibilityReason);
    }

    [Fact]
    public void SharedStartCity_IsEligible()
    {
        var saathi = Saathi(new[] { "Delhi", "Noida" }, start: "Delhi", end: "Noida");
        var raahi = Raahi(new[] { "Delhi", "Delhi" }, start: "Delhi", end: "Delhi");

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.NotEqual(EligibilityReasons.NoCityOverlap, outcome.EligibilityReason);
        Assert.True(outcome.Legs[0].CommonDaysCount > 0);
    }

    [Fact]
    public void InputsHash_IsOrderIndependentAndDeterministic()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, version: 7);
        var raahi = Raahi(new[] { "Delhi", "Agra", "Jaipur" }, version: 9);

        var first = Calculator.Calculate(saathi, raahi, Config);
        var second = Calculator.Calculate(raahi, saathi, Config);

        Assert.Equal(first.InputsHash, second.InputsHash);
        Assert.Equal(first.ConfigFingerprint, second.ConfigFingerprint);
    }

    [Fact]
    public void RepeatedNames_ArePairedOneToOne()
    {
        var saathi = Saathi(new[] { "Metro", "Metro", "Agra" }, start: "Delhi", end: "Agra");
        var raahi = Raahi(new[] { "Metro", "Agra" }, start: "Delhi", end: "Agra");

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
        Assert.Equal(2, outcome.Legs[0].SharedPoints.Count);
        Assert.Equal(2, outcome.Legs[0].SharedPoints.Select(x => x.BOrder).Distinct().Count());
    }

    [Theory]
    [InlineData(RouteStatus.Draft)]
    [InlineData(RouteStatus.Inactive)]
    [InlineData(RouteStatus.Invalid)]
    [InlineData(RouteStatus.UnderReview)]
    public void NonActiveRoutes_AreExcluded(RouteStatus status)
    {
        var saathi = Saathi(new[] { "Delhi", "Agra", "Jaipur" });
        saathi.RouteStatus = status;
        var raahi = Raahi(new[] { "Delhi", "Agra", "Jaipur" });

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.False(outcome.IsMatch);
        Assert.Equal(EligibilityReasons.RouteNotActive, outcome.EligibilityReason);
    }

    [Fact]
    public void RestrictedMembers_AreStillMatchable()
    {
        var saathi = Saathi(new[] { "Delhi", "Agra", "Jaipur" });
        saathi.MemberStatus = "Restricted";
        var raahi = Raahi(new[] { "Delhi", "Agra", "Jaipur" });

        var outcome = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(outcome.IsMatch);
    }

    [Fact]
    public void BlockedPair_IsExcluded()
    {
        var saathi = Saathi(new[] { "Delhi", "Agra", "Jaipur" });
        var raahi = Raahi(new[] { "Delhi", "Agra", "Jaipur" });

        var outcome = Calculator.Calculate(saathi, raahi, Config, isBlocked: true);

        Assert.False(outcome.IsMatch);
        Assert.Equal(EligibilityReasons.Blocked, outcome.EligibilityReason);
    }

    [Fact]
    public void TwoMatchedLegs_RankAboveOneLeg()
    {
        var saathi = Saathi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 540);
        var raahi = Raahi(new[] { "Delhi", "Mathura", "Agra", "Jaipur" }, 550);
        saathi.Return = new LegSnapshot
        {
            LegType = LegType.Return,
            DepartureMin = 1020,
            Days = new HashSet<TravelDay> { TravelDay.Mon, TravelDay.Wed },
            Points = new[]
            {
                new PointSnapshot { Order = 1, Name = "Jaipur" },
                new PointSnapshot { Order = 2, Name = "Agra" },
                new PointSnapshot { Order = 3, Name = "Delhi" }
            }.ToList()
        };
        raahi.Return = new LegSnapshot
        {
            LegType = LegType.Return,
            DepartureMin = 1020,
            Days = new HashSet<TravelDay> { TravelDay.Mon },
            Points = new[]
            {
                new PointSnapshot { Order = 1, Name = "Jaipur" },
                new PointSnapshot { Order = 2, Name = "Agra" },
                new PointSnapshot { Order = 3, Name = "Delhi" }
            }.ToList()
        };

        var twoLegs = Calculator.Calculate(saathi, raahi, Config);

        Assert.True(twoLegs.IsMatch);
        Assert.Equal(2, twoLegs.LegsMatched);
        Assert.Equal(7, twoLegs.TotalSharedPoints);
        Assert.Equal(5, twoLegs.AvgTimeGapMinutes);

        raahi.Return = null;
        var oneLeg = Calculator.Calculate(saathi, raahi, Config);

        Assert.Equal(1, oneLeg.LegsMatched);
        Assert.True(twoLegs.LegsMatched > oneLeg.LegsMatched);
    }
}
