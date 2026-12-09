namespace Binsera.Core.Routes.Contracts
{
    public interface IRouteNumberGenerator
    {
        Task<string> NextAsync(CancellationToken ct = default);
    }
}
