using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class UserEmailAttribute : ValidationAttribute
{
    private static readonly EmailAddressAttribute Format = new();

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var email = (value as string)?.Trim();

        if (string.IsNullOrEmpty(email))
            return Fail(validationContext, "O e-mail é obrigatório.");

        if (email.Length > UserRules.EmailMaxLength)
            return Fail(validationContext, $"O e-mail deve ter no máximo {UserRules.EmailMaxLength} caracteres.");

        if (email.Any(char.IsWhiteSpace) || !Format.IsValid(email))
            return Fail(validationContext, "O e-mail informado não é válido.");

        return ValidationResult.Success;
    }

    private static ValidationResult Fail(ValidationContext context, string message) =>
        new(message, context.MemberName is null ? null : [context.MemberName]);
}
