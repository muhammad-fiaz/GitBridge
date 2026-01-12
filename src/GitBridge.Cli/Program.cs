using System.CommandLine;
using GitBridge.Cli.Commands;
using GitBridge.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GitBridge.Cli;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var host = CreateHostBuilder(args).Build();

        // Ensure database is created
        await host.Services.EnsureDatabaseCreatedAsync();

        var rootCommand = BuildRootCommand(host.Services);
        return await rootCommand.InvokeAsync(args);
    }

    private static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                services.AddGitBridgeCore();
                services.AddLogging(builder =>
                {
                    builder.AddConsole();
                    builder.SetMinimumLevel(LogLevel.Information);
                });
            });

    private static RootCommand BuildRootCommand(IServiceProvider services)
    {
        var rootCommand = new RootCommand("GitBridge - Cross-platform Git repository migration tool")
        {
            Name = "gitbridge"
        };

        // Add commands
        rootCommand.AddCommand(MigrateCommand.Create(services));
        rootCommand.AddCommand(ConfigureCommand.Create(services));
        rootCommand.AddCommand(HistoryCommand.Create(services));
        rootCommand.AddCommand(ProvidersCommand.Create(services));
        rootCommand.AddCommand(VersionCommand.Create(services));

        return rootCommand;
    }
}
