using FluentValidation;
using TaskFlow.BLL.DTOs;

namespace TaskFlow.BLL.Validators
{
    public class TaskQueryRequestValidator
        : PaginationValidator<TaskQueryRequest>
    {
        public TaskQueryRequestValidator()
        {
            RuleFor(x => x.Search)
                .MaximumLength(100);
        }
    }
}
