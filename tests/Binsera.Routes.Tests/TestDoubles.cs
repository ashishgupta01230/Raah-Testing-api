#nullable disable
using System.Linq.Expressions;
using Binsera.Application.Routes.Services;
using Binsera.Core.Audit.Contracts;
using Binsera.Core.Audit.Enums;
using Binsera.Core.Cities.Contracts;
using Binsera.Core.Foundation.Contracts;
using Binsera.Core.Foundation.Models;
using Binsera.Core.Members.Contracts.Gateways;
using Binsera.Core.Members.Domain.Raah;
using Binsera.Core.Members.Enums;
using Binsera.Core.Routes.Contracts;
using Binsera.Core.Routes.Contracts.Gateways;
using Binsera.Core.Routes.Domain.Raah;
using HautSphere.BuildingBlocks.Domain;
using HautSphere.BuildingBlocks.Domain.Models;
using HautSphere.BuildingBlocks.Persistence.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace Binsera.Routes.Tests;

internal sealed class FakeRepository<T> : IRepository<T> where T : DomainBase
{
    private long _nextId = 1;

    public List<T> Items { get; } = new();

    public DbSet<T> DbSet => null;

    public T Get(long id) => Items.FirstOrDefault(x => x.Id == id);

    public Task<T> GetAsync(Expression<Func<T, bool>> expression)
        => Task.FromResult(Items.AsQueryable().FirstOrDefault(expression));

    public Task<T> GetFristOrDefault(Expression<Func<T, bool>> expression)
        => Task.FromResult(Items.AsQueryable().FirstOrDefault(expression));

    public Task Save(T domain)
    {
        if (domain.Id <= 0)
            domain.Id = _nextId++;

        if (!Items.Contains(domain))
            Items.Add(domain);

        return Task.CompletedTask;
    }

    public Task SaveAll(IEnumerable<T> entities)
    {
        foreach (var entity in entities)
            Save(entity).GetAwaiter().GetResult();

        return Task.CompletedTask;
    }

    public Task Delete(T domain)
    {
        Items.Remove(domain);
        return Task.CompletedTask;
    }

