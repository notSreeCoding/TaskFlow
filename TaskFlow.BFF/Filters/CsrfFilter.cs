using Microsoft.AspNetCore.Antiforgery;

namespace TaskFlow.BFF.Filters
{
    public class CsrfFilter : IEndpointFilter
    {
        private readonly IAntiforgery _antiforgery;

        public CsrfFilter(IAntiforgery antiforgery)
        {
            _antiforgery = antiforgery;
        }

        public async ValueTask<object?> InvokeAsync(
            EndpointFilterInvocationContext context,
            EndpointFilterDelegate next)
        {
            var httpContext = context.HttpContext;
            var method = httpContext.Request.Method;

            if (HttpMethods.IsGet(method)
                || HttpMethods.IsHead(method)
                || HttpMethods.IsOptions(method))
            {
                return await next(context);
            }

            if (!httpContext.Request.Headers.TryGetValue(
                    "X-CSRF-TOKEN", out var token)
                || token.Count != 1
                || string.IsNullOrWhiteSpace(token[0])
                || !await _antiforgery.IsRequestValidAsync(httpContext))
            {
                return Results.BadRequest(new
                {
                    message = "Invalid CSRF token."
                });
            }

            return await next(context);
        }
    }
}
