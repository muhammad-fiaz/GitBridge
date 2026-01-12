using System.CommandLine;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.DependencyInjection;

namespace GitBridge.Cli.Commands;

/// <summary>
/// Configure command for managing provider configurations.
/// </summary>
public static class ConfigureCommand
{
    public static Command Create(IServiceProvider services)
    {
        var command = new Command("configure", "Manage provider configurations");

        command.AddCommand(CreateAddCommand(services));
        command.AddCommand(CreateListCommand(services));
        command.AddCommand(CreateRemoveCommand(services));
        command.AddCommand(CreateTestCommand(services));

        return command;
    }

    private static Command CreateAddCommand(IServiceProvider services)
    {
        var nameArg = new Argument<string>("name", "Configuration name");
        var providerArg = new Argument<string>("provider", "Provider type (github, gitlab, bitbucket, codeberg, local, custom)");

        var tokenOption = new Option<string?>(
            ["--token", "-t"],
            "Authentication token");

        var usernameOption = new Option<string?>(
            ["--username", "-u"],
            "Username (for Bitbucket)");

        var baseUrlOption = new Option<string?>(
            ["--base-url", "-b"],
            "Base URL for self-hosted instances");

        var defaultOption = new Option<bool>(
            ["--default", "-d"],
            "Set as default for this provider type");

        var command = new Command("add", "Add a new provider configuration")
        {
            nameArg,
            providerArg,
            tokenOption,
            usernameOption,
            baseUrlOption,
            defaultOption
        };

        command.SetHandler(async (context) =>
        {
            var name = context.ParseResult.GetValueForArgument(nameArg);
            var provider = context.ParseResult.GetValueForArgument(providerArg);
            var token = context.ParseResult.GetValueForOption(tokenOption);
            var username = context.ParseResult.GetValueForOption(usernameOption);
            var baseUrl = context.ParseResult.GetValueForOption(baseUrlOption);
            var isDefault = context.ParseResult.GetValueForOption(defaultOption);

            using var scope = services.CreateScope();
            var configRepo = scope.ServiceProvider.GetRequiredService<IProviderConfigRepository>();
            var tokenStorage = scope.ServiceProvider.GetRequiredService<ISecureTokenStorage>();

            var providerType = ParseProviderType(provider);

            // Store token securely if provided
            string? tokenId = null;
            if (!string.IsNullOrEmpty(token))
            {
                tokenId = $"provider_{name}_{Guid.NewGuid():N}";
                await tokenStorage.StoreTokenAsync(tokenId, token);
            }

            var config = new ProviderConfig
            {
                Id = Guid.NewGuid(),
                Name = name,
                ProviderType = providerType,
                BaseUrl = baseUrl ?? GetDefaultBaseUrl(providerType) ?? string.Empty,
                IsDefault = isDefault,
                AuthConfigId = tokenId is not null ? Guid.NewGuid() : null
            };

            await configRepo.CreateAsync(config);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"✓ Configuration '{name}' added successfully for {providerType}");
            Console.ResetColor();
        });

        return command;
    }

    private static Command CreateListCommand(IServiceProvider services)
    {
        var command = new Command("list", "List all provider configurations");

        command.SetHandler(async () =>
        {
            using var scope = services.CreateScope();
            var configRepo = scope.ServiceProvider.GetRequiredService<IProviderConfigRepository>();

            var configs = await configRepo.GetAllAsync();

            if (!configs.Any())
            {
                Console.WriteLine("No configurations found.");
                Console.WriteLine("Use 'gitbridge configure add' to create one.");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("Provider Configurations:");
            Console.WriteLine(new string('─', 70));
            Console.WriteLine($"{"Name",-20} {"Provider",-12} {"Default",-8} {"Has Auth",-10}");
            Console.WriteLine(new string('─', 70));

            foreach (var config in configs)
            {
                var hasAuth = config.AuthConfigId.HasValue ? "Yes" : "No";
                var isDefault = config.IsDefault ? "✓" : "";
                Console.WriteLine($"{config.Name,-20} {config.ProviderType,-12} {isDefault,-8} {hasAuth,-10}");
            }

            Console.WriteLine();
        });

        return command;
    }

    private static Command CreateRemoveCommand(IServiceProvider services)
    {
        var nameArg = new Argument<string>("name", "Configuration name to remove");

        var command = new Command("remove", "Remove a provider configuration")
        {
            nameArg
        };

        command.SetHandler(async (context) =>
        {
            var name = context.ParseResult.GetValueForArgument(nameArg);

            using var scope = services.CreateScope();
            var configRepo = scope.ServiceProvider.GetRequiredService<IProviderConfigRepository>();
            var tokenStorage = scope.ServiceProvider.GetRequiredService<ISecureTokenStorage>();

            var configs = await configRepo.GetAllAsync();
            var config = configs.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (config is null)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Configuration '{name}' not found");
                Console.ResetColor();
                Environment.ExitCode = 1;
                return;
            }

            // Delete associated token if exists
            if (config.AuthConfigId.HasValue)
            {
                await tokenStorage.DeleteTokenAsync(config.AuthConfigId.Value.ToString());
            }

            await configRepo.DeleteAsync(config.Id);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"✓ Configuration '{name}' removed successfully");
            Console.ResetColor();
        });

        return command;
    }

    private static Command CreateTestCommand(IServiceProvider services)
    {
        var nameArg = new Argument<string>("name", "Configuration name to test");

        var command = new Command("test", "Test a provider configuration")
        {
            nameArg
        };

        command.SetHandler(async (context) =>
        {
            var name = context.ParseResult.GetValueForArgument(nameArg);
            var cancellationToken = context.GetCancellationToken();

            using var scope = services.CreateScope();
            var configRepo = scope.ServiceProvider.GetRequiredService<IProviderConfigRepository>();
            var tokenStorage = scope.ServiceProvider.GetRequiredService<ISecureTokenStorage>();
            var providerFactory = scope.ServiceProvider.GetRequiredService<IGitProviderFactory>();

            var configs = await configRepo.GetAllAsync();
            var config = configs.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (config is null)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Configuration '{name}' not found");
                Console.ResetColor();
                Environment.ExitCode = 1;
                return;
            }

            Console.WriteLine($"Testing configuration '{name}'...");

            try
            {
                var provider = providerFactory.CreateProvider(config);
                // Get token from secure storage if available
                string? token = null;
                if (config.AuthConfigId.HasValue)
                {
                    token = await tokenStorage.GetTokenAsync(config.AuthConfigId.Value.ToString());
                }
                var isValid = await provider.ValidateAuthenticationAsync(token, cancellationToken);

                if (isValid)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"✓ Configuration '{name}' is valid");
                    Console.ResetColor();
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"✗ Authentication failed for '{name}'");
                    Console.ResetColor();
                    Environment.ExitCode = 1;
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Test failed: {ex.Message}");
                Console.ResetColor();
                Environment.ExitCode = 1;
            }
        });

        return command;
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

    private static string? GetDefaultBaseUrl(ProviderType providerType)
    {
        return providerType switch
        {
            ProviderType.GitHub => "https://github.com",
            ProviderType.GitLab => "https://gitlab.com",
            ProviderType.Bitbucket => "https://bitbucket.org",
            ProviderType.Codeberg => "https://codeberg.org",
            _ => null
        };
    }
}
