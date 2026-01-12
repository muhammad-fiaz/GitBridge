using System.CommandLine;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace GitBridge.Cli.Commands;

/// <summary>
/// History command for viewing migration history.
/// </summary>
public static class HistoryCommand
{
    public static Command Create(IServiceProvider services)
    {
        var countOption = new Option<int>(
            ["--count", "-n"],
            () => 10,
            "Number of entries to show");

        var allOption = new Option<bool>(
            ["--all", "-a"],
            "Show all entries");

        var statusOption = new Option<string?>(
            ["--status", "-s"],
            "Filter by status (completed, failed, cancelled)");

        var command = new Command("history", "View migration history")
        {
            countOption,
            allOption,
            statusOption
        };

        command.SetHandler(async (context) =>
        {
            var count = context.ParseResult.GetValueForOption(countOption);
            var all = context.ParseResult.GetValueForOption(allOption);
            var statusFilter = context.ParseResult.GetValueForOption(statusOption);
            var cancellationToken = context.GetCancellationToken();

            using var scope = services.CreateScope();
            var historyRepo = scope.ServiceProvider.GetRequiredService<IMigrationHistoryRepository>();

            var entries = await historyRepo.GetRecentAsync(all ? int.MaxValue : count, cancellationToken);

            // Apply status filter if specified
            if (!string.IsNullOrEmpty(statusFilter))
            {
                var status = ParseStatus(statusFilter);
                entries = entries.Where(e => e.Status == status).ToList();
            }

            if (!entries.Any())
            {
                Console.WriteLine("No migration history found.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("Migration History:");
            Console.WriteLine(new string('─', 100));
            Console.WriteLine($"{"ID",-10} {"Status",-12} {"Started",-20} {"Duration",-12} {"Source",-20} {"Destination",-20}");
            Console.WriteLine(new string('─', 100));

            foreach (var entry in entries)
            {
                var statusColor = entry.Status switch
                {
                    MigrationStatus.Success => ConsoleColor.Green,
                    MigrationStatus.Failed => ConsoleColor.Red,
                    MigrationStatus.Cancelled => ConsoleColor.Yellow,
                    _ => ConsoleColor.Gray
                };

                var idShort = entry.Id.ToString()[..8];
                var source = TruncateString(entry.SourceRepository ?? "N/A", 20);
                var dest = TruncateString(entry.DestinationRepository ?? "N/A", 20);
                var durationSeconds = entry.Duration?.TotalSeconds ?? 0;
                var duration = durationSeconds < 60
                    ? $"{durationSeconds:F1}s"
                    : $"{(entry.Duration?.TotalMinutes ?? 0):F1}m";

                Console.Write($"{idShort,-10} ");
                Console.ForegroundColor = statusColor;
                Console.Write($"{entry.Status,-12} ");
                Console.ResetColor();
                Console.WriteLine($"{entry.StartedAt:yyyy-MM-dd HH:mm,-20} {duration,-12} {source,-20} {dest,-20}");

                if (entry.Status == MigrationStatus.Failed && !string.IsNullOrEmpty(entry.ErrorMessage))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"           Error: {TruncateString(entry.ErrorMessage, 80)}");
                    Console.ResetColor();
                }
            }

            Console.WriteLine();
            Console.WriteLine($"Showing {entries.Count()} entries");
        });

        // Add subcommand for detailed view
        command.AddCommand(CreateDetailCommand(services));
        command.AddCommand(CreateClearCommand(services));

        return command;
    }

