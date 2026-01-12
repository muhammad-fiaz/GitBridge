using System.CommandLine;
using System.CommandLine.Invocation;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GitBridge.Cli.Commands;

/// <summary>
/// Migrate command for repository migration.
/// </summary>
public static class MigrateCommand
{
    public static Command Create(IServiceProvider services)
    {
        var sourceArg = new Argument<string>("source", "Source repository URL or path");
        var destinationArg = new Argument<string>("destination", "Destination repository URL or path");

        var mirrorOption = new Option<bool>(
            ["--mirror", "-m"],
            "Use mirror mode (includes all refs)");

        var sourceTokenOption = new Option<string?>(
            ["--source-token", "-st"],
            "Authentication token for source provider");

        var destTokenOption = new Option<string?>(
            ["--dest-token", "-dt"],
            "Authentication token for destination provider");

        var sourceProviderOption = new Option<string?>(
            ["--source-provider", "-sp"],
            "Source provider type (github, gitlab, bitbucket, codeberg, local, custom)");

        var destProviderOption = new Option<string?>(
            ["--dest-provider", "-dp"],
            "Destination provider type (github, gitlab, bitbucket, codeberg, local, custom)");

        var verboseOption = new Option<bool>(
            ["--verbose", "-v"],
            "Enable verbose output");

        var dryRunOption = new Option<bool>(
            ["--dry-run"],
            "Validate configuration without performing migration");

        var command = new Command("migrate", "Migrate a repository from source to destination")
        {
            sourceArg,
            destinationArg,
            mirrorOption,
            sourceTokenOption,
            destTokenOption,
            sourceProviderOption,
            destProviderOption,
            verboseOption,
            dryRunOption
        };

        command.SetHandler(async (context) =>
        {
            var source = context.ParseResult.GetValueForArgument(sourceArg);
            var destination = context.ParseResult.GetValueForArgument(destinationArg);
            var mirror = context.ParseResult.GetValueForOption(mirrorOption);
            var sourceToken = context.ParseResult.GetValueForOption(sourceTokenOption);
            var destToken = context.ParseResult.GetValueForOption(destTokenOption);
            var sourceProviderStr = context.ParseResult.GetValueForOption(sourceProviderOption);
            var destProviderStr = context.ParseResult.GetValueForOption(destProviderOption);
            var verbose = context.ParseResult.GetValueForOption(verboseOption);
            var dryRun = context.ParseResult.GetValueForOption(dryRunOption);

            await ExecuteAsync(
                services, source, destination, mirror,
                sourceToken, destToken,
                sourceProviderStr, destProviderStr,
                verbose, dryRun, context.GetCancellationToken());
        });

        return command;
    }

