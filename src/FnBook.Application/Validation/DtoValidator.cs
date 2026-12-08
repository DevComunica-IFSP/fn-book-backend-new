using System.ComponentModel.DataAnnotations;

namespace FnBook.Application.Validation;

/// <summary>
/// Aplica as DataAnnotations dos DTOs também na camada de aplicação, para que as regras
/// valham igual quando o serviço é chamado sem passar pelo pipeline HTTP.
/// </summary>
public static class DtoValidator
{
    public static void Validate(object dto) =>
        Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);
}
