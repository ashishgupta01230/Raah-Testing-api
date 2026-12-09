#nullable disable
using System.Linq.Expressions;
using Binsera.Application.Media.Contracts;
using Binsera.Core.Audit.Contracts;
using Binsera.Core.Audit.Enums;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Media.Model;
using Binsera.Core.Members.Contracts.Gateways;
using Binsera.Core.Members.Domain.Raah;
using HautSphere.BuildingBlocks.Domain;
using HautSphere.BuildingBlocks.Domain.Models;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Binsera.MemberProfileApi.Tests;

internal sealed class FakeRepository<T> : IRepository<T> where T : DomainBase
{
    public List<T> Items { get; } = new();

    public DbSet<T> DbSet => null;

    public T Get(long id) => Items.FirstOrDefault(x => x.Id == id);

    public Task<T> GetAsync(Expression<Func<T, bool>> expression)
        => Task.FromResult(Items.AsQueryable().FirstOrDefault(expression));

    public Task<T> GetFristOrDefault(Expression<Func<T, bool>> expression)
        => Task.FromResult(Items.AsQueryable().FirstOrDefault(expression));

    public Task Save(T domain)
    {
        if (!Items.Contains(domain))
            Items.Add(domain);

        return Task.CompletedTask;
    }

    public Task SaveAll(IEnumerable<T> entities)
    {
        foreach (var entity in entities)
        {
            if (!Items.Contains(entity))
                Items.Add(entity);
        }

        return Task.CompletedTask;
    }

    public Task Delete(T domain)
    {
        Items.Remove(domain);
        return Task.CompletedTask;
    }

    public IQueryable<T> Table => new TestAsyncEnumerable<T>(Items).AsQueryable();

    public IQueryable<T> TableNoTracking => new TestAsyncEnumerable<T>(Items).AsQueryable();

    public Task<TResult[]> FetchAsync<TResult>(Expression<Func<T, bool>> expression, Expression<Func<T, TResult>> selector)
        => Task.FromResult(Items.AsQueryable().Where(expression).Select(selector).ToArray());

    public Task<TResult[]> FetchAsync<TResult>(Expression<Func<T, TResult>> selector)
        => Task.FromResult(Items.AsQueryable().Select(selector).ToArray());

    public Task<TResult> GetFirstOrDefaultAsync<TResult>(Expression<Func<T, bool>> expression, Expression<Func<T, TResult>> selector)
        => Task.FromResult(Items.AsQueryable().Where(expression).Select(selector).FirstOrDefault());

    public Task<bool> IsAlreadyExists(Expression<Func<T, bool>> expression)
        => Task.FromResult(Items.AsQueryable().Any(expression));

    public Task<IEnumerable<T>> AddRangeAsyn(IList<T> entities) => throw new NotSupportedException();
    public Task BulkDeleteAsync(IList<T> entities) => throw new NotSupportedException();
    public Task<int> DeleteRangeAsyn(IEnumerable<T> entitys) => throw new NotSupportedException();
    public Task Delete(Expression<Func<T, bool>> expression) => throw new NotSupportedException();
    public Task DeleteAll(IEnumerable<T> entities) => throw new NotSupportedException();
    public IQueryable<T> IncludeMultiple(params Expression<Func<T, object>>[] includes) => throw new NotSupportedException();
    public void UpdateAllNoCascade(IEnumerable<T> entities) => throw new NotSupportedException();
    public void InsertAllNoCascade(IEnumerable<T> entities) => throw new NotSupportedException();
    public Task<int> ExecuteStoreProcedure(string procName, params string[] parms) => throw new NotSupportedException();
    public Task<int> ExecuteStoreProcedure(string procName) => throw new NotSupportedException();
    public Task<IEnumerable<T>> BulkInsertOrUpdateAsync(IList<T> entities) => throw new NotSupportedException();

