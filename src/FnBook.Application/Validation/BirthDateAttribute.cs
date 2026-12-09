using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class BirthDateAttribute : ValidationAttribute
{
    private static readonly DateOnly Earliest = new(1900, 1, 1);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value is not DateOnly date || (date >= Earliest && date <= DateOnly.FromDateTime(DateTime.UtcNow))
            ? ValidationResult.Success
            : new ValidationResult(
                "A data de nascimento deve estar entre 01/01/1900 e hoje.",
                validationContext.MemberName is null ? null : [validationContext.MemberName]);
}
