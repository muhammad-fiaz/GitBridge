# GitBridge
<a href="https://github.com/sponsors/muhammad-fiaz"><img src="https://img.shields.io/badge/GitHub%20Sponsors-Sponsor-181717?logo=github" alt="GitHub Sponsors"></a>

A Git Migration tool supporting multiple Git providers with both CLI and GUI interfaces.

> [!WARNING]
> GitBridge is Experimental Software and in early stages. Use at your own risk. Always back up your data before using migration tools.

## Features

- Multi-Provider Support: Migrate between GitHub, GitLab, Bitbucket, Codeberg, local repositories, and custom Git servers
- Dual Interface: CLI for automation and scripting, GUI (Avalonia) for visual operation
- Secure Token Management: Encrypted credential storage using Microsoft Data Protection API
- Migration History: Track all migrations with detailed logs and status tracking
- Cross-Platform: Native support for Windows, macOS, and Linux
- Update Notifications: Automatic update checking with GitHub releases integration
- Theme Support: Light and dark themes in GUI

## Requirements

- .NET 10.0 Runtime
- Git 2.x installed and available in PATH

## Provider Support

| Provider | Authentication | Notes |
|----------|---------------|-------|
| GitHub | Personal Access Token | Full API integration |
| GitLab | Personal Access Token | Self-hosted support |
| Bitbucket | App Password | Cloud and Server |
| Codeberg | Access Token | Gitea API compatible |
| Local | N/A | Filesystem access |
| Custom | Token/Basic Auth | Any Git server |

## Building from Source

```bash
git clone https://github.com/muhammad-fiaz/gitbridge.git
cd gitbridge
dotnet restore gitbridge.sln
dotnet build gitbridge.sln --configuration Release
dotnet test gitbridge.sln
```

### Publishing Builds

```powershell
# Publish GUI application for all platforms
.\scripts\build-all.ps1

# Or publish for Windows only
.\scripts\build-all.ps1 -WindowsOnly

# Published builds will be in the publish/ directory
# Windows: publish/win-x64/GitBridge.exe
# Linux: publish/linux-x64/GitBridge
# macOS: publish/osx-x64/GitBridge
```

## License

This project is licensed under the GNU General Public License v3.0 - see the [LICENSE](LICENSE) file for details.

## Support

If this project helps you, support its development through [GitHub Sponsors](https://github.com/sponsors/muhammad-fiaz).

## December 2026 GitHub Account Security Incident

In December 2026, my local workstation was targeted and compromised. The attacker subsequently gained unauthorized access to my GitHub account (`muhammad-fiaz`) and introduced malicious commits and payloads into affected repositories using my account identity.

This repository was investigated and remediated: malicious files and associated Git history were removed through history rewriting, and the cleaned repository was audited and verified locally. Repository security settings, including branch protection and rulesets targeting `main`, were enabled.

If you cloned or forked this repository before remediation, delete the old copy and clone a fresh copy from the cleaned upstream repository. Contributors should review their local copies before continuing development.

[Read the complete incident report and evidence archive](https://gist.github.com/muhammad-fiaz/14c5a51073532cbe2ecd10dac97275c8)