    public Task<IPagedList<TResult>> GetPagedListAsync<TResult>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TResult>> selector,
        string orderBy = null,
        int pageIndex = 1,
        int pageSize = 20) where TResult : class
        => throw new NotSupportedException();
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = new();

    public FakeRepository<T> Register<T>(FakeRepository<T> repository) where T : DomainBase
    {
        _repositories[typeof(T)] = repository;
        return repository;
    }

    public IRepository<T> Repository<T>() where T : DomainBase
        => (IRepository<T>)_repositories[typeof(T)];

    public Task StartTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task CommitAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class FakeMemberIdentityService(MemberIdentity identity) : IMemberIdentityService
{
    public MemberIdentity Identity { get; } = identity;
    public bool EmailInUse { get; set; }

    public Task<MemberIdentity> GetAsync(long memberId, CancellationToken ct = default) => Task.FromResult(Identity);

    public Task<MemberIdentity> GetByLoginIdAsync(string loginId, CancellationToken ct = default) => Task.FromResult(Identity);

    public Task<MemberIdentity> GetByGraphIdAsync(string graphId, CancellationToken ct = default) => Task.FromResult(Identity);

    public Task<bool> UpdateNameAsync(long memberId, string fullName, CancellationToken ct = default)
    {
        Identity.FullName = fullName;
        return Task.FromResult(true);
    }

    public Task<bool> UpdateMobileAsync(long memberId, string mobile, CancellationToken ct = default)
    {
        Identity.Mobile = mobile;
        return Task.FromResult(true);
    }

    public Task<bool> UpdateEmailAsync(long memberId, string newEmail, CancellationToken ct = default)
    {
        Identity.Email = newEmail;
        return Task.FromResult(true);
    }

    public Task<bool> IsEmailInUseAsync(string normalizedEmail, long? excludeMemberId = null, CancellationToken ct = default)
        => Task.FromResult(EmailInUse);
}

internal sealed class FakeMemberStatusService : IMemberStatusService
{
    public bool Deactivated { get; private set; }

    public Task<string> GetStatusAsync(long memberId, CancellationToken ct = default)
        => Task.FromResult(Deactivated ? "Inactive" : "Active");

    public Task SetInactiveAsync(long memberId, CancellationToken ct = default)
    {
        Deactivated = true;
        return Task.CompletedTask;
    }
}

internal sealed class FakeSessionRevoker : ISessionRevoker
{
    public bool Revoked { get; private set; }

    public Task RevokeAllAsync(long memberId, CancellationToken ct = default)
    {
        Revoked = true;
        return Task.CompletedTask;
    }
}

internal sealed class FakeAppConfigReader : IAppConfigReader
{
    private readonly Dictionary<string, string> _values = new()
    {
        ["CFG-11"] = "24",
        ["CFG-21"] = "Bike,Car",
        ["CFG-23"] = "60",
        ["CFG-24"] = "5",
        ["CFG-28"] = "3"
    };

    public FakeAppConfigReader Set(string key, string value)
    {
        _values[key] = value;
        return this;
    }

    public string GetString(string key, string defaultValue)
        => _values.TryGetValue(key, out var value) ? value : defaultValue;

    public int GetInt(string key, int defaultValue)
        => _values.TryGetValue(key, out var value) && int.TryParse(value, out var parsed) ? parsed : defaultValue;

    public decimal GetDecimal(string key, decimal defaultValue)
        => _values.TryGetValue(key, out var value) && decimal.TryParse(value, out var parsed) ? parsed : defaultValue;

    public IReadOnlyList<string> GetStringList(string key, params string[] defaults)
        => _values.TryGetValue(key, out var value)
            ? value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : defaults;
}

internal sealed class FakeAuditService : IAuditService
{
    public List<AuditEventType> Events { get; } = new();

    public Task LogAsync(AuditEventType eventType, string description, long? relatedEntityId,
        string entityType, long performedBy, string performedByName = null, string metadata = null)
    {
        Events.Add(eventType);
        return Task.CompletedTask;
    }
}

internal sealed class FakeActiveRouteGateway : IActiveRouteGateway
{
    public ActiveRouteSummary Summary { get; set; }
    public bool DeactivationSucceeds { get; set; } = true;
    public bool DeactivationCalled { get; private set; }

    public Task<ActiveRouteSummary> GetActiveRouteSummaryAsync(long memberId, CancellationToken ct = default)
        => Task.FromResult(Summary);

    public Task<RouteDeactivationResult> DeactivateActiveRouteAsync(long memberId, CancellationToken ct = default)
    {
        DeactivationCalled = true;
        return Task.FromResult(new RouteDeactivationResult { Deactivated = DeactivationSucceeds });
    }
}

internal sealed class FakePendingRequestGateway : IPendingRequestGateway
{
    public Task<int> CountActiveRequestsAsync(long memberId, CancellationToken ct = default) => Task.FromResult(0);
    public Task<int> WithdrawPendingAsync(long memberId, CancellationToken ct = default) => Task.FromResult(0);
}

