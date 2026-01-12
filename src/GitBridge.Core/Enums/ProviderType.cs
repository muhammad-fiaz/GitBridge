namespace GitBridge.Core.Enums;

/// <summary>
/// Represents the type of Git provider.
/// </summary>
public enum ProviderType
{
    /// <summary>
    /// Local filesystem provider.
    /// </summary>
    Local = 0,

    /// <summary>
    /// GitHub provider.
    /// </summary>
    GitHub = 1,

    /// <summary>
    /// GitLab provider.
    /// </summary>
    GitLab = 2,

    /// <summary>
    /// Bitbucket provider.
    /// </summary>
    Bitbucket = 3,

    /// <summary>
    /// Codeberg provider.
    /// </summary>
    Codeberg = 4,

    /// <summary>
    /// Custom/self-hosted provider.
    /// </summary>
    Custom = 99
}
