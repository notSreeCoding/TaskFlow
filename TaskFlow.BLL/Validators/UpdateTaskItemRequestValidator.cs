using FluentValidation;
using TaskFlow.BLL.DTOs;

namespace TaskFlow.BLL.Validators
{
	public class UpdateTaskItemRequestValidator : AbstractValidator<UpdateTaskItemRequest>
	{
		public UpdateTaskItemRequestValidator()
		{
			RuleFor(x => x.Title)
				.NotEmpty()
				.WithMessage("Title is required.")
				.MaximumLength(200)
				.WithMessage("Title cannot exceed 200 characters.");

			RuleFor(x => x.Description)
				.MaximumLength(2000)
				.WithMessage("Description cannot exceed 2000 characters.")
				.When(x => !string.IsNullOrEmpty(x.Description));
		}
	}
}
