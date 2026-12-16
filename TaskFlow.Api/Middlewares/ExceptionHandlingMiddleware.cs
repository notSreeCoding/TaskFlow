using TaskFlow.Api.Common;

namespace TaskFlow.Api.Middlewares
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
				_logger.LogError(ex, "An unhandled exception occurred while processing {Method} {Path}",
					context.Request.Method,
					context.Request.Path);


				if (context.Response.HasStarted)
				{
					throw;
				}

				context.Response.Clear();
				context.Response.StatusCode = StatusCodes.Status500InternalServerError;


				var response = ApiResponse<object?>.Fail("An unexpected error occurred.");
				await context.Response.WriteAsJsonAsync(response);
			}


		}
    }
}
