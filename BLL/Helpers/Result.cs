using Microsoft.Identity.Client;

namespace LearnAndLeadBackend.BLL.Helpers
{
    public enum ErrorType
    {
        Validation,  // 400
        Unauthorized, // 401
        Forbidden,   // 403
        NotFound,    // 404
        Conflict     // 409
    }

    public record Error(ErrorType Type, string Message);

    public class Result
    {
        public bool Success { get; }
        public Error? Error { get; }

        protected Result(bool isSuccess, Error? error)
        {
            Success = isSuccess;
            Error = error;
        }

        public static Result Ok() => new(true, null);
        public static Result Fail(Error error) => new(false, error);
    }


    public class Result<T> : Result
    {
        public T? Data { get; }

        private Result(T value) : base(true, null) => Data = value;
        private Result(Error error) : base(false, error) { }

        public static Result<T> Ok(T value) => new(value);
        public static new Result<T> Fail(Error error) => new(error);
    }
}