    private static async Task ExecuteAsync(
        IServiceProvider services,
        string source,
        string destination,
        bool mirror,
        string? sourceToken,
        string? destToken,
        string? sourceProviderStr,
        string? destProviderStr,
        bool verbose,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var migrator = scope.ServiceProvider.GetRequiredService<IRepoMigrator>();
        var providerFactory = scope.ServiceProvider.GetRequiredService<IGitProviderFactory>();
        var gitEngine = scope.ServiceProvider.GetRequiredService<IGitEngine>();

        Console.WriteLine();
        WriteHeader("GitBridge Migration");

        // Check Git availability
        if (!await gitEngine.IsGitAvailableAsync())
        {
            WriteError("Git is not available on this system. Please install Git and try again.");
            Environment.ExitCode = 1;
            return;
        }

        var gitVersion = await gitEngine.GetGitVersionAsync();
        if (verbose)
        {
            WriteInfo($"Git version: {gitVersion}");
        }

        // Detect provider types
        var sourceType = string.IsNullOrEmpty(sourceProviderStr)
            ? DetectProviderTypeFromUrl(source)
            : ParseProviderType(sourceProviderStr);

        var destType = string.IsNullOrEmpty(destProviderStr)
            ? DetectProviderTypeFromUrl(destination)
            : ParseProviderType(destProviderStr);

        WriteInfo($"Source: {source}");
        WriteInfo($"  Provider: {sourceType}");
        WriteInfo($"Destination: {destination}");
        WriteInfo($"  Provider: {destType}");
        WriteInfo($"Mode: {(mirror ? "Mirror" : "Standard")}");
        Console.WriteLine();

        // Build configuration
        var config = new MigrationConfig
        {
            SourceProvider = new ProviderConfig
            {
                ProviderType = sourceType,
                Name = $"{sourceType} Source"
            },
            DestinationProvider = new ProviderConfig
            {
                ProviderType = destType,
                Name = $"{destType} Destination"
            },
            SourceRepository = new RepositoryInfo
            {
                CloneUrl = source,
                FullName = ExtractRepoName(source)
            },
            DestinationRepository = new RepositoryInfo
            {
                CloneUrl = destination,
                FullName = ExtractRepoName(destination)
            },
            OperationMode = mirror ? GitOperationMode.Mirror : GitOperationMode.Clone,
            SourceToken = sourceToken,
            DestinationToken = destToken
        };

        // Dry run - validate only
        if (dryRun)
        {
            WriteInfo("Performing dry run (validation only)...");
            var validationErrors = await migrator.ValidateConfigurationAsync(config, cancellationToken);

            if (validationErrors.Count == 0)
            {
                WriteSuccess("Configuration is valid. Migration would succeed.");
            }
            else
            {
                WriteError("Configuration is invalid. Migration would fail.");
                foreach (var error in validationErrors)
                {
                    WriteError($"  - {error}");
                }
                Environment.ExitCode = 1;
            }
            return;
        }

        // Execute migration
        WriteInfo("Starting migration...");
        Console.WriteLine();

        var progress = new Progress<MigrationProgress>(p =>
        {
            // Clear current line and write progress
            Console.Write($"\r[{p.OverallProgressPercent,3:F0}%] {p.Phase,-15} {p.Message,-60}");
        });

        try
        {
            var result = await migrator.MigrateAsync(config, progress, cancellationToken);
            Console.WriteLine();
            Console.WriteLine();

            if (result.Status == MigrationStatus.Success)
            {
                WriteSuccess("Migration completed successfully!");
                WriteInfo($"  Duration: {result.Duration?.TotalSeconds:F2} seconds");
                WriteInfo($"  Bytes transferred: {FormatBytes(result.RepositorySizeBytes ?? 0)}");

                if (!string.IsNullOrEmpty(result.SourceRepository))
                {
                    WriteInfo($"  Source: {result.SourceRepository}");
                }
                if (!string.IsNullOrEmpty(result.DestinationRepository))
                {
                    WriteInfo($"  Destination: {result.DestinationRepository}");
                }
            }
            else
            {
                WriteError($"Migration failed: {result.ErrorMessage}");
                Environment.ExitCode = 1;
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine();
            WriteWarning("Migration was cancelled.");
            Environment.ExitCode = 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            WriteError($"Migration failed with error: {ex.Message}");
            if (verbose)
            {
                WriteError(ex.StackTrace ?? string.Empty);
            }
            Environment.ExitCode = 1;
        }
    }

    private static ProviderType ParseProviderType(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "github" => ProviderType.GitHub,
            "gitlab" => ProviderType.GitLab,
            "bitbucket" => ProviderType.Bitbucket,
            "codeberg" => ProviderType.Codeberg,
            "local" => ProviderType.Local,
            "custom" => ProviderType.Custom,
            _ => throw new ArgumentException($"Unknown provider type: {value}")
        };
    }

    private static ProviderType DetectProviderTypeFromUrl(string url)
    {
        if (string.IsNullOrEmpty(url))
            return ProviderType.Local;

        var lowerUrl = url.ToLowerInvariant();

        // Check for local paths
        if (Path.IsPathRooted(url) || url.StartsWith(".") || url.StartsWith("/"))
            return ProviderType.Local;

        // Check for known providers in URL
        if (lowerUrl.Contains("github.com"))
            return ProviderType.GitHub;
        if (lowerUrl.Contains("gitlab.com") || lowerUrl.Contains("gitlab"))
            return ProviderType.GitLab;
        if (lowerUrl.Contains("bitbucket.org") || lowerUrl.Contains("bitbucket"))
            return ProviderType.Bitbucket;
        if (lowerUrl.Contains("codeberg.org"))
            return ProviderType.Codeberg;

        // Default to custom for unknown URLs
        return ProviderType.Custom;
    }

    private static string ExtractRepoName(string url)
    {
        if (string.IsNullOrEmpty(url))
            return string.Empty;

        // Handle local paths
        if (Path.IsPathRooted(url))
            return Path.GetFileName(url.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

        // Handle Git URLs
        var uri = url.TrimEnd('/');
        if (uri.EndsWith(".git"))
            uri = uri[..^4];

        // Extract owner/repo from URL path
        var parts = uri.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return $"{parts[^2]}/{parts[^1]}";

        return parts.Length > 0 ? parts[^1] : url;
    }

    private static void WriteHeader(string text)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"═══ {text} ═══");
        Console.ResetColor();
    }

    private static void WriteInfo(string text)
    {
        Console.WriteLine($"  {text}");
    }

    private static void WriteSuccess(string text)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✓ {text}");
        Console.ResetColor();
    }

    private static void WriteWarning(string text)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠ {text}");
        Console.ResetColor();
    }

    private static void WriteError(string text)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"✗ {text}");
        Console.ResetColor();
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }
}
