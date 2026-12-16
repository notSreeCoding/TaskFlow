using FluentValidation;
using TaskFlow.BLL.DTOs.Common;

namespace TaskFlow.BLL.Validators
{
    public abstract class PaginationValidator<T>
        : AbstractValidator<T>
        where T : PaginationRequest
    {
        protected PaginationValidator()
        {
            RuleFor(x => x.PageNumber)
                .InclusiveBetween(1, 1_000_000);

            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100);
        }
    }
}
