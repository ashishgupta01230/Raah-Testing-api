using Binsera.Core.Connections.Contracts;
using Binsera.Core.Connections.Contracts.Gateways;
using Binsera.Core.Connections.Domain.Raah;
using Binsera.Core.Connections.Enums;
using Binsera.Core.Connections.Models.Raah;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Leads.Contracts;
using Binsera.Core.Leads.Contracts.Gateways;
using Binsera.Core.Matching.Contracts.Gateways;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Contracts.Gateways;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Connections.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class ConnectionLifecycleService(
        IUnitOfWork unitOfWork,
        IPublicMemberProfileService publicMemberProfileService,
        ILeadLifecycleGateway leadLifecycleGateway,
        IMemberStatusReader memberStatusReader,
        IInteractionPolicyGateway interactionPolicyGateway,
        IChatLifecycleGateway chatLifecycleGateway,
        INotificationGateway notificationGateway)
        : IConnectionLifecycleService,
          IConnectionLifecycleGateway,
          IConnectionReadGateway,
          IPendingRequestGateway,
          IConnectionGateway
    {
        private readonly IRepository<Connection> _connectionRepository = unitOfWork.Repository<Connection>();
        private readonly IRepository<ConnectionHistory> _historyRepository = unitOfWork.Repository<ConnectionHistory>();

        public async Task<ProfileResult<ConnectionActionResultDto>> AcceptAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default)
        {
            var connection = await _connectionRepository.Table
                .FirstOrDefaultAsync(x => x.Id == connectionId, ct);

            if (connection == null || !IsParticipant(connection, viewerMemberId))
                return NotFound();

            if (connection.ReceiverMemberId != viewerMemberId)
                return ProfileResult<ConnectionActionResultDto>.Fail(
                    403, "CONNECTION_NOT_RECEIVER", "Only the receiver can answer this request.");

            if (connection.Status != ConnectionStatus.Pending)
                return NotPending();

            var statuses = await memberStatusReader.GetStatusesAsync(new[] { connection.SenderMemberId }, ct);
            statuses.TryGetValue(connection.SenderMemberId, out var senderStatus);
            if (!string.Equals(senderStatus, "Active", StringComparison.OrdinalIgnoreCase))
                return ProfileResult<ConnectionActionResultDto>.Fail(
                    409, "CONNECTION_ALREADY_CLOSED", "This request is no longer open.");

            if (await interactionPolicyGateway.IsBlockedPairAsync(
                connection.SenderMemberId,
                connection.ReceiverMemberId,
                ct))
                return ProfileResult<ConnectionActionResultDto>.Fail(
                    409, "MEMBER_BLOCKED", "This request is no longer available.");

            var now = DateTime.UtcNow;
            long? chatId = null;

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                connection.Accept(now);
                await _connectionRepository.Save(connection);

                await AppendHistoryAsync(
                    connection.Id,
                    ConnectionHistoryEventType.Accepted,
                    ConnectionActorType.Member,
                    viewerMemberId,
                    "Connection request accepted",
                    now,
                    ct);

                chatId = await chatLifecycleGateway.OpenChatAsync(connection.Id, connection.RequestMessage, ct);

                await notificationGateway.NotifyAsync(
                    connection.SenderMemberId,
                    "ConnectionAccepted",
                    connection.Id,
                    "Your connection request was accepted.",
                    ct);

                await notificationGateway.NotifyAsync(
                    connection.ReceiverMemberId,
                    "ConnectionAccepted",
                    connection.Id,
                    "You accepted a connection request.",
                    ct);

                await unitOfWork.CommitAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }

            var otherName = await ResolveOtherMemberNameAsync(connection.SenderMemberId, viewerMemberId, ct);

            return ProfileResult<ConnectionActionResultDto>.Ok(new ConnectionActionResultDto
            {
                ConnectionId = connection.Id,
                ConnectionNumber = connection.ConnectionNumber,
                Status = connection.Status.ToString(),
                StatusLabel = "Connected",
                OtherMemberName = otherName,
                ChatId = chatId
            });
        }

        public async Task<ProfileResult<ConnectionActionResultDto>> RejectAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default)
        {
            var connection = await _connectionRepository.Table
                .FirstOrDefaultAsync(x => x.Id == connectionId, ct);

            if (connection == null || !IsParticipant(connection, viewerMemberId))
                return NotFound();

            if (connection.ReceiverMemberId != viewerMemberId)
                return ProfileResult<ConnectionActionResultDto>.Fail(
                    403, "CONNECTION_NOT_RECEIVER", "Only the receiver can answer this request.");

            if (connection.Status != ConnectionStatus.Pending)
                return NotPending();

            var now = DateTime.UtcNow;

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                connection.Reject(now);
                await _connectionRepository.Save(connection);

                await AppendHistoryAsync(
                    connection.Id,
                    ConnectionHistoryEventType.Rejected,
                    ConnectionActorType.Member,
                    viewerMemberId,
                    "Connection request rejected",
                    now,
                    ct);

                await leadLifecycleGateway.ReopenAfterRequestClosedAsync(connection.LeadId, ct);

                await notificationGateway.NotifyAsync(
                    connection.SenderMemberId,
                    "ConnectionRejected",
                    connection.Id,
                    "Your request was not accepted.",
                    ct);

                await unitOfWork.CommitAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }

            var otherName = await ResolveOtherMemberNameAsync(connection.SenderMemberId, viewerMemberId, ct);

            return ProfileResult<ConnectionActionResultDto>.Ok(new ConnectionActionResultDto
            {
                ConnectionId = connection.Id,
                ConnectionNumber = connection.ConnectionNumber,
                Status = connection.Status.ToString(),
                StatusLabel = "Rejected",
                OtherMemberName = otherName
            });
        }

        public async Task<ProfileResult<ConnectionActionResultDto>> WithdrawAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default)
        {
            var connection = await _connectionRepository.Table
                .FirstOrDefaultAsync(x => x.Id == connectionId, ct);

            if (connection == null || !IsParticipant(connection, viewerMemberId))
                return NotFound();

            if (connection.SenderMemberId != viewerMemberId)
                return ProfileResult<ConnectionActionResultDto>.Fail(
                    403, "CONNECTION_NOT_SENDER", "Only the sender can withdraw this request.");

            if (connection.Status != ConnectionStatus.Pending)
                return NotPending();

            var now = DateTime.UtcNow;

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                connection.Withdraw(now, viewerMemberId, ConnectionEndReason.SenderWithdrew);
                await _connectionRepository.Save(connection);

                await AppendHistoryAsync(
                    connection.Id,
                    ConnectionHistoryEventType.Withdrawn,
                    ConnectionActorType.Member,
                    viewerMemberId,
                    "Connection request withdrawn",
                    now,
                    ct);

                await leadLifecycleGateway.ReopenAfterRequestClosedAsync(connection.LeadId, ct);
                await unitOfWork.CommitAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }

            var otherName = await ResolveOtherMemberNameAsync(connection.ReceiverMemberId, viewerMemberId, ct);

            return ProfileResult<ConnectionActionResultDto>.Ok(new ConnectionActionResultDto
            {
                ConnectionId = connection.Id,
                ConnectionNumber = connection.ConnectionNumber,
                Status = connection.Status.ToString(),
                StatusLabel = "Withdrawn",
                OtherMemberName = otherName
            });
        }

        public async Task<ProfileResult<ConnectionActionResultDto>> DisconnectAsync(
            long viewerMemberId,
            long connectionId,
            CancellationToken ct = default)
        {
            var connection = await _connectionRepository.Table
                .FirstOrDefaultAsync(x => x.Id == connectionId, ct);

            if (connection == null || !IsParticipant(connection, viewerMemberId))
                return NotFound();

            if (connection.Status != ConnectionStatus.Accepted)
                return ProfileResult<ConnectionActionResultDto>.Fail(
                    409, "CONNECTION_NOT_ACCEPTED", "This connection is not open.");

            var now = DateTime.UtcNow;
            var otherMemberId = connection.SenderMemberId == viewerMemberId
                ? connection.ReceiverMemberId
                : connection.SenderMemberId;

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                connection.Disconnect(now, viewerMemberId, ConnectionEndReason.MemberDisconnected);
                await _connectionRepository.Save(connection);

                await AppendHistoryAsync(
                    connection.Id,
                    ConnectionHistoryEventType.Disconnected,
                    ConnectionActorType.Member,
                    viewerMemberId,
                    "Connection ended",
                    now,
                    ct);

                await chatLifecycleGateway.CloseChatAsync(connection.Id, "Connection ended", ct);

                await notificationGateway.NotifyAsync(
                    otherMemberId,
                    "ConnectionDisconnected",
                    connection.Id,
                    "A connection has ended.",
                    ct);

                await unitOfWork.CommitAsync(ct);
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }

            var otherName = await ResolveOtherMemberNameAsync(otherMemberId, viewerMemberId, ct);

            return ProfileResult<ConnectionActionResultDto>.Ok(new ConnectionActionResultDto
            {
                ConnectionId = connection.Id,
                ConnectionNumber = connection.ConnectionNumber,
                Status = connection.Status.ToString(),
                StatusLabel = "Ended",
                OtherMemberName = otherName
            });
        }

        public async Task<int> WithdrawPendingForMemberAsync(
            long memberId,
            ConnectionEndReason reason,
            CancellationToken ct = default)
        {
            var connections = await _connectionRepository.Table
                .Where(x => x.Status == ConnectionStatus.Pending
                    && (x.SenderMemberId == memberId || x.ReceiverMemberId == memberId))
                .ToListAsync(ct);

            var now = DateTime.UtcNow;
            foreach (var connection in connections)
            {
                connection.Withdraw(now, null, reason);
                await _connectionRepository.Save(connection);

                await AppendHistoryAsync(
                    connection.Id,
                    ConnectionHistoryEventType.Withdrawn,
                    ConnectionActorType.System,
                    null,
                    "Connection request withdrawn by the system",
                    now,
                    ct);

                await leadLifecycleGateway.ReopenAfterRequestClosedAsync(connection.LeadId, ct);

                var otherMemberId = connection.SenderMemberId == memberId
                    ? connection.ReceiverMemberId
                    : connection.SenderMemberId;

                await notificationGateway.NotifyAsync(
                    otherMemberId,
                    "ConnectionRequestWithdrawn",
                    connection.Id,
                    "A pending connection request was withdrawn.",
                    ct);
            }

            return connections.Count;
        }

        public async Task EndAcceptedAsync(
            long connectionId,
            ConnectionEndReason reason,
            CancellationToken ct = default)
        {
            var connection = await _connectionRepository.Table
                .FirstOrDefaultAsync(x => x.Id == connectionId && x.Status == ConnectionStatus.Accepted, ct);

            if (connection == null)
                return;

            var now = DateTime.UtcNow;
            connection.Disconnect(now, null, reason);
            await _connectionRepository.Save(connection);

            await AppendHistoryAsync(
                connection.Id,
                ConnectionHistoryEventType.Disconnected,
                ConnectionActorType.System,
                null,
                "Connection ended by the system",
                now,
                ct);

            await chatLifecycleGateway.CloseChatAsync(connection.Id, "Connection ended", ct);
        }

        public async Task<int> EndForBlockAsync(
            long memberAId,
            long memberBId,
            CancellationToken ct = default)
        {
            var lower = Math.Min(memberAId, memberBId);
            var higher = Math.Max(memberAId, memberBId);
            var now = DateTime.UtcNow;

            var connections = await _connectionRepository.Table
                .Where(x => x.LowerMemberId == lower
                    && x.HigherMemberId == higher
                    && (x.Status == ConnectionStatus.Pending || x.Status == ConnectionStatus.Accepted))
                .ToListAsync(ct);

            foreach (var connection in connections)
            {
                if (connection.Status == ConnectionStatus.Pending)
                {
                    connection.Withdraw(now, null, ConnectionEndReason.MemberBlocked);
                    await _connectionRepository.Save(connection);

                    await AppendHistoryAsync(
                        connection.Id,
                        ConnectionHistoryEventType.Withdrawn,
                        ConnectionActorType.System,
                        null,
                        "Connection request withdrawn",
                        now,
                        ct);

                    await leadLifecycleGateway.ReopenAfterRequestClosedAsync(connection.LeadId, ct);
                }
                else
                {
                    connection.Block(now, null);
                    await _connectionRepository.Save(connection);

                    await AppendHistoryAsync(
                        connection.Id,
                        ConnectionHistoryEventType.Blocked,
                        ConnectionActorType.System,
                        null,
                        "Connection ended",
                        now,
                        ct);

                    await chatLifecycleGateway.CloseChatAsync(connection.Id, "Connection ended", ct);
                }
            }

            return connections.Count;
        }

        public async Task<int> CountActiveRequestsAsync(long memberId, CancellationToken ct = default)
            => await _connectionRepository.TableNoTracking
                .CountAsync(x => x.Status == ConnectionStatus.Pending
                    && (x.SenderMemberId == memberId || x.ReceiverMemberId == memberId), ct);

        public Task<int> WithdrawPendingAsync(long memberId, CancellationToken ct = default)
            => WithdrawPendingForMemberAsync(memberId, ConnectionEndReason.RouteDeactivated, ct);

        public async Task<int> CountActiveConnectionsAsync(long memberId, CancellationToken ct = default)
            => await _connectionRepository.TableNoTracking
                .CountAsync(x => x.Status == ConnectionStatus.Accepted
                    && (x.SenderMemberId == memberId || x.ReceiverMemberId == memberId), ct);

        public async Task<int> CloseActiveConnectionsAsync(long memberId, CancellationToken ct = default)
        {
            var connections = await _connectionRepository.Table
                .Where(x => x.Status == ConnectionStatus.Accepted
                    && (x.SenderMemberId == memberId || x.ReceiverMemberId == memberId))
                .ToListAsync(ct);

            var now = DateTime.UtcNow;
            foreach (var connection in connections)
            {
                connection.Disconnect(now, null, ConnectionEndReason.MemberDeactivated);
                await _connectionRepository.Save(connection);

                await AppendHistoryAsync(
                    connection.Id,
                    ConnectionHistoryEventType.Disconnected,
                    ConnectionActorType.System,
                    null,
                    "Connection ended",
                    now,
                    ct);

                await chatLifecycleGateway.CloseChatAsync(connection.Id, "Connection ended", ct);
            }

            return connections.Count;
        }

        public async Task<Connection> GetOpenConnectionAsync(
            long memberAId,
            long memberBId,
            CancellationToken ct = default)
        {
            var lower = Math.Min(memberAId, memberBId);
            var higher = Math.Max(memberAId, memberBId);

            return await _connectionRepository.TableNoTracking
                .Where(x => x.LowerMemberId == lower
                    && x.HigherMemberId == higher
                    && (x.Status == ConnectionStatus.Pending || x.Status == ConnectionStatus.Accepted))
                .OrderByDescending(x => x.SentOnUtc)
                .FirstOrDefaultAsync(ct);
        }

        public Task<Connection> GetForChatAsync(long connectionId, CancellationToken ct = default)
            => _connectionRepository.TableNoTracking.FirstOrDefaultAsync(x => x.Id == connectionId, ct);

        public async Task<ConnectionSnapshotDto> GetSnapshotAsync(long connectionId, CancellationToken ct = default)
        {
            var connection = await _connectionRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == connectionId, ct);

            if (connection == null)
                return null;

            return new ConnectionSnapshotDto
            {
                ConnectionId = connection.Id,
                ConnectionNumber = connection.ConnectionNumber,
                SenderMemberId = connection.SenderMemberId,
                ReceiverMemberId = connection.ReceiverMemberId,
                Status = connection.Status.ToString(),
                SenderRouteSnapshotJson = connection.SenderRouteSnapshotJson,
                ReceiverRouteSnapshotJson = connection.ReceiverRouteSnapshotJson,
                MatchSnapshotJson = connection.MatchSnapshotJson
            };
        }

        public async Task<bool> IsChatOpenAsync(long connectionId, CancellationToken ct = default)
        {
            var state = await chatLifecycleGateway.GetStateAsync(connectionId, 0, ct);
            return state.IsOpen;
        }

        private async Task AppendHistoryAsync(
            long connectionId,
            ConnectionHistoryEventType eventType,
            ConnectionActorType actorType,
            long? actorMemberId,
            string detail,
            DateTime occurredOnUtc,
            CancellationToken ct)
        {
            await _historyRepository.Save(ConnectionHistory.Create(
                connectionId,
                eventType,
                actorType,
                actorMemberId,
                detail,
                occurredOnUtc));
        }

        private async Task<string> ResolveOtherMemberNameAsync(
            long otherMemberId,
            long viewerMemberId,
            CancellationToken ct)
        {
            var profile = await publicMemberProfileService.GetAsync(otherMemberId, viewerMemberId, ct);
            return profile.Success ? profile.Data?.FullName : null;
        }

        private static bool IsParticipant(Connection connection, long memberId)
            => connection.SenderMemberId == memberId || connection.ReceiverMemberId == memberId;

        private static ProfileResult<ConnectionActionResultDto> NotFound()
            => ProfileResult<ConnectionActionResultDto>.Fail(
                404, "CONNECTION_NOT_FOUND", "This request is not available.");

        private static ProfileResult<ConnectionActionResultDto> NotPending()
            => ProfileResult<ConnectionActionResultDto>.Fail(
                409, "CONNECTION_NOT_PENDING", "This request has already been answered.");
    }
}
