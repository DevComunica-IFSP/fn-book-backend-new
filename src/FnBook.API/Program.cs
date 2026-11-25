using FnBook.Infrastructure;
using FnBook.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

// Atalho para rodar contra o Azure SQL Database:
//   dotnet run --project src/FnBook.API/FnBook.API.csproj -prod
// Sem o parâmetro, roda em Development com o SQLite local.
const string productionFlag = "-prod";
var useProduction = args.Any(argument =>
    string.Equals(argument, productionFlag, StringComparison.OrdinalIgnoreCase) ||
    string.Equals(argument, "--prod", StringComparison.OrdinalIgnoreCase));

var applicationArgs = args;

if (useProduction)
{
    // Precisa ser definido antes de CreateBuilder, que lê a variável ao criar o host.
    // Sobrescreve o ASPNETCORE_ENVIRONMENT=Development do launchSettings.json.
    Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
    applicationArgs = args
        .Where(argument =>
            !string.Equals(argument, productionFlag, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(argument, "--prod", StringComparison.OrdinalIgnoreCase))
        .ToArray();
}

var builder = WebApplication.CreateBuilder(applicationArgs);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
