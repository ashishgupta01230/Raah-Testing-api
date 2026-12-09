using Binsera.Core.Auth.Domain;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Members.Domain;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Foundation.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class MemberStatusService(IUnitOfWork unitOfWork) : IMemberStatusService
    {
        private readonly IRepository<Member> _memberRepository = unitOfWork.Repository<Member>();
        private readonly IRepository<UserLogin> _userLoginRepository = unitOfWork.Repository<UserLogin>();

        public async Task<string> GetStatusAsync(long memberId, CancellationToken ct = default)
        {
            var login = await FindLoginAsync(memberId, ct);
            return login?.IsActive == true ? "Active" : "Inactive";
        }

        public async Task SetInactiveAsync(long memberId, CancellationToken ct = default)
        {
            var member = await _memberRepository.GetAsync(x => x.Id == memberId);
            if (member == null)
                return;

            var login = await FindLoginAsync(memberId, ct);
            if (login == null || !login.IsActive)
                return;

            member.SetActiveStatus(false);
            login.UpdateStatus(false);

            await _memberRepository.Save(member);
            await _userLoginRepository.Save(login);
        }

        private async Task<UserLogin> FindLoginAsync(long memberId, CancellationToken ct)
        {
            var member = await _memberRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == memberId, ct);

            if (member == null || string.IsNullOrWhiteSpace(member.LoginID))
                return null;

            var normalized = member.LoginID.Trim().ToLower();
            return await _userLoginRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.UserName.ToLower() == normalized, ct);
        }
    }
}
