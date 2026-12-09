using Binsera.Core.Auth.Domain;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Domain;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Foundation.Services
{
    [AutoRegister(includeInterfaces: true)]
    public class MemberIdentityService(IUnitOfWork unitOfWork) : IMemberIdentityService
    {
        private readonly IRepository<Member> _memberRepository = unitOfWork.Repository<Member>();
        private readonly IRepository<UserLogin> _userLoginRepository = unitOfWork.Repository<UserLogin>();

        public async Task<MemberIdentity> GetAsync(long memberId, CancellationToken ct = default)
        {
            var member = await _memberRepository.GetAsync(x => x.Id == memberId);
            if (member == null)
                return null;

            var login = await FindLoginAsync(member.LoginID, ct);
            return Map(member, login);
        }

        public async Task<MemberIdentity> GetByLoginIdAsync(string loginId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(loginId))
                return null;

            var normalized = loginId.Trim().ToLower();
            var member = await _memberRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.LoginID != null && x.LoginID.ToLower() == normalized, ct);

            if (member == null)
                return null;

            var login = await FindLoginAsync(member.LoginID, ct);
            return Map(member, login);
        }

        public async Task<MemberIdentity> GetByGraphIdAsync(string graphId, CancellationToken ct = default)
        {
            if (!Guid.TryParse(graphId, out var parsed))
                return null;

            var member = await _memberRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.MemberGraphId == parsed, ct);

            if (member == null)
                return null;

            var login = await FindLoginAsync(member.LoginID, ct);
            return Map(member, login);
        }

        public async Task<bool> UpdateNameAsync(long memberId, string fullName, CancellationToken ct = default)
        {
            var member = await _memberRepository.GetAsync(x => x.Id == memberId);
            if (member == null)
                return false;

            member.UpdateName(fullName);
            await _memberRepository.Save(member);
            return true;
        }

        public async Task<bool> UpdateMobileAsync(long memberId, string mobile, CancellationToken ct = default)
        {
            var member = await _memberRepository.GetAsync(x => x.Id == memberId);
            if (member == null)
                return false;

            member.UpdateMobile(mobile);
            await _memberRepository.Save(member);
            return true;
        }

        public async Task<bool> UpdateEmailAsync(long memberId, string newEmail, CancellationToken ct = default)
        {
            var member = await _memberRepository.GetAsync(x => x.Id == memberId);
            if (member == null)
                return false;

            member.UpdateEmail(newEmail);

            var login = await FindLoginAsync(member.LoginID, ct);
            if (login != null)
            {
                login.Email = newEmail;
                await _userLoginRepository.Save(login);
            }

            await _memberRepository.Save(member);
            return true;
        }

        public async Task<bool> IsEmailInUseAsync(string normalizedEmail, long? excludeMemberId = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(normalizedEmail))
                return false;

            var email = normalizedEmail.Trim().ToLower();

            var loginQuery = _userLoginRepository.TableNoTracking
                .Where(x => x.Email != null && x.Email.ToLower() == email);

            var memberQuery = _memberRepository.TableNoTracking
                .Where(x => x.EmailID != null && x.EmailID.ToLower() == email);

            if (excludeMemberId.HasValue)
            {
                var excludedMember = await _memberRepository.TableNoTracking
                    .FirstOrDefaultAsync(x => x.Id == excludeMemberId.Value, ct);

                if (excludedMember != null)
                {
                    var excludedLoginId = (excludedMember.LoginID ?? "").ToLower();
                    loginQuery = loginQuery.Where(x => x.UserName.ToLower() != excludedLoginId);
                    memberQuery = memberQuery.Where(x => x.Id != excludedMember.Id);
                }
            }

            return await loginQuery.AnyAsync(ct) || await memberQuery.AnyAsync(ct);
        }

        private Task<UserLogin> FindLoginAsync(string loginId, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(loginId))
                return Task.FromResult<UserLogin>(null);

            var normalized = loginId.Trim().ToLower();
            return _userLoginRepository.TableNoTracking
                .FirstOrDefaultAsync(x => x.UserName.ToLower() == normalized, ct);
        }

        private static MemberIdentity Map(Member member, UserLogin login)
        {
            return new MemberIdentity
            {
                MemberId = member.Id,
                LoginId = member.LoginID,
                MemberGraphId = member.MemberGraphId.ToString(),
                MemberNumber = $"MBR-{(member.RegNo ?? member.Id):D6}",
                FullName = $"{member.FName} {member.LName}".Trim(),
                Gender = MapGender(member.Gender),
                Email = login?.Email ?? member.EmailID,
                Mobile = member.Mobile,
                EmailVerified = login?.IsActive == true,
                MemberStatus = login?.IsActive == true ? "Active" : "Inactive",
                MemberSince = member.RegDate ?? member.UpdateDate
            };
        }

        private static string MapGender(int? gender)
        {
            return gender switch
            {
                1 => "Male",
                2 => "Female",
                3 => "Other",
                _ => null
            };
        }
    }
}
