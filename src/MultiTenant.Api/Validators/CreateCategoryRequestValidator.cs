using FluentValidation;
using MultiTenant.Api.Requests;

namespace MultiTenant.Api.Validators
{
    public class CreateCategoryRequestValidator
        : AbstractValidator<CreateCategoryRequest>
    {
        public CreateCategoryRequestValidator()
        {
            RuleFor(c => c.Name)
                .NotEmpty()
                .MaximumLength(100);
        }
    }
}
