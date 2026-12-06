using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.Validation;

/// <summary>
/// Política para senhas novas: obrigatória, sem ser só espaços, de 8 a 128 caracteres.
/// O login não aplica esta política, apenas exige a senha, para não revelar a regra
/// e para que contas antigas continuem entrando.
/// </summary>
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
