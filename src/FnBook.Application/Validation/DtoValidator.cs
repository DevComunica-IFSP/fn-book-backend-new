using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.Validation;

public static class DtoValidator
{
    public static void Validate(object dto) =>
        Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
}
