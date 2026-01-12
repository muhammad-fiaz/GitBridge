namespace GitBridge.Core.Enums;

/// <summary>
/// Represents the type of authentication.
/// </summary>
public enum AuthenticationType
{
    /// <summary>
    /// No authentication required.
    /// </summary>
    None = 0,

    /// <summary>
    /// Personal Access Token.
    /// </summary>
    PersonalAccessToken = 1,

    /// <summary>
    /// OAuth token.
    /// </summary>
    OAuth = 2,

    /// <summary>
    /// API key.
    /// </summary>
    ApiKey = 3,

    /// <summary>
    /// Basic authentication (username/password).
    /// </summary>
    Basic = 4,

    /// <summary>
    /// SSH key authentication.
    /// </summary>
    Ssh = 5
}
