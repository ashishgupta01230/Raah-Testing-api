using Binsera.Core.Auth.Domain;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Members.Domain;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Foundation.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class SessionRevoker(IUnitOfWork unitOfWork) : ISessionRevoker
    {
        private readonly IRepository<Member> _memberRepository = unitOfWork.Repository<Member>();
        private readonly IRepository<UserLogin> _userLoginRepository = unitOfWork.Repository<UserLogin>();
        private readonly IRepository<UserLog> _userLogRepository = unitOfWork.Repository<UserLog>();

        public async Task RevokeAllAsync(long memberId, CancellationToken ct = default)
        {
            var member = await _memberRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.Id == memberId, ct);

            if (member == null || string.IsNullOrWhiteSpace(member.LoginID))
                return;

            var normalized = member.LoginID.Trim().ToLower();
            var login = await _userLoginRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.UserName.ToLower() == normalized, ct);

            if (login == null)
                return;

            var sessions = await _userLogRepository.Table
                .Where(x => x.UserId == login.Id && x.IsSessionActivated)
                .ToListAsync(ct);

            if (sessions.Count == 0)
                return;

            foreach (var session in sessions)
                session.RevokeSession();

            await _userLogRepository.SaveAll(sessions);
        }
    }
}
