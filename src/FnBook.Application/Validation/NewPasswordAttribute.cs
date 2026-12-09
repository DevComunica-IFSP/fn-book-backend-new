using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NewPasswordAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var password = value as string;
        var members = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };

        if (string.IsNullOrWhiteSpace(password))
            return new ValidationResult("A senha é obrigatória.", members);

        if (password.Length is < UserRules.PasswordMinLength or > UserRules.PasswordMaxLength)
            return new ValidationResult(
                $"A senha deve ter entre {UserRules.PasswordMinLength} e {UserRules.PasswordMaxLength} caracteres.",
                members);

        return ValidationResult.Success;
    }
}
