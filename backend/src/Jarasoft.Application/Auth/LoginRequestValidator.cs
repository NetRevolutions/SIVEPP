using FluentValidation;

namespace Jarasoft.Application.Auth;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().WithMessage("El correo es obligatorio.")
            .EmailAddress().WithMessage("El correo no tiene un formato válido.");
        RuleFor(r => r.Password).NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}
