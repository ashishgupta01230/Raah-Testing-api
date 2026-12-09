using Binsera.Core.Connections.Contracts;
using Binsera.Core.Connections.Contracts.Gateways;
using Binsera.Core.Connections.Domain.Raah;
using Binsera.Core.Connections.Enums;
using Binsera.Core.Leads.Contracts;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Connections.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class ConnectionExpiryService(
        IUnitOfWork unitOfWork,
        ILeadLifecycleGateway leadLifecycleGateway,
        INotificationGateway notificationGateway) : IConnectionExpiryService
    {
        private const int BatchSize = 200;

        private readonly IRepository<Connection> _connectionRepository = unitOfWork.Repository<Connection>();
        private readonly IRepository<ConnectionHistory> _historyRepository = unitOfWork.Repository<ConnectionHistory>();

        public async Task<int> ExpireDueAsync(CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var due = await _connectionRepository.Table
                .Where(x => x.Status == ConnectionStatus.Pending && x.ExpiresOnUtc <= now)
                .OrderBy(x => x.ExpiresOnUtc)
                .Take(BatchSize)
                .ToListAsync(ct);

            foreach (var connection in due)
            {
                connection.Expire(now);
                await _connectionRepository.Save(connection);

                await _historyRepository.Save(ConnectionHistory.Create(
                    connection.Id,
                    ConnectionHistoryEventType.Expired,
                    ConnectionActorType.System,
                    null,
                    "Connection request expired",
                    now));

                await leadLifecycleGateway.ReopenAfterRequestClosedAsync(connection.LeadId, ct);

                await notificationGateway.NotifyAsync(
                    connection.SenderMemberId,
                    "ConnectionRequestExpired",
                    connection.Id,
                    "Your connection request expired.",
                    ct);
            }

            return due.Count;
        }
    }
}
