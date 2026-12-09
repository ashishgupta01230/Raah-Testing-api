using Binsera.Core.Auth.Domain;
using Binsera.Core.Connections.Contracts;
using Binsera.Core.Connections.Models.Raah;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using HautSphere.BuildingBlocks.Configuration.Controller;
using Microsoft.AspNetCore.Mvc;

namespace Binsera.API.Controllers.Connections
{
    [Route("connections")]
    public class ConnectionController(
        IConnectionQueryService connectionQueryService,
        IConnectionLifecycleService connectionLifecycleService,
        IMemberIdentityService identityService) : ApiControllerBase
    {
        [HttpGet("requests/received")]
        public async Task<IActionResult> Received(
            [FromQuery] string status,
            [FromQuery] int? limit,
            [FromQuery] string cursor,
            CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionQueryService.GetReceivedAsync(memberId.Value, new ConnectionListQuery
            {
                Status = status,
                Limit = limit,
                Cursor = cursor
            }, ct));
        }

        [HttpGet("requests/sent")]
        public async Task<IActionResult> Sent(
            [FromQuery] string status,
            [FromQuery] int? limit,
            [FromQuery] string cursor,
            CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionQueryService.GetSentAsync(memberId.Value, new ConnectionListQuery
            {
                Status = status,
                Limit = limit,
                Cursor = cursor
            }, ct));
        }

        [HttpGet]
        public async Task<IActionResult> List(
            [FromQuery] string status,
            [FromQuery] int? limit,
            [FromQuery] string cursor,
            CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionQueryService.GetConnectionsAsync(memberId.Value, new ConnectionListQuery
            {
                Status = status,
                Limit = limit,
                Cursor = cursor
            }, ct));
        }

        [HttpGet("{connectionId:long}")]
        public async Task<IActionResult> Detail(long connectionId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionQueryService.GetDetailAsync(memberId.Value, connectionId, ct));
        }

        [HttpPost("{connectionId:long}/accept")]
        public async Task<IActionResult> Accept(long connectionId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionLifecycleService.AcceptAsync(memberId.Value, connectionId, ct));
        }

        [HttpPost("{connectionId:long}/reject")]
        public async Task<IActionResult> Reject(long connectionId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionLifecycleService.RejectAsync(memberId.Value, connectionId, ct));
        }

        [HttpPost("{connectionId:long}/withdraw")]
        public async Task<IActionResult> Withdraw(long connectionId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionLifecycleService.WithdrawAsync(memberId.Value, connectionId, ct));
        }

        [HttpPost("{connectionId:long}/disconnect")]
        public async Task<IActionResult> Disconnect(long connectionId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionLifecycleService.DisconnectAsync(memberId.Value, connectionId, ct));
        }

        [HttpGet("{connectionId:long}/history")]
        public async Task<IActionResult> History(long connectionId, CancellationToken ct)
        {
            if (RoleId != (int)RoleType.Member)
                return StatusCode(403);

            var memberId = await ResolveMemberIdAsync(ct);
            if (!memberId.HasValue)
                return StatusCode(403);

            return Map(await connectionQueryService.GetHistoryAsync(memberId.Value, connectionId, ct));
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