    private static Command CreateDetailCommand(IServiceProvider services)
    {
        var idArg = new Argument<string>("id", "Migration ID (partial or full)");

        var command = new Command("detail", "Show detailed information about a migration")
        {
            idArg
        };

        command.SetHandler(async (context) =>
        {
            var idStr = context.ParseResult.GetValueForArgument(idArg);
            var cancellationToken = context.GetCancellationToken();

            using var scope = services.CreateScope();
            var historyRepo = scope.ServiceProvider.GetRequiredService<IMigrationHistoryRepository>();
            var operationRepo = scope.ServiceProvider.GetRequiredService<IOperationHistoryRepository>();

            // Try to find by partial ID
            var entries = await historyRepo.GetRecentAsync(100, cancellationToken);
            var entry = entries.FirstOrDefault(e =>
                e.Id.ToString().StartsWith(idStr, StringComparison.OrdinalIgnoreCase));

            if (entry is null)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Migration not found: {idStr}");
                Console.ResetColor();
                Environment.ExitCode = 1;
                return;
            }

            Console.WriteLine();
            Console.WriteLine($"Migration Details: {entry.Id}");
            Console.WriteLine(new string('─', 60));

            Console.Write("Status: ");
            Console.ForegroundColor = entry.Status switch
            {
                MigrationStatus.Success => ConsoleColor.Green,
                MigrationStatus.Failed => ConsoleColor.Red,
                _ => ConsoleColor.Yellow
            };
            Console.WriteLine(entry.Status);
            Console.ResetColor();

            Console.WriteLine($"Started: {entry.StartedAt:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine($"Completed: {entry.CompletedAt:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine($"Duration: {entry.Duration?.TotalSeconds:F2} seconds");
            Console.WriteLine($"Repository Size: {FormatBytes(entry.RepositorySizeBytes ?? 0)}");
            Console.WriteLine();

            Console.WriteLine($"Source Repository: {entry.SourceRepository}");
            Console.WriteLine($"  Provider: {entry.SourceProviderType}");
            Console.WriteLine();
            Console.WriteLine($"Destination Repository: {entry.DestinationRepository}");
            Console.WriteLine($"  Provider: {entry.DestinationProviderType}");

            if (!string.IsNullOrEmpty(entry.ErrorMessage))
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: {entry.ErrorMessage}");
                Console.ResetColor();
            }

            // Show operation history
            var operations = await operationRepo.GetByMigrationIdAsync(entry.Id, cancellationToken);
            if (operations.Any())
            {
                Console.WriteLine();
                Console.WriteLine("Operations:");
                foreach (var op in operations)
                {
                    var symbol = op.IsSuccess ? "✓" : "✗";
                    var color = op.IsSuccess ? ConsoleColor.Green : ConsoleColor.Red;
                    Console.ForegroundColor = color;
                    Console.Write($"  {symbol} ");
                    Console.ResetColor();
                    Console.Write($"{op.OperationType}");
                    if (op.SizeBytes.HasValue && op.SizeBytes > 0)
                    {
                        Console.Write($" ({FormatBytes(op.SizeBytes.Value)})");
                    }
                    Console.WriteLine();
                    if (!string.IsNullOrEmpty(op.ErrorSummary))
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"    Error: {op.ErrorSummary}");
                        Console.ResetColor();
                    }
                }
            }
        });

        return command;
    }

    private static Command CreateClearCommand(IServiceProvider services)
    {
        var forceOption = new Option<bool>(
            ["--force", "-f"],
            "Skip confirmation prompt");

        var command = new Command("clear", "Clear migration history")
        {
            forceOption
        };

        command.SetHandler(async (context) =>
        {
            var force = context.ParseResult.GetValueForOption(forceOption);
            var cancellationToken = context.GetCancellationToken();

            if (!force)
            {
                Console.Write("Are you sure you want to clear all migration history? [y/N] ");
                var response = Console.ReadLine();
                if (!string.Equals(response, "y", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Operation cancelled.");
                    return;
                }
            }

            using var scope = services.CreateScope();
            var historyRepo = scope.ServiceProvider.GetRequiredService<IMigrationHistoryRepository>();

            var count = await historyRepo.GetCountAsync(cancellationToken: cancellationToken);
            if (count == 0)
            {
                Console.WriteLine("No history entries to clear.");
                return;
            }

            // Prune all entries by setting maxEntries to 0
            var deleted = await historyRepo.PruneOldEntriesAsync(0, cancellationToken);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"✓ Cleared {deleted} history entries");
            Console.ResetColor();
        });

        return command;
    }

    private static MigrationStatus ParseStatus(string value)
    {
        return value.ToLowerInvariant() switch
        {
            "completed" or "success" => MigrationStatus.Success,
            "failed" or "error" => MigrationStatus.Failed,
            "cancelled" or "canceled" => MigrationStatus.Cancelled,
            "running" or "in-progress" => MigrationStatus.InProgress,
            _ => throw new ArgumentException($"Unknown status: {value}")
        };
    }

    private static string TruncateString(string value, int maxLength)
    {
        if (value.Length <= maxLength)
            return value;
        return value[..(maxLength - 3)] + "...";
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
