using System.ComponentModel.DataAnnotations;
using FnBook.Application.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FnBook.API.Errors;

/// <summary>
/// Converte as exceções de regra de negócio em respostas HTTP, no mesmo formato
/// <c>{ "error": "..." }</c> em toda a API, sem try/catch repetido nos controllers.
/// </summary>
public sealed class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            ValidationException or ArgumentException => StatusCodes.Status400BadRequest,
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            ForbiddenAccessException => StatusCodes.Status403Forbidden,
            _ => (int?)null
        };

        if (status is null)
            return;

        context.Result = new ObjectResult(new { error = context.Exception.Message }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
