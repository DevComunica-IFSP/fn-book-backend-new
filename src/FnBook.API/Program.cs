using FnBook.API.Authentication;
using FnBook.API.Errors;
using FnBook.Infrastructure;
using FnBook.Infrastructure.Data;
using FnBook.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>())
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var corsOrigins = builder.Configuration
    .GetSection("Cors:Origins")
    .Get<string[]>() ?? [];

if (corsOrigins.Length == 0 ||
    corsOrigins.Any(string.IsNullOrWhiteSpace))
{
    throw new InvalidOperationException(
        "At least one allowed CORS origin must be configured.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(corsOrigins)
            .WithMethods(
                "GET",
                "POST",
                "PUT",
                "PATCH",
                "DELETE")
            .WithHeaders(
                "Authorization",
                "Content-Type")
            .SetPreflightMaxAge(TimeSpan.FromMinutes(10));
    });
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddFnBookAuthentication(builder.Configuration);

var app = builder.Build();

{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    var adminEmails = builder.Configuration.GetSection(AdminBootstrapper.SectionName).Get<string[]>() ?? [];
    var promoted = await AdminBootstrapper.PromoteConfiguredAdminsAsync(db, adminEmails);
    if (promoted > 0)
        app.Logger.LogInformation("{Count} conta(s) promovida(s) a admin a partir de {Section}.", promoted, AdminBootstrapper.SectionName);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
