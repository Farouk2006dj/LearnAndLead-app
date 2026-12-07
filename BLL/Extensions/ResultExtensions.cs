using LearnAndLeadBackend.BLL.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace LearnAndLeadBackend.BLL.Extensions
{
    public static class ResultExtensions
    {
        private static ActionResult _MapError(Error error, ControllerBase controller)
        {
            var statusCode = error.Type switch
            {
                ErrorType.Validation => 400,
                ErrorType.Unauthorized => 401,
                ErrorType.Forbidden => 403,
                ErrorType.NotFound => 404,
                ErrorType.Conflict => 409,
                _ => 500
            };

            return controller.StatusCode(statusCode, error);
        }
        public static ActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller)
        {
            if (result.Success)
                return controller.Ok(result);

            return _MapError(result.Error!, controller);
        }
        public static ActionResult ToActionResult(this Result result, ControllerBase controller)
        {
            if (result.Success)
                return controller.NoContent();

            return _MapError(result.Error!, controller);
        }
    }

}
