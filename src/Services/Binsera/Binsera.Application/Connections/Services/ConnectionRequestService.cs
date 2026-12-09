using System.Text.Json;
using Binsera.Core.Connections.Contracts.Gateways;
using Binsera.Core.Connections.Domain.Raah;
using Binsera.Core.Connections.Enums;
using Binsera.Core.Connections.Models.Raah;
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
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Connections.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class ConnectionRequestService(
        IUnitOfWork unitOfWork,
        ILeadSnapshotReader leadSnapshotReader,
        IRouteSnapshotReader routeSnapshotReader,
        IMemberStatusReader memberStatusReader,
        IInteractionPolicyGateway interactionPolicyGateway,
        INotificationGateway notificationGateway,
        IAppConfigReader config) : IConnectionRequestGateway
    {
        private const int DefaultExpiryDays = 30;
        private const int DefaultPendingLimit = 10;
        private const int DefaultCoolOffDays = 7;
        private const string DefaultRequestMessage = "Hello, I want to connect with you";

        private readonly IRepository<Connection> _connectionRepository = unitOfWork.Repository<Connection>();
        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();

        public async Task<ConnectionEligibility> GetEligibilityAsync(
            long viewerMemberId,
            long matchedMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            if (viewerMemberId == matchedMemberId)
                return Unavailable("SELF_REQUEST", "You cannot send a request to yourself.");

            var lead = await _leadRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == viewerMemberId, ct);

            if (lead == null || lead.Status == LeadStatus.Dismissed || lead.Status == LeadStatus.WithdrawnBySystem)
                return Unavailable("LEAD_NOT_AVAILABLE", "This person is no longer available.");

            var statuses = await memberStatusReader.GetStatusesAsync(
                new[] { viewerMemberId, matchedMemberId },
                ct);

            statuses.TryGetValue(viewerMemberId, out var senderStatus);
            statuses.TryGetValue(matchedMemberId, out var receiverStatus);

            if (!IsActive(senderStatus))
                return new ConnectionEligibility
                {
                    State = LeadConnectionState.None,
                    CanConnect = false,
                    DisabledReasonCode = "MEMBER_RESTRICTED",
                    DisabledReasonMessage = "You cannot send new requests right now."
                };

            if (!IsActive(receiverStatus))
                return new ConnectionEligibility
                {
                    State = LeadConnectionState.Blocked,
                    CanConnect = false,
                    DisabledReasonCode = "MEMBER_BLOCKED",
                    DisabledReasonMessage = "You cannot send a request to this person."
                };

            if (await interactionPolicyGateway.IsBlockedPairAsync(viewerMemberId, matchedMemberId, ct))
                return new ConnectionEligibility
                {
                    State = LeadConnectionState.Blocked,
                    CanConnect = false,
                    DisabledReasonCode = "MEMBER_BLOCKED",
                    DisabledReasonMessage = "You cannot send a request to this person."
                };

            var lower = Math.Min(viewerMemberId, matchedMemberId);
            var higher = Math.Max(viewerMemberId, matchedMemberId);

            var open = await _connectionRepository.TableNoTracking
                .Where(x => x.LowerMemberId == lower
                    && x.HigherMemberId == higher
                    && (x.Status == ConnectionStatus.Pending || x.Status == ConnectionStatus.Accepted))
                .OrderByDescending(x => x.SentOnUtc)
                .FirstOrDefaultAsync(ct);

            if (open != null)
            {
                if (open.Status == ConnectionStatus.Accepted)
                    return new ConnectionEligibility
                    {
                        State = LeadConnectionState.Connected,
                        CanConnect = false,
                        OutgoingConnectionId = open.SenderMemberId == viewerMemberId ? open.Id : null,
                        IncomingConnectionId = open.ReceiverMemberId == viewerMemberId ? open.Id : null,
                        DisabledReasonCode = "ALREADY_OPEN",
                        DisabledReasonMessage = "You are already connected with this person."
                    };

                if (open.SenderMemberId == matchedMemberId && open.ReceiverMemberId == viewerMemberId)
                    return new ConnectionEligibility
                    {
                        State = LeadConnectionState.RequestReceivedPending,
                        CanConnect = false,
                        IncomingConnectionId = open.Id,
                        DisabledReasonCode = "ALREADY_OPEN",
                        DisabledReasonMessage = "This person has already sent you a request."
                    };

                return new ConnectionEligibility
                {
                    State = LeadConnectionState.RequestSentPending,
                    CanConnect = false,
                    OutgoingConnectionId = open.Id,
                    DisabledReasonCode = "ALREADY_OPEN",
                    DisabledReasonMessage = "You have already sent this person a request."
                };
            }

            var coolOffDays = GetInt(RaahConfigKeys.RejectionCoolOffDays, DefaultCoolOffDays);
            var rejection = await _connectionRepository.TableNoTracking
                .Where(x => x.SenderMemberId == viewerMemberId
                    && x.ReceiverMemberId == matchedMemberId
                    && x.Status == ConnectionStatus.Rejected
                    && x.RespondedOnUtc != null)
                .OrderByDescending(x => x.RespondedOnUtc)
                .FirstOrDefaultAsync(ct);

            if (rejection?.RespondedOnUtc != null)
            {
                var remaining = CeilDays(rejection.RespondedOnUtc.Value.AddDays(coolOffDays) - DateTime.UtcNow);
                if (remaining > 0)
                    return new ConnectionEligibility
                    {
                        State = LeadConnectionState.CoolOff,
                        CanConnect = false,
                        DaysLeft = remaining,
                        DisabledReasonCode = "COOL_OFF",
                        DisabledReasonMessage = $"You can request again in {remaining} days."
                    };
            }

            var pendingLimit = GetInt(RaahConfigKeys.PendingRequestLimit, DefaultPendingLimit);
            var pendingCount = await _connectionRepository.TableNoTracking
                .CountAsync(x => x.SenderMemberId == viewerMemberId && x.Status == ConnectionStatus.Pending, ct);

            if (pendingCount >= pendingLimit)
                return new ConnectionEligibility
                {
                    State = LeadConnectionState.None,
                    CanConnect = false,
                    DisabledReasonCode = "PENDING_LIMIT",
                    DisabledReasonMessage = "You have too many pending requests. Wait for answers or withdraw one."
                };

            return new ConnectionEligibility
            {
                State = LeadConnectionState.None,
                CanConnect = true
            };
        }

        public async Task<IReadOnlyDictionary<long, LeadConnectionState>> GetStatesAsync(
            long viewerMemberId,
            IEnumerable<long> matchedMemberIds,
            CancellationToken ct = default)
        {
            var ids = matchedMemberIds.Distinct().ToList();
            var result = ids.ToDictionary(id => id, _ => LeadConnectionState.None);
            if (ids.Count == 0)
                return result;

            var connections = await _connectionRepository.TableNoTracking
                .Where(x => (x.SenderMemberId == viewerMemberId && ids.Contains(x.ReceiverMemberId))
                    || (x.ReceiverMemberId == viewerMemberId && ids.Contains(x.SenderMemberId)))
                .OrderByDescending(x => x.SentOnUtc)
                .ToListAsync(ct);

            var coolOffDays = GetInt(RaahConfigKeys.RejectionCoolOffDays, DefaultCoolOffDays);

            foreach (var id in ids)
            {
                var pair = connections
                    .Where(x => x.SenderMemberId == id || x.ReceiverMemberId == id)
                    .ToList();

                if (pair.Count == 0)
                    continue;

                var open = pair.FirstOrDefault(x =>
                    x.Status == ConnectionStatus.Pending || x.Status == ConnectionStatus.Accepted);

                if (open != null)
                {
                    result[id] = open.Status == ConnectionStatus.Accepted
                        ? LeadConnectionState.Connected
                        : open.SenderMemberId == viewerMemberId
                            ? LeadConnectionState.RequestSentPending
                            : LeadConnectionState.RequestReceivedPending;
                    continue;
                }

                var rejection = pair
                    .Where(x => x.SenderMemberId == viewerMemberId
                        && x.ReceiverMemberId == id
                        && x.Status == ConnectionStatus.Rejected
                        && x.RespondedOnUtc != null)
                    .OrderByDescending(x => x.RespondedOnUtc)
                    .FirstOrDefault();

                if (rejection?.RespondedOnUtc != null
                    && rejection.RespondedOnUtc.Value.AddDays(coolOffDays) > DateTime.UtcNow)
                {
                    result[id] = LeadConnectionState.CoolOff;
                    continue;
                }

                var latest = pair.OrderByDescending(x => x.SentOnUtc).First();
                if (latest.Status == ConnectionStatus.Withdrawn)
                    result[id] = LeadConnectionState.Withdrawn;
            }

            return result;
        }

        public async Task<ConnectionRequestResult> SendRequestAsync(
            long viewerMemberId,
            long matchedMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            var eligibility = await GetEligibilityAsync(viewerMemberId, matchedMemberId, leadId, ct);
            if (!eligibility.CanConnect)
            {
                var code = eligibility.DisabledReasonCode switch
                {
                    "COOL_OFF" => "COOLOFF_ACTIVE",
                    "PENDING_LIMIT" => "REQUEST_LIMIT_REACHED",
                    "ALREADY_OPEN" => "OPEN_CONNECTION_EXISTS",
                    "MEMBER_BLOCKED" => "MEMBER_BLOCKED",
                    "MEMBER_RESTRICTED" => "MEMBER_RESTRICTED",
                    _ => "LEAD_NOT_AVAILABLE"
                };

                return ConnectionRequestResult.Fail(
                    code,
                    eligibility.DisabledReasonMessage ?? "This person is no longer available.",
                    eligibility.DaysLeft,
                    eligibility.IncomingConnectionId);
            }

            var requestMessage = config.GetString(RaahConfigKeys.RequestMessage, DefaultRequestMessage);
            if (string.IsNullOrWhiteSpace(requestMessage))
                return ConnectionRequestResult.Fail(
                    "REQUEST_MESSAGE_REQUIRED",
                    "The request message is not configured.");

            var leadSnapshot = await leadSnapshotReader.GetForRequestAsync(leadId, viewerMemberId, ct);
            if (leadSnapshot == null)
                return ConnectionRequestResult.Fail("LEAD_NOT_AVAILABLE", "This person is no longer available.");

            var routeIds = new[] { leadSnapshot.ForRouteId, leadSnapshot.MatchedRouteId }
                .Where(x => x > 0)
                .Distinct()
                .ToList();

            var routeSnapshots = await routeSnapshotReader.GetSnapshotsByRouteIdsAsync(routeIds, ct);
            var senderRoute = routeSnapshots.FirstOrDefault(x => x.RouteId == leadSnapshot.ForRouteId);
            var receiverRoute = routeSnapshots.FirstOrDefault(x => x.RouteId == leadSnapshot.MatchedRouteId);

            var now = DateTime.UtcNow;
            var expiryDays = GetInt(RaahConfigKeys.ConnectionExpiryDays, DefaultExpiryDays);
            var number = await NextNumberAsync(ct);

            var connection = Connection.Create(
                number,
                viewerMemberId,
                matchedMemberId,
                leadId,
                requestMessage.Trim(),
                now,
                now.AddDays(expiryDays));

            connection.ApplySnapshots(
                null,
                null,
                senderRoute?.RouteVersionId ?? leadSnapshot.ForRouteVersionId,
                receiverRoute?.RouteVersionId ?? leadSnapshot.MatchedRouteVersionId,
                Serialize(senderRoute),
                Serialize(receiverRoute),
                Serialize(BuildMatchSummary(leadSnapshot.Legs)));

            await _connectionRepository.Save(connection);

            await unitOfWork.Repository<ConnectionHistory>().Save(ConnectionHistory.Create(
                connection.Id,
                ConnectionHistoryEventType.RequestSent,
                ConnectionActorType.Member,
                viewerMemberId,
                "Connection request sent",
                now));

            await notificationGateway.NotifyAsync(
                matchedMemberId,
                "ConnectionRequestReceived",
                connection.Id,
                "You have a new connection request.",
                ct);

            return ConnectionRequestResult.Ok(connection.Id, connection.ConnectionNumber);
        }

        private async Task<string> NextNumberAsync(CancellationToken ct)
        {
            var numbers = await _connectionRepository.TableNoTracking
                .Select(x => x.ConnectionNumber)
                .ToListAsync(ct);

            var maximum = 0;
            foreach (var number in numbers)
            {
                if (string.IsNullOrWhiteSpace(number))
                    continue;

                var raw = number.StartsWith("CON-", StringComparison.OrdinalIgnoreCase)
                    ? number[4..]
                    : number;

                if (int.TryParse(raw, out var value) && value > maximum)
                    maximum = value;
            }

            return $"CON-{(maximum + 1).ToString("D6")}";
        }

        private static ConnectionMatchSummaryDto BuildMatchSummary(List<LeadLegSummaryDto> legs)
        {
            var summary = new ConnectionMatchSummaryDto();
            foreach (var leg in legs)
            {
                var mapped = new LegMatchSummaryDto
                {
                    LegType = leg.LegType,
                    MatchType = leg.MatchType,
                    SharedPoints = leg.SharedPoints
                        .Select(p => new ConnectionMatchPointDto
                        {
                            Order = p.Order,
                            Name = p.Name,
                            MatchedName = p.MatchedName
                        })
                        .ToList(),
                    CommonDays = leg.CommonDays,
                    SenderTime = leg.ViewerDepartureTime,
                    ReceiverTime = leg.MatchedDepartureTime,
                    TimeGapMinutes = leg.TimeDifferenceMinutes
                };

                if (string.Equals(leg.LegType, "Return", StringComparison.OrdinalIgnoreCase))
                    summary.Return = mapped;
                else
                    summary.Going = mapped;
            }

            return summary;
        }

        private static string Serialize(object value)
            => value == null ? null : JsonSerializer.Serialize(value);

        private static bool IsActive(string status)
            => string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase);

        private static int CeilDays(TimeSpan span)
            => Math.Max(0, (int)Math.Ceiling(span.TotalDays));

        private int GetInt(string key, int defaultValue)
            => config.GetInt(key, defaultValue);

        private static ConnectionEligibility Unavailable(string code, string message)
            => new()
            {
                State = LeadConnectionState.None,
                CanConnect = false,
                DisabledReasonCode = code,
                DisabledReasonMessage = message
            };
    }
}
