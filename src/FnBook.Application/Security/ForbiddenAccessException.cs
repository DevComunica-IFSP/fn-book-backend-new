namespace FnBook.Application.Security;

public sealed class ForbiddenAccessException(string message = "Você não tem permissão para acessar este recurso.")
    : Exception(message);