    public Task DeleteAll(IEnumerable<T> entities)
    {
        foreach (var entity in entities.ToList())
            Items.Remove(entity);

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

    public FakeRepository<T> Register<T>() where T : DomainBase
    {
        var repository = new FakeRepository<T>();
        _repositories[typeof(T)] = repository;
        return repository;
    }

    public IRepository<T> Repository<T>() where T : DomainBase
        => (IRepository<T>)_repositories[typeof(T)];

    public Task StartTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task CommitAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class FakeMemberStatusService : IMemberStatusService
{
    public string Status { get; set; } = "Active";

    public Task<string> GetStatusAsync(long memberId, CancellationToken ct = default)
        => Task.FromResult(Status);

    public Task SetInactiveAsync(long memberId, CancellationToken ct = default)
    {
        Status = "Inactive";
        return Task.CompletedTask;
    }
}

internal sealed class FakeIdentityService : IMemberIdentityService
{
    public MemberIdentity Identity { get; } = new() { MemberId = 1, FullName = "Test Member", EmailVerified = true };

    public Task<MemberIdentity> GetAsync(long memberId, CancellationToken ct = default) => Task.FromResult(Identity);
    public Task<MemberIdentity> GetByLoginIdAsync(string loginId, CancellationToken ct = default) => Task.FromResult(Identity);
    public Task<MemberIdentity> GetByGraphIdAsync(string graphId, CancellationToken ct = default) => Task.FromResult(Identity);
    public Task<bool> UpdateNameAsync(long memberId, string fullName, CancellationToken ct = default) => Task.FromResult(true);
    public Task<bool> UpdateMobileAsync(long memberId, string mobile, CancellationToken ct = default) => Task.FromResult(true);
    public Task<bool> UpdateEmailAsync(long memberId, string newEmail, CancellationToken ct = default) => Task.FromResult(true);
    public Task<bool> IsEmailInUseAsync(string normalizedEmail, long? excludeMemberId = null, CancellationToken ct = default) => Task.FromResult(false);
}

internal sealed class FakeMemberProfileGateway : IMemberProfileGateway
{
    public MemberRoleAndVehicle Value { get; set; } = new()
    {
        JourneyRole = JourneyRole.Raahi,
        VehicleType = VehicleType.Bike
    };

    public Task<MemberRoleAndVehicle> GetRoleAndVehicleAsync(long memberId, CancellationToken ct = default)
        => Task.FromResult(Value);
}

internal sealed class FakeCityDirectory : ICityDirectory
{
    private readonly Dictionary<int, string> _cities = new()
    {
        [1] = "Delhi",
        [2] = "Agra"
    };

    public Task<IReadOnlyList<CityInfo>> GetActiveCitiesAsync(string search = null, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<CityInfo>>(_cities
            .Where(x => string.IsNullOrWhiteSpace(search) || x.Value.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Select(x => new CityInfo { Id = x.Key, Name = x.Value })
            .ToList());

    public Task<bool> IsActiveCityAsync(int cityId, CancellationToken ct = default)
        => Task.FromResult(_cities.ContainsKey(cityId));

    public Task<CityInfo> GetCityAsync(int cityId, CancellationToken ct = default)
        => Task.FromResult(_cities.TryGetValue(cityId, out var name) ? new CityInfo { Id = cityId, Name = name } : null);
}

internal sealed class FakeCityRequestService : ICityRequestService
{
    public Task<CityRequestResult> SubmitAsync(long memberId, string cityName, CancellationToken ct = default)
        => Task.FromResult(CityRequestResult.Ok());
}

internal sealed class FakeAppConfigReader : IAppConfigReader
{
    private readonly Dictionary<string, string> _values = new()
    {
        ["CFG-2"] = "5",
        ["CFG-3"] = "2",
        ["CFG-18"] = "Mon,Tue,Wed,Thu,Fri,Sat,Sun",
        ["CFG-19"] = "0",
        ["CFG-21"] = "Bike,Car",
        ["CFG-22"] = "70"
    };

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

internal sealed class FakeRouteNumberGenerator : IRouteNumberGenerator
{
    public Task<string> NextAsync(CancellationToken ct = default) => Task.FromResult("RTE-000001");
}

internal sealed class FakeMatchingEngineGateway : IMatchingEngineGateway
{
    public bool Called { get; private set; }

    public Task<bool> RecalculateAsync(long memberId, long routeId, CancellationToken ct = default)
    {
        Called = true;
        return Task.FromResult(true);
    }
}

internal sealed class FakeLeadWithdrawalGateway : ILeadWithdrawalGateway
{
    public Task<int> WithdrawAllForRouteAsync(long routeId, CancellationToken ct = default) => Task.FromResult(0);
    public Task<int> WithdrawNoLongerMatchingAsync(long routeId, long routeVersionId, CancellationToken ct = default) => Task.FromResult(0);
    public Task<int> WithdrawReturnOnlyLeadsAsync(long routeId, long routeVersionId, CancellationToken ct = default) => Task.FromResult(0);
}

internal sealed class FakePendingRequestGateway : IPendingRequestGateway
{
    public Task<int> CountActiveRequestsAsync(long memberId, CancellationToken ct = default) => Task.FromResult(0);
    public Task<int> WithdrawPendingAsync(long memberId, CancellationToken ct = default) => Task.FromResult(0);
}

internal sealed class RouteServiceFixture
{
    public FakeUnitOfWork UnitOfWork { get; } = new();
    public FakeMemberStatusService MemberStatus { get; } = new();
    public FakeIdentityService Identity { get; } = new();
    public FakeMemberProfileGateway Profile { get; } = new();
    public FakeCityDirectory Cities { get; } = new();
    public FakeCityRequestService CityRequests { get; } = new();
    public FakeAppConfigReader Config { get; } = new();
    public FakeAuditService Audit { get; } = new();
    public FakeRouteNumberGenerator Numbers { get; } = new();
    public FakeMatchingEngineGateway Matching { get; } = new();
    public FakeLeadWithdrawalGateway Leads { get; } = new();
    public FakePendingRequestGateway PendingRequests { get; } = new();

    public RouteServiceFixture()
    {
        UnitOfWork.Register<Route>();
        UnitOfWork.Register<RouteVersion>();
        UnitOfWork.Register<RouteLeg>();
        UnitOfWork.Register<RoutePoint>();
        UnitOfWork.Register<RouteLegDay>();
        UnitOfWork.Register<MemberProfile>();
    }

    public RouteService CreateService()
        => new(
            UnitOfWork,
            MemberStatus,
            Identity,
            Profile,
            Cities,
            CityRequests,
            Config,
            Audit,
            Numbers,
            new PointMatchService(),
            Matching,
            Leads,
            PendingRequests);
}

internal sealed class TestAsyncQueryProvider<TEntity> : IAsyncQueryProvider
{
    private readonly IQueryProvider _inner;

    public TestAsyncQueryProvider(IQueryProvider inner) => _inner = inner;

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

    public TestAsyncEnumerator(IEnumerator<T> inner) => _inner = inner;

    public T Current => _inner.Current;

    public ValueTask<bool> MoveNextAsync() => new(_inner.MoveNext());

    public ValueTask DisposeAsync()
    {
        _inner.Dispose();
        return ValueTask.CompletedTask;
    }
}
