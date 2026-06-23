using FluentValidation;

namespace SimpleDMS.Application.Features.Auth.Login;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(command => command.Password)
            .NotEmpty()
            .MaximumLength(128);
    }
}
