using System.CommandLine;
using System.Reflection;
using GitBridge.Core.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace GitBridge.Cli.Commands;

/// <summary>
/// Version command for displaying version information.
/// </summary>
public static class VersionCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("version", "Display version information");

        command.SetHandler(async () =>
        {
            using var scope = services.CreateScope();
            var gitEngine = scope.ServiceProvider.GetRequiredService<IGitEngine>();

            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version?.ToString() ?? "1.0.0";
            var informationalVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? version;

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("GitBridge");
            Console.ResetColor();
            Console.WriteLine($"Version: {informationalVersion}");
            Console.WriteLine($"Runtime: .NET {Environment.Version}");
            Console.WriteLine($"OS: {Environment.OSVersion}");
            
            var gitVersion = await gitEngine.GetGitVersionAsync();
            Console.WriteLine($"Git: {gitVersion}");
            
            Console.WriteLine();
            Console.WriteLine("A cross-platform Git repository migration tool.");
            Console.WriteLine("https://github.com/muhammad-fiaz/gitbridge");
            Console.WriteLine();
        });

        return command;
    }
}
