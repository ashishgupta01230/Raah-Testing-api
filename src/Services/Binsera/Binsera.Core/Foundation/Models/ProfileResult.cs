namespace Binsera.Core.Foundation.Models
{
    public class ProfileResult<T>
    {
        private ProfileResult()
        {
        }

        public bool Success { get; private set; }
        public T Data { get; private set; }
        public string ErrorCode { get; private set; }
        public string Message { get; private set; }
        public int StatusCode { get; private set; }
        public object Details { get; private set; }

        public static ProfileResult<T> Ok(T data, int statusCode = 200)
        {
            return new ProfileResult<T>
            {
                Success = true,
                Data = data,
                StatusCode = statusCode
            };
        }

        public static ProfileResult<T> Fail(int statusCode, string errorCode, string message, object details = null)
        {
            return new ProfileResult<T>
            {
                Success = false,
                StatusCode = statusCode,
                ErrorCode = errorCode,
                Message = message,
                Details = details
            };
        }
    }
}
