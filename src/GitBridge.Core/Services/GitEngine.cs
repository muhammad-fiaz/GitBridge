using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services;

/// <summary>
/// Git engine implementation using the native git CLI.
/// </summary>
public sealed partial class GitEngine : IGitEngine
{
    private readonly ILogger<GitEngine> _logger;
    private readonly string _gitExecutable;

    public GitEngine(ILogger<GitEngine> logger)
    {
        _logger = logger;
        _gitExecutable = FindGitExecutable();
    }

    public async Task<GitOperationResult> CloneAsync(
        string sourceUrl,
        string targetPath,
        GitOperationMode mode,
        IProgress<GitProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var sanitizedUrl = SanitizeUrlForLogging(sourceUrl);
        _logger.LogInformation("Starting clone operation: {Url} -> {Path} (mode: {Mode})", sanitizedUrl, targetPath, mode);

        var arguments = BuildCloneArguments(sourceUrl, targetPath, mode);
        var startTime = Stopwatch.GetTimestamp();

        try
        {
            var result = await ExecuteGitCommandAsync(arguments, null, progress, cancellationToken);

            if (result.Success)
            {
                var size = await GetRepositorySizeAsync(targetPath, cancellationToken);
                result.RepositorySizeBytes = size;
                _logger.LogInformation("Clone completed successfully in {Duration:F2}s", result.Duration.TotalSeconds);
            }
            else
            {
                _logger.LogError("Clone failed with exit code {ExitCode}: {Error}", result.ExitCode, result.StandardError);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Clone operation was cancelled");
            var duration = Stopwatch.GetElapsedTime(startTime);
            return GitOperationResult.Failed(-1, "Operation cancelled", duration);
        }
    }

    public async Task<GitOperationResult> PushAsync(
        string repositoryPath,
        string remoteUrl,
        GitOperationMode mode,
        IProgress<GitProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var sanitizedUrl = SanitizeUrlForLogging(remoteUrl);
        _logger.LogInformation("Starting push operation: {Path} -> {Url} (mode: {Mode})", repositoryPath, sanitizedUrl, mode);

        // First set the remote
        var setRemoteResult = await SetRemoteAsync(repositoryPath, "destination", remoteUrl, cancellationToken);
        if (!setRemoteResult.Success)
        {
            return setRemoteResult;
        }

        var arguments = BuildPushArguments(mode);
        var startTime = Stopwatch.GetTimestamp();

        try
        {
            var result = await ExecuteGitCommandAsync(arguments, repositoryPath, progress, cancellationToken);

            if (result.Success)
            {
                _logger.LogInformation("Push completed successfully in {Duration:F2}s", result.Duration.TotalSeconds);
            }
            else
            {
                _logger.LogError("Push failed with exit code {ExitCode}: {Error}", result.ExitCode, result.StandardError);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Push operation was cancelled");
            var duration = Stopwatch.GetElapsedTime(startTime);
            return GitOperationResult.Failed(-1, "Operation cancelled", duration);
        }
    }

    public async Task<GitOperationResult> SetRemoteAsync(
        string repositoryPath,
        string remoteName,
        string remoteUrl,
        CancellationToken cancellationToken = default)
    {
        // Try to remove existing remote first (ignore errors)
        await ExecuteGitCommandAsync($"remote remove {remoteName}", repositoryPath, null, cancellationToken);

        // Add new remote
        var arguments = $"remote add {remoteName} \"{remoteUrl}\"";
        return await ExecuteGitCommandAsync(arguments, repositoryPath, null, cancellationToken);
    }

    public async Task<long> GetRepositorySizeAsync(string repositoryPath, CancellationToken cancellationToken = default)
    {
        try
        {
            return GetDirectorySize(new DirectoryInfo(repositoryPath));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to calculate repository size");
            return 0;
        }
    }

    public async Task<bool> IsGitAvailableAsync()
    {
        try
        {
            var result = await ExecuteGitCommandAsync("--version", null, null, default);
            return result.Success;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string> GetGitVersionAsync()
    {
        var result = await ExecuteGitCommandAsync("--version", null, null, default);
        return result.Success ? result.StandardOutput.Trim() : "Unknown";
    }

    public Task<string> GetGitPathAsync()
    {
        return Task.FromResult(_gitExecutable);
    }

    public async Task<string> GetCurrentBranchAsync(string repositoryPath, CancellationToken cancellationToken = default)
    {
        var result = await ExecuteGitCommandAsync("rev-parse --abbrev-ref HEAD", repositoryPath, null, cancellationToken);
        return result.Success ? result.StandardOutput.Trim() : "unknown";
    }

    public async Task<bool> HasUncommittedChangesAsync(string repositoryPath, CancellationToken cancellationToken = default)
    {
        var result = await ExecuteGitCommandAsync("status --porcelain", repositoryPath, null, cancellationToken);
        return result.Success && !string.IsNullOrWhiteSpace(result.StandardOutput);
    }

    public async Task<string?> GetRemoteUrlAsync(string repositoryPath, string remoteName, CancellationToken cancellationToken = default)
    {
        var result = await ExecuteGitCommandAsync($"remote get-url {remoteName}", repositoryPath, null, cancellationToken);
        return result.Success ? result.StandardOutput.Trim() : null;
    }

    public async Task<GitCommandResult> ExecuteCommandAsync(string repositoryPath, string arguments, CancellationToken cancellationToken = default)
    {
        var result = await ExecuteGitCommandAsync(arguments, repositoryPath, null, cancellationToken);
        return new GitCommandResult
        {
            Success = result.Success,
            Output = result.StandardOutput,
            Error = result.StandardError,
            ExitCode = result.ExitCode
        };
    }

    private async Task<GitOperationResult> ExecuteGitCommandAsync(
        string arguments,
        string? workingDirectory,
        IProgress<GitProgress>? progress,
        CancellationToken cancellationToken)
    {
        var startTime = Stopwatch.GetTimestamp();
        var outputBuilder = new StringBuilder();
        var errorBuilder = new StringBuilder();

        var psi = new ProcessStartInfo
        {
            FileName = _gitExecutable,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory ?? Environment.CurrentDirectory
        };

        // Set environment variables for progress
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";

        using var process = new Process { StartInfo = psi };

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                outputBuilder.AppendLine(e.Data);
                ParseAndReportProgress(e.Data, progress);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                errorBuilder.AppendLine(e.Data);
                // Git often reports progress to stderr
                ParseAndReportProgress(e.Data, progress);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Ignore kill errors
            }
            throw;
        }

        var duration = Stopwatch.GetElapsedTime(startTime);
        var output = outputBuilder.ToString();
        var error = errorBuilder.ToString();

        if (process.ExitCode == 0)
        {
            return GitOperationResult.Succeeded(output, duration);
        }

        return GitOperationResult.Failed(process.ExitCode, error, duration);
    }

    private void ParseAndReportProgress(string line, IProgress<GitProgress>? progress)
    {
        if (progress is null || string.IsNullOrWhiteSpace(line))
            return;

        var gitProgress = new GitProgress { Message = line };

        // Parse common Git progress patterns
        // Example: "Receiving objects:  50% (500/1000)"
        var objectsMatch = ProgressObjectsRegex().Match(line);
        if (objectsMatch.Success)
        {
            gitProgress.Phase = objectsMatch.Groups[1].Value;
            gitProgress.ProgressPercent = int.Parse(objectsMatch.Groups[2].Value);
            if (objectsMatch.Groups.Count > 4 && int.TryParse(objectsMatch.Groups[3].Value, out var current))
            {
                gitProgress.ObjectsProcessed = current;
            }
            if (objectsMatch.Groups.Count > 5 && int.TryParse(objectsMatch.Groups[4].Value, out var total))
            {
                gitProgress.TotalObjects = total;
            }
        }

        // Example: "Cloning into 'repo'..."
        if (line.Contains("Cloning into"))
        {
            gitProgress.Phase = "Cloning";
            gitProgress.IsIndeterminate = true;
        }
        else if (line.Contains("Counting objects"))
        {
            gitProgress.Phase = "Counting";
            gitProgress.IsIndeterminate = true;
        }
        else if (line.Contains("Compressing objects"))
        {
            gitProgress.Phase = "Compressing";
        }
        else if (line.Contains("Receiving objects"))
        {
            gitProgress.Phase = "Receiving";
        }
        else if (line.Contains("Resolving deltas"))
        {
            gitProgress.Phase = "Resolving";
        }
        else if (line.Contains("Writing objects"))
        {
            gitProgress.Phase = "Writing";
        }

        progress.Report(gitProgress);
    }

    private static string BuildCloneArguments(string sourceUrl, string targetPath, GitOperationMode mode)
    {
        var sb = new StringBuilder("clone --progress");

        if (mode == GitOperationMode.Mirror)
        {
            sb.Append(" --mirror");
        }
        else if (mode == GitOperationMode.Bare)
        {
            sb.Append(" --bare");
        }

        sb.Append($" \"{sourceUrl}\" \"{targetPath}\"");
        return sb.ToString();
    }

    private static string BuildPushArguments(GitOperationMode mode)
    {
        var sb = new StringBuilder("push --progress destination");

        if (mode == GitOperationMode.MirrorPush || mode == GitOperationMode.Mirror)
        {
            sb.Append(" --mirror");
        }
        else
        {
            sb.Append(" --all --tags");
        }

        return sb.ToString();
    }

    private static string FindGitExecutable()
    {
        // Check common locations
        var possiblePaths = new[]
        {
            "git",
            "/usr/bin/git",
            "/usr/local/bin/git",
            @"C:\Program Files\Git\bin\git.exe",
            @"C:\Program Files (x86)\Git\bin\git.exe"
        };

        foreach (var path in possiblePaths)
        {
            if (path == "git")
            {
                // Check if git is in PATH
                var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
                var paths = pathEnv.Split(Path.PathSeparator);
                foreach (var p in paths)
                {
                    var gitPath = Path.Combine(p, OperatingSystem.IsWindows() ? "git.exe" : "git");
                    if (File.Exists(gitPath))
                        return gitPath;
                }
            }
            else if (File.Exists(path))
            {
                return path;
            }
        }

        // Default to "git" and hope it's in PATH
        return "git";
    }

    private static string SanitizeUrlForLogging(string url)
    {
        // Remove any embedded credentials from URL for logging
        try
        {
            var uri = new Uri(url);
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                var builder = new UriBuilder(uri)
                {
                    UserName = "***",
                    Password = string.Empty
                };
                return builder.Uri.ToString();
            }
            return url;
        }
        catch
        {
            // If URL parsing fails, just return a sanitized version
            return CredentialRegex().Replace(url, "$1***@");
        }
    }

    private static long GetDirectorySize(DirectoryInfo directory)
    {
        long size = 0;

        try
        {
            foreach (var file in directory.GetFiles("*", SearchOption.AllDirectories))
            {
                size += file.Length;
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Ignore access errors
        }

        return size;
    }

    [GeneratedRegex(@"(https?://)[^@]+@")]
    private static partial Regex CredentialRegex();

    [GeneratedRegex(@"([\w\s]+):\s*(\d+)%(?:\s*\((\d+)/(\d+)\))?")]
    private static partial Regex ProgressObjectsRegex();
}
