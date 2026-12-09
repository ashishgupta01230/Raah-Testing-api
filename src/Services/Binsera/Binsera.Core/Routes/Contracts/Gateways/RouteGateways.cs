using Binsera.Core.Members.Enums;

namespace Binsera.Core.Routes.Contracts.Gateways
{
    public class MemberRoleAndVehicle
    {
        public JourneyRole? JourneyRole { get; set; }
        public VehicleType? VehicleType { get; set; }
    }

    public interface IMemberProfileGateway
    {
        Task<MemberRoleAndVehicle> GetRoleAndVehicleAsync(long memberId, CancellationToken ct = default);
    }

    public interface IMatchingEngineGateway
    {
        Task<bool> RecalculateAsync(long memberId, long routeId, CancellationToken ct = default);
    }

    public interface ILeadWithdrawalGateway
    {
        Task<int> WithdrawAllForRouteAsync(long routeId, CancellationToken ct = default);
        Task<int> WithdrawNoLongerMatchingAsync(long routeId, long routeVersionId, CancellationToken ct = default);
        Task<int> WithdrawReturnOnlyLeadsAsync(long routeId, long routeVersionId, CancellationToken ct = default);
    }
}
