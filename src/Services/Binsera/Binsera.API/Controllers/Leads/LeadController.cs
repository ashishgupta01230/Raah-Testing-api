using Binsera.Core.Auth.Domain;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Leads.Contracts;
using Binsera.Core.Leads.Models.Raah;
using HautSphere.BuildingBlocks.Configuration.Controller;
using Microsoft.AspNetCore.Mvc;

namespace Binsera.API.Controllers.Leads
{
    [Route("leads")]
    public class LeadController(
        ILeadQueryService leadQueryService,
        ILeadLifecycleService leadLifecycleService,
        IMemberIdentityService identityService) : ApiControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> List(
            [FromQuery] string leg,
            [FromQuery] string gender,
            [FromQuery] int? limit,
            [FromQuery] string cursor,
            CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadQueryService.GetListAsync(memberId.Value, new LeadListQuery
            {
                Leg = leg,
                Gender = gender,
                Limit = limit,
                Cursor = cursor
            }, ct));
        }

        [HttpGet("dismissed")]
        public async Task<IActionResult> Dismissed(
            [FromQuery] int? limit,
            [FromQuery] string cursor,
            CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadQueryService.GetDismissedAsync(memberId.Value, limit, cursor, ct));
        }

        [HttpGet("{leadId:long}")]
        public async Task<IActionResult> Detail(long leadId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadQueryService.GetDetailAsync(memberId.Value, leadId, ct));
        }

        [HttpPost("{leadId:long}/dismiss")]
        public async Task<IActionResult> Dismiss(long leadId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadLifecycleService.DismissAsync(memberId.Value, leadId, ct));
        }

        [HttpPost("{leadId:long}/undo-dismiss")]
        public async Task<IActionResult> UndoDismiss(long leadId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadLifecycleService.UndoDismissAsync(memberId.Value, leadId, ct));
        }

        [HttpGet("{leadId:long}/connect-preflight")]
        public async Task<IActionResult> ConnectPreflight(long leadId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadLifecycleService.GetConnectPreflightAsync(memberId.Value, leadId, ct));
        }

        [HttpPost("{leadId:long}/connect")]
        public async Task<IActionResult> Connect(long leadId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadLifecycleService.ConnectAsync(memberId.Value, leadId, ct));
        }

        [HttpGet("{leadId:long}/history")]
        public async Task<IActionResult> History(long leadId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await leadQueryService.GetHistoryAsync(memberId.Value, leadId, ct));
        }

        private async Task<long?> ResolveMemberIdAsync(CancellationToken ct)
        {
            var identity = await identityService.GetByLoginIdAsync(UserName, ct);
            if (identity != null)
                return identity.MemberId;

            if (MemberGraphId.HasValue)
            {
                var byGraph = await identityService.GetByGraphIdAsync(MemberGraphId.Value.ToString(), ct);
                if (byGraph != null)
                    return byGraph.MemberId;
            }

            return null;
        }

        private IActionResult Map<T>(ProfileResult<T> result)
        {
            if (result.Success)
                return StatusCode(result.StatusCode, result.Data);

            return StatusCode(result.StatusCode, new
            {
                code = result.ErrorCode,
                message = result.Message,
                details = result.Details
            });
        }
    }
}