internal sealed class FakeConnectionGateway : IConnectionGateway
{
    public Task<int> CountActiveConnectionsAsync(long memberId, CancellationToken ct = default) => Task.FromResult(0);
    public Task<int> CloseActiveConnectionsAsync(long memberId, CancellationToken ct = default) => Task.FromResult(0);
}

internal sealed class FakeRatingSummaryGateway : IRatingSummaryGateway
{
    public RatingSummary Summary { get; set; } = new() { Average = null, Count = 0 };

    public Task<RatingSummary> GetAsync(long memberId, CancellationToken ct = default) => Task.FromResult(Summary);
}

internal sealed class FakeMediaService : IMediaService
{
    public long NextMediaId { get; set; } = 100;
    public List<MediaDto> Files { get; } = new();

    public Task<TempUploadResponse> UploadTempAsync(List<IFormFile> files, CancellationToken cancellationToken)
    {
        var dto = new MediaDto
        {
            Id = NextMediaId++,
            Url = $"/media/{NextMediaId}",
            FileName = files.FirstOrDefault()?.FileName
        };

        Files.Add(dto);

        return Task.FromResult(new TempUploadResponse
        {
            TempKey = Guid.NewGuid(),
            Files = new List<MediaDto> { dto }
        });
    }

    public Task AttachMediaAsync(AttachMediaRequest request, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<List<MediaDto>> GetEntityMediaAsync(string entityName, long entityId, CancellationToken cancellationToken) => Task.FromResult(new List<MediaDto>());
    public Task DeleteMediaAsync(long mediaId) => Task.CompletedTask;
    public Task<MediaDto> GetMediaFile(long mediaId) => Task.FromResult(Files.FirstOrDefault(x => x.Id == mediaId));
    public Task<List<MediaDto>> GetMediaFiles(List<long> mediaIds) => Task.FromResult(Files.Where(x => mediaIds.Contains(x.Id)).ToList());
    public Task AttachMediaAsync(long[] mediaIds, string entitityName, long entityId, CancellationToken cancellationToken) => Task.CompletedTask;
}

internal sealed class FakeEmailSender : IEmailSender
{
    public string VerifyUrl { get; private set; }
    public string ToEmail { get; private set; }

    public Task SendEmailChangeVerificationAsync(string toEmail, string verifyUrl, DateTime expiresAtUtc, CancellationToken ct = default)
    {
        ToEmail = toEmail;
        VerifyUrl = verifyUrl;
        return Task.CompletedTask;
    }
}

internal sealed class TestAsyncQueryProvider<TEntity> : IAsyncQueryProvider
{
    private readonly IQueryProvider _inner;

    public TestAsyncQueryProvider(IQueryProvider inner)
    {
        _inner = inner;
    }

    public IQueryable CreateQuery(Expression expression) => new TestAsyncEnumerable<TEntity>(expression);

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new TestAsyncEnumerable<TElement>(expression);

    public object Execute(Expression expression) => _inner.Execute(expression);

    public TResult Execute<TResult>(Expression expression) => _inner.Execute<TResult>(expression);

    public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
    {
        var resultType = typeof(TResult).GetGenericArguments()[0];
        var executionResult = typeof(IQueryProvider)
            .GetMethods()
            .First(m => m.Name == nameof(IQueryProvider.Execute) && m.IsGenericMethod)
            .MakeGenericMethod(resultType)
            .Invoke(_inner, new object[] { expression });

        return (TResult)typeof(Task)
            .GetMethod(nameof(Task.FromResult))
            .MakeGenericMethod(resultType)
            .Invoke(null, new[] { executionResult });
    }
}

internal sealed class TestAsyncEnumerable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
{
    public TestAsyncEnumerable(IEnumerable<T> enumerable) : base(enumerable)
    {
    }

    public TestAsyncEnumerable(Expression expression) : base(expression)
    {
    }

    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        => new TestAsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());

    IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);
}

internal sealed class TestAsyncEnumerator<T> : IAsyncEnumerator<T>
{
    private readonly IEnumerator<T> _inner;

    public TestAsyncEnumerator(IEnumerator<T> inner)
    {
        _inner = inner;
    }

    public T Current => _inner.Current;

    public ValueTask<bool> MoveNextAsync() => new(_inner.MoveNext());

    public ValueTask DisposeAsync()
    {
        _inner.Dispose();
        return ValueTask.CompletedTask;
    }
}
