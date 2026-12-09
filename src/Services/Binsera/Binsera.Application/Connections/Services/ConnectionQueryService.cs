using System.Text.Json;
using Binsera.Core.Connections.Contracts;
using Binsera.Core.Connections.Contracts.Gateways;
using Binsera.Core.Connections.Domain.Raah;
using Binsera.Core.Connections.Enums;
using Binsera.Core.Connections.Models.Raah;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Leads.Models.Raah;
using Binsera.Core.Matching.Contracts.Gateways;
using Binsera.Core.Matching.Models.Raah;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Models.Raah;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Connections.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class ConnectionQueryService(
        IUnitOfWork unitOfWork,
        IPublicMemberProfileService publicMemberProfileService,
        IRouteSnapshotReader routeSnapshotReader,
        IChatLifecycleGateway chatLifecycleGateway,
        IConnectionRatingReader connectionRatingReader,
        IAppConfigReader config) : IConnectionQueryService
    {
        private const int DefaultPageSize = 20;
        private const int MaxPageSize = 50;

        private readonly IRepository<Connection> _connectionRepository = unitOfWork.Repository<Connection>();
        private readonly IRepository<ConnectionHistory> _historyRepository = unitOfWork.Repository<ConnectionHistory>();

        public Task<ProfileResult<ConnectionRequestListResponseDto>> GetReceivedAsync(
            long viewerMemberId,
            ConnectionListQuery query,
            CancellationToken ct = default)
            => GetRequestsAsync(viewerMemberId, ConnectionDirection.Received, query, ct);

        public Task<ProfileResult<ConnectionRequestListResponseDto>> GetSentAsync(
            long viewerMemberId,
            ConnectionListQuery query,
            CancellationToken ct = default)
            => GetRequestsAsync(viewerMemberId, ConnectionDirection.Sent, query, ct);

        public async Task<ProfileResult<ConnectionListResponseDto>> GetConnectionsAsync(
            long viewerMemberId,
            ConnectionListQuery query,
            CancellationToken ct = default)
        {
            if (!TryResolveConnectionStatuses(query.Status, out var statuses, out var filter))
                return ProfileResult<ConnectionListResponseDto>.Fail(400, "CONNECTION_FILTER_INVALID", "Choose a valid filter.");

            if (!TryGetLimit(query.Limit, out var limit, out var limitError))
                return ProfileResult<ConnectionListResponseDto>.Fail(400, "CONNECTION_LIMIT_INVALID", limitError);

            var filterHash = $"connections:{filter}";
            if (!TryDecodeCursor(query.Cursor, "connections", filterHash, out var cursor, out var cursorError))
                return ProfileResult<ConnectionListResponseDto>.Fail(400, "CURSOR_INVALID", cursorError);

            var baseQuery = _connectionRepository.TableNoTracking
                .Where(x => (x.SenderMemberId == viewerMemberId || x.ReceiverMemberId == viewerMemberId)
                    && statuses.Contains(x.Status)
                    && x.RespondedOnUtc != null);

            if (cursor != null)
            {
                var cursorDate = cursor.SortOnUtc;
                var cursorNumber = cursor.ConnectionNumber;
                baseQuery = baseQuery.Where(x =>
                    x.RespondedOnUtc < cursorDate
                    || (x.RespondedOnUtc == cursorDate
                        && x.ConnectionNumber.CompareTo(cursorNumber) > 0));
            }

            var rows = await baseQuery
                .OrderByDescending(x => x.RespondedOnUtc)
                .ThenBy(x => x.ConnectionNumber)
                .Take(limit + 1)
                .ToListAsync(ct);

            var hasMore = rows.Count > limit;
            var page = hasMore ? rows.Take(limit).ToList() : rows;

            var items = new List<ConnectionListItemDto>(page.Count);
            foreach (var row in page)
            {
                var otherMemberId = row.SenderMemberId == viewerMemberId
                    ? row.ReceiverMemberId
                    : row.SenderMemberId;

                var profile = await publicMemberProfileService.GetAsync(otherMemberId, viewerMemberId, ct);
                var chat = await chatLifecycleGateway.GetStateAsync(row.Id, viewerMemberId, ct);

                items.Add(new ConnectionListItemDto
                {
                    ConnectionId = row.Id,
                    ConnectionNumber = row.ConnectionNumber,
                    Status = row.Status.ToString(),
                    StatusLabel = ConnectionLabels.ForConnection(row.Status),
                    OtherMember = profile.Success ? MapCard(profile.Data) : new PublicMemberCardDto { MemberId = otherMemberId },
                    AcceptedOn = row.RespondedOnUtc ?? row.SentOnUtc,
                    EndedOn = row.EndedOnUtc,
                    Chat = new ConnectionChatDto
                    {
                        ChatId = chat.ChatId,
                        IsOpen = chat.IsOpen,
                        CanOpen = chat.ChatId.HasValue
                    }
                });
            }

            return ProfileResult<ConnectionListResponseDto>.Ok(new ConnectionListResponseDto
            {
                Items = items,
                Meta = BuildMeta(limit, hasMore, page.Count, page.LastOrDefault()?.RespondedOnUtc, page.LastOrDefault()?.ConnectionNumber, "connections", filterHash)
            });
        }

        public async Task<ProfileResult<ConnectionDetailDto>> GetDetailAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default)
        {
            var connection = await _connectionRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == connectionId, ct);

            if (connection == null || !IsParticipant(connection, viewerMemberId))
                return ProfileResult<ConnectionDetailDto>.Fail(404, "CONNECTION_NOT_FOUND", "This request is not available.");

            var isSender = connection.SenderMemberId == viewerMemberId;
            var otherMemberId = isSender ? connection.ReceiverMemberId : connection.SenderMemberId;

            var profile = await publicMemberProfileService.GetAsync(otherMemberId, viewerMemberId, ct);

            var senderAtRequest = Deserialize<RouteSnapshot>(connection.SenderRouteSnapshotJson);
            var receiverAtRequest = Deserialize<RouteSnapshot>(connection.ReceiverRouteSnapshotJson);

            var senderCurrent = await LoadCurrentAsync(connection.SenderMemberId, senderAtRequest, ct);
            var receiverCurrent = await LoadCurrentAsync(connection.ReceiverMemberId, receiverAtRequest, ct);

            var senderChanged = senderCurrent != null
                && connection.SenderRouteVersion.HasValue
                && senderCurrent.RouteVersionId != connection.SenderRouteVersion.Value;
            var receiverChanged = receiverCurrent != null
                && connection.ReceiverRouteVersion.HasValue
                && receiverCurrent.RouteVersionId != connection.ReceiverRouteVersion.Value;

            var chat = await chatLifecycleGateway.GetStateAsync(connection.Id, viewerMemberId, ct);
            var rating = await connectionRatingReader.GetAsync(connection.Id, viewerMemberId, ct);

            var isPending = connection.Status == ConnectionStatus.Pending;
            var isAccepted = connection.Status == ConnectionStatus.Accepted;
            var isReceiver = connection.ReceiverMemberId == viewerMemberId;

            var daysLeft = isPending ? CeilDays(connection.ExpiresOnUtc - DateTime.UtcNow) : (int?)null;

            return ProfileResult<ConnectionDetailDto>.Ok(new ConnectionDetailDto
            {
                ConnectionId = connection.Id,
                ConnectionNumber = connection.ConnectionNumber,
                Status = connection.Status.ToString(),
                StatusLabel = isSender
                    ? ConnectionLabels.ForSender(connection.Status, daysLeft)
                    : ConnectionLabels.ForReceiver(connection.Status, daysLeft),
                ViewerRole = isSender ? "Sender" : "Receiver",
                OtherMember = profile.Success ? profile.Data : null,
                RequestMessage = connection.RequestMessage,
                SentOn = connection.SentOnUtc,
                RespondedOn = connection.RespondedOnUtc,
                ExpiresOn = connection.ExpiresOnUtc,
                EndedOn = connection.EndedOnUtc,
                EndedBy = ResolveEndedBy(connection, viewerMemberId),
                RouteAtRequest = new ConnectionRoutePairDto
                {
                    Sender = MapRoute(senderAtRequest),
                    Receiver = MapRoute(receiverAtRequest)
                },
                CurrentRoutes = new ConnectionRoutePairDto
                {
                    Sender = MapRoute(senderCurrent),
                    Receiver = MapRoute(receiverCurrent)
                },
                RouteChangedSinceRequest = senderChanged || receiverChanged,
                MatchAtRequest = Deserialize<ConnectionMatchSummaryDto>(connection.MatchSnapshotJson),
                Chat = new ConnectionChatDto
                {
                    ChatId = chat.ChatId,
                    IsOpen = chat.IsOpen,
                    CanOpen = chat.ChatId.HasValue
                },
                Rating = new ConnectionRatingDto
                {
                    CanRate = rating.CanRate,
                    AlreadyRated = rating.AlreadyRated
                },
                Actions = new ConnectionDetailActionsDto
                {
                    CanAccept = isReceiver && isPending,
                    CanReject = isReceiver && isPending,
                    CanWithdraw = isSender && isPending,
                    CanDisconnect = isAccepted,
                    CanBlock = true,
                    CanReport = true,
                    CanOpenChat = isAccepted,
                    CanRate = isAccepted && rating.CanRate && !rating.AlreadyRated
                }
            });
        }

        public async Task<ProfileResult<IReadOnlyList<ConnectionHistoryItemDto>>> GetHistoryAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default)
        {
            var connection = await _connectionRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == connectionId, ct);

            if (connection == null || !IsParticipant(connection, viewerMemberId))
                return ProfileResult<IReadOnlyList<ConnectionHistoryItemDto>>.Fail(
                    404, "CONNECTION_NOT_FOUND", "This request is not available.");

            var events = await _historyRepository.TableNoTracking
                .Where(x => x.ConnectionId == connectionId)
                .OrderBy(x => x.OccurredOnUtc)
                .ToListAsync(ct);

            var items = events.Select(x => new ConnectionHistoryItemDto
            {
                OccurredOnUtc = x.OccurredOnUtc,
                EventType = x.EventType.ToString(),
                Actor = x.ActorMemberId == null
                    ? "System"
                    : x.ActorMemberId == viewerMemberId ? "You" : "Other",
                Detail = x.Detail
            }).ToList();

            return ProfileResult<IReadOnlyList<ConnectionHistoryItemDto>>.Ok(items);
        }

        private async Task<ProfileResult<ConnectionRequestListResponseDto>> GetRequestsAsync(
            long viewerMemberId,
            ConnectionDirection direction,
            ConnectionListQuery query,
            CancellationToken ct)
        {
            if (!TryResolveRequestStatuses(query.Status, out var statuses, out var filter))
                return ProfileResult<ConnectionRequestListResponseDto>.Fail(400, "CONNECTION_FILTER_INVALID", "Choose a valid filter.");

            if (!TryGetLimit(query.Limit, out var limit, out var limitError))
                return ProfileResult<ConnectionRequestListResponseDto>.Fail(400, "CONNECTION_LIMIT_INVALID", limitError);

            var mode = direction == ConnectionDirection.Received ? "received" : "sent";
            var filterHash = $"{mode}:{filter}";
            if (!TryDecodeCursor(query.Cursor, mode, filterHash, out var cursor, out var cursorError))
                return ProfileResult<ConnectionRequestListResponseDto>.Fail(400, "CURSOR_INVALID", cursorError);

            var baseQuery = direction == ConnectionDirection.Received
                ? _connectionRepository.TableNoTracking.Where(x => x.ReceiverMemberId == viewerMemberId)
                : _connectionRepository.TableNoTracking.Where(x => x.SenderMemberId == viewerMemberId);

            baseQuery = baseQuery.Where(x => statuses.Contains(x.Status));

            if (cursor != null)
            {
                var cursorDate = cursor.SortOnUtc;
                var cursorNumber = cursor.ConnectionNumber;
                baseQuery = baseQuery.Where(x =>
                    x.SentOnUtc < cursorDate
                    || (x.SentOnUtc == cursorDate
                        && x.ConnectionNumber.CompareTo(cursorNumber) > 0));
            }

            var rows = await baseQuery
                .OrderByDescending(x => x.SentOnUtc)
                .ThenBy(x => x.ConnectionNumber)
                .Take(limit + 1)
                .ToListAsync(ct);

            var hasMore = rows.Count > limit;
            var page = hasMore ? rows.Take(limit).ToList() : rows;

            var routeVersions = new Dictionary<long, long?>();
            var items = new List<ConnectionRequestListItemDto>(page.Count);

            foreach (var row in page)
            {
                var isSender = row.SenderMemberId == viewerMemberId;
                var otherMemberId = isSender ? row.ReceiverMemberId : row.SenderMemberId;
                var profile = await publicMemberProfileService.GetAsync(otherMemberId, viewerMemberId, ct);
                var daysLeft = row.Status == ConnectionStatus.Pending
                    ? CeilDays(row.ExpiresOnUtc - DateTime.UtcNow)
                    : (int?)null;

                var routeChanged = false;
                if (direction == ConnectionDirection.Received && row.Status == ConnectionStatus.Pending)
                {
                    if (!routeVersions.TryGetValue(row.SenderMemberId, out var currentVersion))
                    {
                        var snapshot = await LoadCurrentAsync(row.SenderMemberId, null, ct);
                        currentVersion = snapshot?.RouteVersionId;
                        routeVersions[row.SenderMemberId] = currentVersion;
                    }

                    routeChanged = currentVersion.HasValue
                        && row.SenderRouteVersion.HasValue
                        && currentVersion.Value != row.SenderRouteVersion.Value;
                }

                items.Add(new ConnectionRequestListItemDto
                {
                    ConnectionId = row.Id,
                    ConnectionNumber = row.ConnectionNumber,
                    Direction = direction.ToString(),
                    Status = row.Status.ToString(),
                    StatusLabel = direction == ConnectionDirection.Received
                        ? ConnectionLabels.ForReceiver(row.Status, daysLeft)
                        : ConnectionLabels.ForSender(row.Status, daysLeft),
                    OtherMember = profile.Success ? MapCard(profile.Data) : new PublicMemberCardDto { MemberId = otherMemberId },
                    RequestMessage = row.RequestMessage,
                    SentOn = row.SentOnUtc,
                    ExpiresOn = row.ExpiresOnUtc,
                    DaysLeft = daysLeft,
                    RespondedOn = row.RespondedOnUtc,
                    MatchSummary = Deserialize<ConnectionMatchSummaryDto>(row.MatchSnapshotJson),
                    RouteChangedSinceRequest = routeChanged,
                    Actions = new ConnectionRequestActionsDto
                    {
                        CanAccept = direction == ConnectionDirection.Received && row.Status == ConnectionStatus.Pending,
                        CanReject = direction == ConnectionDirection.Received && row.Status == ConnectionStatus.Pending,
                        CanWithdraw = direction == ConnectionDirection.Sent && row.Status == ConnectionStatus.Pending
                    }
                });
            }

            return ProfileResult<ConnectionRequestListResponseDto>.Ok(new ConnectionRequestListResponseDto
            {
                Items = items,
                Meta = BuildMeta(limit, hasMore, page.Count, page.LastOrDefault()?.SentOnUtc, page.LastOrDefault()?.ConnectionNumber, mode, filterHash)
            });
        }

        private async Task<RouteSnapshot> LoadCurrentAsync(
            long memberId,
            RouteSnapshot requestSnapshot,
            CancellationToken ct)
        {
            var active = await routeSnapshotReader.GetActiveSnapshotsForMemberAsync(memberId, ct);
            if (active.Count == 0)
                return null;

            if (requestSnapshot != null)
            {
                var sameRoute = active.FirstOrDefault(x => x.RouteId == requestSnapshot.RouteId);
                if (sameRoute != null)
                    return sameRoute;
            }

            return active.OrderBy(x => x.RouteId).First();
        }

        private static PublicRouteSummaryDto MapRoute(RouteSnapshot snapshot)
        {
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
                DepartureTime = FormatMinutes(leg.DepartureMin)
            };
        }

        private static string FormatMinutes(int minutes)
            => $"{minutes / 60:D2}:{minutes % 60:D2}";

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

        private static string ResolveEndedBy(Connection connection, long viewerMemberId)
        {
            if (!connection.EndedOnUtc.HasValue)
                return null;

            if (!connection.EndedByMemberId.HasValue)
                return "System";

            return connection.EndedByMemberId.Value == viewerMemberId ? "You" : "Other";
        }

        private static bool IsParticipant(Connection connection, long memberId)
            => connection.SenderMemberId == memberId || connection.ReceiverMemberId == memberId;

        private static int CeilDays(TimeSpan span)
            => Math.Max(0, (int)Math.Ceiling(span.TotalDays));

        private static T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return default;

            try
            {
                return JsonSerializer.Deserialize<T>(json);
            }
            catch
            {
                return default;
            }
        }

        private static bool TryGetLimit(int? requested, out int limit, out string error)
        {
            error = null;
            limit = requested ?? DefaultPageSize;
            if (limit < 1 || limit > MaxPageSize)
            {
                error = "Choose a valid page size.";
                return false;
            }

            return true;
        }

        private static bool TryDecodeCursor(
            string token,
            string mode,
            string filterHash,
            out ConnectionCursor cursor,
            out string error)
        {
            error = "Refresh the list and try again.";
            cursor = null;

            if (string.IsNullOrWhiteSpace(token))
                return true;

            if (!ConnectionCursorCodec.TryDecode(token, out cursor))
                return false;

            return string.Equals(cursor.Mode, mode, StringComparison.Ordinal)
                && string.Equals(cursor.FilterHash, filterHash, StringComparison.Ordinal);
        }

        private static ConnectionListMetaDto BuildMeta(
            int pageSize,
            bool hasMore,
            int shown,
            DateTime? sortOn,
            string connectionNumber,
            string mode,
            string filterHash)
        {
            return new ConnectionListMetaDto
            {
                PageSize = pageSize,
                Shown = shown,
                HasMore = hasMore,
                NextCursor = hasMore && sortOn.HasValue && !string.IsNullOrWhiteSpace(connectionNumber)
                    ? ConnectionCursorCodec.Encode(new ConnectionCursor
                    {
                        Mode = mode,
                        FilterHash = filterHash,
                        SortOnUtc = sortOn.Value,
                        ConnectionNumber = connectionNumber
                    })
                    : null
            };
        }

        private static bool TryResolveRequestStatuses(
            string raw,
            out ConnectionStatus[] statuses,
            out string filter)
        {
            statuses = Array.Empty<ConnectionStatus>();
            filter = "pending";

            if (string.IsNullOrWhiteSpace(raw))
            {
                statuses = new[] { ConnectionStatus.Pending };
                return true;
            }

            switch (raw.Trim().ToLowerInvariant())
            {
                case "pending":
                    statuses = new[] { ConnectionStatus.Pending };
                    return true;
                case "history":
                    statuses = new[]
                    {
                        ConnectionStatus.Rejected,
                        ConnectionStatus.Withdrawn,
                        ConnectionStatus.Expired,
                        ConnectionStatus.Blocked
                    };
                    filter = "history";
                    return true;
                case "all":
                    statuses = new[]
                    {
                        ConnectionStatus.Pending,
                        ConnectionStatus.Accepted,
                        ConnectionStatus.Rejected,
                        ConnectionStatus.Withdrawn,
                        ConnectionStatus.Expired,
                        ConnectionStatus.Disconnected,
                        ConnectionStatus.Blocked
                    };
                    filter = "all";
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryResolveConnectionStatuses(
            string raw,
            out ConnectionStatus[] statuses,
            out string filter)
        {
            statuses = Array.Empty<ConnectionStatus>();
            filter = "open";

            if (string.IsNullOrWhiteSpace(raw))
            {
                statuses = new[] { ConnectionStatus.Accepted };
                return true;
            }

            switch (raw.Trim().ToLowerInvariant())
            {
                case "open":
                    statuses = new[] { ConnectionStatus.Accepted };
                    return true;
                case "closed":
                    statuses = new[]
                    {
                        ConnectionStatus.Disconnected,
                        ConnectionStatus.Blocked
                    };
                    filter = "closed";
                    return true;
                case "all":
                    statuses = new[]
                    {
                        ConnectionStatus.Accepted,
                        ConnectionStatus.Disconnected,
                        ConnectionStatus.Blocked
                    };
                    filter = "all";
                    return true;
                default:
                    return false;
            }
        }
    }
}
