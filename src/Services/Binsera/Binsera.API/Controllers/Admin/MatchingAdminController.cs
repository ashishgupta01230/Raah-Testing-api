using Binsera.Core.Auth.Domain;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Matching.Contracts;
using Binsera.Core.Matching.Models.Raah;
using HautSphere.BuildingBlocks.Configuration.Controller;
using Microsoft.AspNetCore.Mvc;

namespace Binsera.API.Controllers.Admin
{
    [Route("admin")]
    public class MatchingAdminController(
        IAdminMatchingService adminMatchingService,
        IMatchingHealthQuery matchingHealthQuery,
        ITestMatchService testMatchService) : ApiControllerBase
    {
        private bool IsAdmin => RoleId == (int)RoleType.Admin || RoleId == (int)RoleType.SubAdmin;

        [HttpPost("matching/recalculate")]
        public async Task<IActionResult> Recalculate(CancellationToken ct)
        {
            if (!IsAdmin)
                return StatusCode(403);

            return Map(await adminMatchingService.RecalculateAsync(UserId, ct));
        }

        [HttpGet("matching/runs/{runId:long}")]
        public async Task<IActionResult> GetRun(long runId, CancellationToken ct)
        {
            if (!IsAdmin)
                return StatusCode(403);

            return Map(await adminMatchingService.GetRunAsync(runId, ct));
        }

        [HttpGet("matching-health")]
        public async Task<IActionResult> GetHealth(CancellationToken ct)
        {
            if (!IsAdmin)
                return StatusCode(403);

            return Ok(await matchingHealthQuery.GetHealthAsync(ct));
        }

        [HttpGet("matching-health/unmatched-stops")]
        public async Task<IActionResult> GetUnmatchedStops(CancellationToken ct)
        {
            if (!IsAdmin)
                return StatusCode(403);

            return Ok(await matchingHealthQuery.GetUnmatchedStopsAsync(ct));
        }

        [HttpPost("config/test-match")]
        public async Task<IActionResult> TestMatch(
            [FromBody] TestMatchRequest request,
            CancellationToken ct)
        {
            if (!IsAdmin)
                return StatusCode(403);

            if (request?.Saathi == null || request.Raahi == null)
            {
                return BadRequest(new
                {
                    code = "TEST_MATCH_INVALID",
                    message = "Enter valid sample legs to run the test."
                });
            }

            var result = await testMatchService.RunAsync(request, ct);
            if (result.Result == "Enter valid sample legs to run the test.")
            {
                return BadRequest(new
                {
                    code = "TEST_MATCH_INVALID",
                    message = result.Result
                });
            }

            return Ok(result);
        }

        private IActionResult Map<T>(ProfileResult<T> result)
        {
            if (result.Success)
                return StatusCode(result.StatusCode, result.Data);

            return StatusCode(result.StatusCode, new
            {
                code = result.ErrorCode,
                message = result.Message
            });
        }
    }
}
