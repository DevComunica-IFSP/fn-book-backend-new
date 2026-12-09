using FnBook.Infrastructure;

namespace FnBook.DataMigration;

internal sealed record MigrationOptions(
    string Source,
    string TargetProvider,
    string? TargetConnectionString,
    bool Overwrite,
    bool DryRun)
{
    public static MigrationOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i];

            if (!argument.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Argumento inválido: '{argument}'. Use a forma --nome valor.");
            }

            var key = argument[2..];

            if (key is "overwrite" or "dry-run")
            {
                values[key] = "true";
                continue;
            }

            if (i + 1 >= args.Length)
            {
                throw new ArgumentException($"O argumento '--{key}' exige um valor.");
            }

            values[key] = args[++i];
        }

        var source = values.GetValueOrDefault("source")
            ?? throw new ArgumentException(
                "Informe o arquivo SQLite de origem com --source <caminho.db>.");

        var dryRun = values.ContainsKey("dry-run");
        var overwrite = values.ContainsKey("overwrite");

        if (dryRun && overwrite)
        {
            throw new ArgumentException("Use --dry-run ou --overwrite, não os dois juntos.");
        }

        var targetProvider = values.GetValueOrDefault("target-provider")
            ?? Environment.GetEnvironmentVariable("Database__Provider")
            ?? DatabaseProviders.SqlServer;

        var targetConnectionString = values.GetValueOrDefault("target-connection")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (!dryRun && string.IsNullOrWhiteSpace(targetConnectionString))
        {
            throw new ArgumentException(
                "A connection string do destino não foi informada. Defina a variável de ambiente " +
                "'ConnectionStrings__DefaultConnection' (recomendado) ou use --target-connection.");
        }

        return new MigrationOptions(
            Path.GetFullPath(source),
            targetProvider,
            targetConnectionString,
            overwrite,
            dryRun);
    }
}
