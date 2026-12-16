using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TaskFlow.Api.Common;

namespace TaskFlow.Api.Filters
{
    public class ValidationFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var failures = new List<ValidationFailure>();

            foreach (var argument in context.ActionArguments.Values) 
            {
                if (argument == null) continue;
                var validatorType = typeof(IValidator<>)
                    .MakeGenericType(argument.GetType());

                var validator = context.HttpContext.RequestServices
                    .GetService(validatorType) as IValidator;

                if (validator is null) continue;

                var validationContext = new ValidationContext<object>(argument);

                var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

                failures.AddRange(result.Errors);
            }

            if (failures.Count > 0)
            {
                var errors = failures
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => x.ErrorMessage)
                              .Distinct()
                              .ToArray()
                    );

                context.Result = new BadRequestObjectResult(
                    ApiResponse<object?>.Fail(
                        "Validation failed.", errors
                    )
                );
                return;
            }
            await next();
        }
    }
}
