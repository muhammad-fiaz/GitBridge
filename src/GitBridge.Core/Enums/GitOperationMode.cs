namespace GitBridge.Core.Enums;

/// <summary>
/// Represents the Git operation mode.
/// </summary>
public enum GitOperationMode
{
    /// <summary>
    /// Standard clone operation.
    /// </summary>
    Clone = 0,

    /// <summary>
    /// Mirror clone (--mirror flag).
    /// </summary>
    Mirror = 1,

    /// <summary>
    /// Bare repository clone (--bare flag).
    /// </summary>
    Bare = 2,

    /// <summary>
    /// Standard push operation.
    /// </summary>
    Push = 3,

    /// <summary>
    /// Mirror push (--mirror flag).
    /// </summary>
    MirrorPush = 4
}
