namespace Binsera.Core.Cities.Contracts
{
    public class CityInfo
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public interface ICityDirectory
    {
        Task<IReadOnlyList<CityInfo>> GetActiveCitiesAsync(string search = null, CancellationToken ct = default);
        Task<bool> IsActiveCityAsync(int cityId, CancellationToken ct = default);
        Task<CityInfo> GetCityAsync(int cityId, CancellationToken ct = default);
    }

    public class CityRequestResult
    {
        public bool Success { get; private set; }
        public string ErrorCode { get; private set; }
        public string Message { get; private set; }

        public static CityRequestResult Ok() => new() { Success = true };
        public static CityRequestResult Fail(string errorCode, string message)
            => new() { Success = false, ErrorCode = errorCode, Message = message };
    }

    public interface ICityRequestService
    {
        Task<CityRequestResult> SubmitAsync(long memberId, string cityName, CancellationToken ct = default);
    }
}
