using Binsera.Core.Auth.Domain;
using Binsera.Core.Matching.Contracts.Gateways;
using Binsera.Core.Members.Domain;
using HautSphere.BuildingBlocks.Application.Attributes;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Binsera.Application.Matching.Services.Gateways
{
    [AutoRegister(includeInterfaces: true)]
    public class MemberStatusReader(IUnitOfWork unitOfWork) : IMemberStatusReader
    {
        private readonly IRepository<Member> _memberRepository = unitOfWork.Repository<Member>();
        private readonly IRepository<UserLogin> _loginRepository = unitOfWork.Repository<UserLogin>();

        public async Task<IReadOnlyDictionary<long, string>> GetStatusesAsync(
            IEnumerable<long> memberIds,
            CancellationToken ct = default)
        {
            var ids = memberIds.Distinct().ToList();
            if (ids.Count == 0)
                return new Dictionary<long, string>();

            var members = await _memberRepository.TableNoTracking
                .Where(x => ids.Contains(x.Id))
                .Select(x => new { x.Id, x.LoginID })
                .ToListAsync(ct);

            var logins = await _loginRepository.TableNoTracking
                .Select(x => new { x.UserName, x.IsActive })
                .ToListAsync(ct);

            var lookup = logins
                .GroupBy(x => x.UserName.Trim().ToLowerInvariant())
                .ToDictionary(x => x.Key, x => x.First().IsActive);

            var result = new Dictionary<long, string>();
            foreach (var member in members)
            {
                var key = member.LoginID?.Trim().ToLowerInvariant();
                var active = key != null && lookup.TryGetValue(key, out var isActive) && isActive;
                result[member.Id] = active ? "Active" : "Inactive";
            }

            foreach (var id in ids.Where(x => !result.ContainsKey(x)))
                result[id] = "Inactive";

            return result;
        }
    }
}
