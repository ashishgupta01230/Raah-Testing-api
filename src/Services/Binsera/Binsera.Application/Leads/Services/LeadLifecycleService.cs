using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Leads.Contracts;
using Binsera.Core.Leads.Contracts.Gateways;
using Binsera.Core.Leads.Enums;
using Binsera.Core.Leads.Models.Raah;
using Binsera.Core.Matching.Domain.Raah;
using Binsera.Core.Matching.Enums;
using Binsera.Core.Members.Contracts;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Leads.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class LeadLifecycleService(
        IUnitOfWork unitOfWork,
        IPublicMemberProfileService publicMemberProfileService,
        IConnectionRequestGateway connectionRequestGateway,
        ILeadHistoryWriter historyWriter,
        IAppConfigReader config) : ILeadLifecycleService, ILeadLifecycleGateway
    {
        private const string DefaultRequestMessage = "Hello, I want to connect with you";

        private readonly IRepository<Lead> _leadRepository = unitOfWork.Repository<Lead>();

        public async Task<ProfileResult<DismissResultDto>> DismissAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            var lead = await _leadRepository.Table
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == viewerMemberId, ct);

            if (lead == null)
                return ProfileResult<DismissResultDto>.Fail(404, "LEAD_NOT_FOUND", "This lead is not available.");

            if (lead.Status == LeadStatus.Dismissed)
                return ProfileResult<DismissResultDto>.Ok(new DismissResultDto
                {
                    LeadId = lead.Id,
                    Status = lead.Status.ToString()
                });

            if (lead.Status != LeadStatus.New && lead.Status != LeadStatus.Viewed)
                return ProfileResult<DismissResultDto>.Fail(
                    409, "LEAD_DISMISS_NOT_ALLOWED", "This lead cannot be dismissed now.");

            lead.Dismiss(DateTime.UtcNow);
            await _leadRepository.Save(lead);
            await historyWriter.AppendAsync(lead.Id, LeadHistoryEventType.Dismissed, viewerMemberId, "Lead dismissed", ct);

            return ProfileResult<DismissResultDto>.Ok(new DismissResultDto
            {
                LeadId = lead.Id,
                Status = lead.Status.ToString()
            });
        }

        public async Task<ProfileResult<UndoDismissResultDto>> UndoDismissAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            var lead = await _leadRepository.Table
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == viewerMemberId, ct);

            if (lead == null)
                return ProfileResult<UndoDismissResultDto>.Fail(404, "LEAD_NOT_FOUND", "This lead is not available.");

            if (lead.Status != LeadStatus.Dismissed)
                return ProfileResult<UndoDismissResultDto>.Fail(
                    409, "LEAD_UNDO_NOT_ALLOWED", "This lead is not dismissed.");

            lead.UndoDismiss();
            await _leadRepository.Save(lead);
            await historyWriter.AppendAsync(lead.Id, LeadHistoryEventType.Undone, viewerMemberId, "Dismissal undone", ct);

            return ProfileResult<UndoDismissResultDto>.Ok(new UndoDismissResultDto
            {
                LeadId = lead.Id,
                Status = lead.Status.ToString()
            });
        }

        public async Task<ProfileResult<ConnectPreflightDto>> GetConnectPreflightAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            var lead = await _leadRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == viewerMemberId, ct);

            if (lead == null)
                return ProfileResult<ConnectPreflightDto>.Fail(404, "LEAD_NOT_FOUND", "This lead is not available.");

            if (lead.Status == LeadStatus.WithdrawnBySystem)
                return ProfileResult<ConnectPreflightDto>.Fail(409, "LEAD_WITHDRAWN", "This person is no longer available.");

            if (lead.Status == LeadStatus.Dismissed)
                return ProfileResult<ConnectPreflightDto>.Fail(
                    409, "LEAD_NOT_CONNECTABLE", "This lead is not available for a request.");

            var eligibility = await connectionRequestGateway.GetEligibilityAsync(
                viewerMemberId,
                lead.MatchedMemberId,
                lead.Id,
                ct);

            var profile = await publicMemberProfileService.GetAsync(lead.MatchedMemberId, viewerMemberId, ct);

            return ProfileResult<ConnectPreflightDto>.Ok(new ConnectPreflightDto
            {
                CanConnect = eligibility.CanConnect,
                State = eligibility.State.ToString(),
                DisabledReasonCode = eligibility.DisabledReasonCode,
                DisabledReasonMessage = eligibility.DisabledReasonMessage,
                RequestMessage = config.GetString(RaahConfigKeys.RequestMessage, DefaultRequestMessage),
                MatchedMemberName = profile.Success ? profile.Data?.FullName : null,
                IncomingConnectionId = eligibility.IncomingConnectionId,
                OutgoingConnectionId = eligibility.OutgoingConnectionId,
                DaysLeft = eligibility.DaysLeft
            });
        }

        public async Task<ProfileResult<ConnectResultDto>> ConnectAsync(
            long viewerMemberId,
            long leadId,
            CancellationToken ct = default)
        {
            var lead = await _leadRepository.Table
                .FirstOrDefaultAsync(x => x.Id == leadId && x.ForMemberId == viewerMemberId, ct);

            if (lead == null)
                return ProfileResult<ConnectResultDto>.Fail(404, "LEAD_NOT_FOUND", "This lead is not available.");

            if (lead.Status == LeadStatus.WithdrawnBySystem)
                return ProfileResult<ConnectResultDto>.Fail(409, "LEAD_WITHDRAWN", "This person is no longer available.");

            if (lead.Status == LeadStatus.Dismissed || lead.Status == LeadStatus.Requested)
                return ProfileResult<ConnectResultDto>.Fail(
                    409, "LEAD_NOT_CONNECTABLE", "This lead is not available for a request.");

            await unitOfWork.StartTransactionAsync(ct);
            try
            {
                var sendResult = await connectionRequestGateway.SendRequestAsync(
                    viewerMemberId,
                    lead.MatchedMemberId,
                    lead.Id,
                    ct);

                if (!sendResult.Success)
                {
                    await unitOfWork.RollbackAsync(ct);
                    return MapSendFailure(sendResult);
                }

                await MarkRequestedInternalAsync(lead, sendResult.ConnectionId, viewerMemberId, ct);
                await unitOfWork.CommitAsync(ct);

                return ProfileResult<ConnectResultDto>.Ok(new ConnectResultDto
                {
                    ConnectionId = sendResult.ConnectionId ?? 0,
                    ConnectionNumber = sendResult.ConnectionNumber,
                    ConnectionStatus = "Pending",
                    LeadStatus = LeadStatus.Requested.ToString()
                });
            }
            catch
            {
                await unitOfWork.RollbackAsync(ct);
                throw;
            }
        }

        public async Task MarkRequestedAsync(long leadId, long connectionId, CancellationToken ct = default)
        {
            var lead = await _leadRepository.Table.FirstOrDefaultAsync(x => x.Id == leadId, ct);
            if (lead == null)
                return;

            await MarkRequestedInternalAsync(lead, connectionId, null, ct);
        }

        public async Task ReopenAfterRequestClosedAsync(long leadId, CancellationToken ct = default)
        {
            var lead = await _leadRepository.Table.FirstOrDefaultAsync(x => x.Id == leadId, ct);
            if (lead == null)
                return;

            if (lead.Status != LeadStatus.Requested)
                return;

            lead.Reopen();
            await _leadRepository.Save(lead);
            await historyWriter.AppendAsync(
                lead.Id,
                LeadHistoryEventType.RequestClosed,
                null,
                "Request closed",
                ct);
        }

        private async Task MarkRequestedInternalAsync(
            Lead lead,
            long? connectionId,
            long? actorMemberId,
            CancellationToken ct)
        {
            lead.MarkRequested();
            await _leadRepository.Save(lead);
            await historyWriter.AppendAsync(
                lead.Id,
                LeadHistoryEventType.Requested,
                actorMemberId,
                "Connection request sent",
                ct);
        }

        private static ProfileResult<ConnectResultDto> MapSendFailure(ConnectionRequestResult result)
        {
            var status = result.ErrorCode switch
            {
                "CONNECT_NOT_AVAILABLE" => 503,
                _ => 409
            };

            object details = null;
            if (result.DaysLeft.HasValue)
                details = new { daysLeft = result.DaysLeft.Value };
            else if (result.IncomingConnectionId.HasValue)
                details = new { incomingConnectionId = result.IncomingConnectionId.Value };

            return ProfileResult<ConnectResultDto>.Fail(
                status,
                result.ErrorCode ?? "LEAD_NOT_CONNECTABLE",
                result.Message ?? "This lead is not available for a request.",
                details);
        }
    }
}
