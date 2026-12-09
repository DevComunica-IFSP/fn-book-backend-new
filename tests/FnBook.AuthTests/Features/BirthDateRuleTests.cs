using System.ComponentModel.DataAnnotations;
using FnBook.Application.DTOs;

namespace FnBook.AuthTests.Features;

[Trait("Area", "Funcionalidades")]
public class BirthDateRuleTests
{
    private static bool IsValid(DateOnly? birthDate)
    {
        var dto = new UpdateUserDto { Name = "Nome", Email = "nome@fnbook.test", BirthDate = birthDate };
        return Validator.TryValidateObject(dto, new ValidationContext(dto), [], validateAllProperties: true);
    }

    public static TheoryData<DateOnly?, bool> Dates => new()
    {
        { null, true },
        { new DateOnly(1900, 1, 1), true },
        { DateOnly.FromDateTime(DateTime.UtcNow), true },
        { new DateOnly(1899, 12, 31), false },
        { DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1), false }
    };

    [Theory]
    [MemberData(nameof(Dates))]
    public void Data_de_nascimento_vai_de_1900_ate_hoje(DateOnly? birthDate, bool valid) =>
        Assert.Equal(valid, IsValid(birthDate));
}
