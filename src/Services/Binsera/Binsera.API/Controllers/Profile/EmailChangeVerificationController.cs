using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Contracts;
using Binsera.Core.Members.Models.Raah;
using HautSphere.BuildingBlocks.Configuration.Controller;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Binsera.API.Controllers.Profile
{
    [Route("auth/email-change")]
    public class EmailChangeVerificationController(IMemberEmailChangeService emailChangeService) : ApiControllerBase
    {
        [AllowAnonymous]
        [HttpPost("verify")]
        public async Task<IActionResult> Verify([FromBody] VerifyEmailChangeRequest request, CancellationToken ct)
        {
            var result = await emailChangeService.VerifyAsync(request?.Token, ct);
            return ToActionResult(result);
        }

        private IActionResult ToActionResult<T>(ProfileResult<T> result)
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
