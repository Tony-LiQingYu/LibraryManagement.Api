using FluentValidation;
using LibraryManagement.Api.DTOs.Members;

namespace LibraryManagement.Api.Validators.Members;

public class UpdateMemberDtoValidator : AbstractValidator<UpdateMemberDto>
{
    public UpdateMemberDtoValidator()
    {
        RuleFor(m => m.FirstName)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(m => m.LastName)
            .NotEmpty()
            .MaximumLength(50);
    }
}
