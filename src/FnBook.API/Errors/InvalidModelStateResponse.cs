using Microsoft.AspNetCore.Mvc;

namespace FnBook.API.Errors;

public static class InvalidModelStateResponse
{
    public static IActionResult Create(ActionContext context)
    {
        var messages = context.ModelState.Values
            .SelectMany(entry => entry.Errors)
            .Select(error => error.ErrorMessage)
            .Where(message => message.Length > 0)
            .Distinct()
            .ToList();

        return new BadRequestObjectResult(new
        {
            error = messages.Count > 0 ? string.Join(" ", messages) : "Requisição inválida."
        });
    }
}
