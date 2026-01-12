using GitBridge.Core.Enums;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents authentication configuration for a provider.
/// </summary>
public sealed class AuthConfig
{
    /// <summary>
    /// Gets or sets the unique identifier for this auth configuration.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the display name for this auth configuration.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the type of authentication.
    /// </summary>
    public AuthenticationType AuthenticationType { get; set; }

    /// <summary>
    /// Gets or sets the source of the token.
    /// </summary>
    public TokenSource TokenSource { get; set; }

    /// <summary>
    /// Gets or sets the environment variable name (if TokenSource is Environment).
    /// </summary>
    public string? EnvironmentVariableName { get; set; }

    /// <summary>
    /// Gets or sets the secure token reference ID (never the actual token).
    /// Used for database storage reference.
    /// </summary>
    public string? TokenReferenceId { get; set; }

    /// <summary>
    /// Gets or sets the username for basic authentication.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the token expiry date (if known).
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets when this auth configuration was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets when this auth configuration was last used.
    /// </summary>
    public DateTimeOffset? LastUsedAt { get; set; }

    /// <summary>
    /// Gets a value indicating whether the token has expired.
    /// </summary>
    public bool IsExpired => ExpiresAt.HasValue && ExpiresAt.Value < DateTimeOffset.UtcNow;

    /// <summary>
    /// Creates a new auth config for environment variable token source.
    /// </summary>
    public static AuthConfig FromEnvironmentVariable(string name, string envVarName) => new()
    {
        Name = name,
        AuthenticationType = AuthenticationType.PersonalAccessToken,
        TokenSource = TokenSource.Environment,
        EnvironmentVariableName = envVarName
    };

    /// <summary>
    /// Creates a new auth config for CLI-provided token.
    /// </summary>
    public static AuthConfig FromCli(string name) => new()
    {
        Name = name,
        AuthenticationType = AuthenticationType.PersonalAccessToken,
        TokenSource = TokenSource.Cli
    };
}
