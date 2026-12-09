using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;

namespace Binsera.Application.Matching.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class MatchConfigProvider(IAppConfigReader config) : IMatchConfigProvider
    {
        public Task<MatchConfig> GetAsync(CancellationToken ct = default)
            => Task.FromResult(GetCurrent());

        public MatchConfig GetCurrent()
        {
            return new MatchConfig
            {
                TimeToleranceMinutes = config.GetInt(RaahConfigKeys.MatchTimeToleranceMinutes, 30),
                MinSharedPoints = config.GetInt(RaahConfigKeys.MatchMinSharedPoints, 2),
                TextThresholdPercent = config.GetInt(RaahConfigKeys.RouteDuplicateThreshold, 70)
            };
        }
    }
}
