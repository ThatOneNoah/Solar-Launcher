# Solar Launcher

Solar Launcher is an open-source Roblox companion launcher for Windows. It combines a first-run setup wizard, reversible performance profiles, game and server details, optional Discord Rich Presence, a FastFlag editor, and a movable input/performance overlay in a restrained Windows 11-style WPF interface.

> **Companion, not an exploit.** Solar starts the official Roblox client. It does not inject code, read process memory, patch binaries, alter packets, automate input, or provide gameplay advantages.

![Solar Launcher dashboard](docs/images/dashboard.png)

<details>
<summary>Setup wizard and overlay studio</summary>

![Solar Launcher setup wizard](docs/images/setup-wizard.png)

![Solar Launcher Windows installer](docs/images/windows-setup.png)

![Solar Launcher overlay studio](docs/images/overlay-studio.png)

</details>

## Highlights

- Windows 11-style C# / .NET 8 WPF interface using the supplied Solar logo
- First-run wizard with a CPU/RAM-based Eco, Balanced, or Ultra recommendation
- Direct launch of the official `RobloxPlayerBeta.exe`; the Windows protocol handler is not used, so Bloxstrap is not opened
- Solar-branded launch screen while Roblox Player starts
- Renderer-only FastFlag presets using Roblox's published local allowlist, with automatic backups and one-click restore
- Validated custom JSON editor for advanced local FastFlags
- Click-through overlay with approximate display FPS, server ping, WASD, Space, Shift, and mouse buttons
- Visual overlay editor with drag-to-move and per-widget resize handles
- Proportional overlay coordinates, so editor positions stay accurate when the Roblox window is a different size
- Customizable global keyboard shortcut for opening the editor while Solar is hidden
- Overlay visible only over the active, non-minimized Roblox window; it closes with Roblox
- Current game name, creator, game icon, and approximate server location derived from the official player log
- Optional Discord Rich Presence using the user's own Discord Application ID
- Start-menu and desktop registration in the setup wizard

## Measurement and privacy notes

- `≈ FPS` is sampled from Windows' desktop compositor. It is a useful display-refresh estimate, not Roblox's private internal frame counter.
- `PING` uses an ICMP probe to the detected Roblox server when available and falls back to `1.1.1.1` while no server is known. It shows `--` when ICMP is blocked.
- Performance profiles can improve consistency, but no launcher can guarantee a specific frame rate.
- The current game icon and metadata are fetched from Roblox's public services.
- The detected server IP is sent once per join to `ipwho.is` for approximate city/region/country lookup. Solar caches the result in memory and does not store it.

These limits are intentional: exact game telemetry often requires invasive hooks or injection, which Solar does not use.

## Discord Rich Presence

Discord requires every Rich Presence client to use its own application identity. Create an application in the [Discord Developer Portal](https://discord.com/developers/applications), copy its Application ID into Solar's Settings page, and upload the Solar logo as an art asset named `solar` (or change the asset key in Settings). Solar never reuses Bloxstrap's application ID or branding. The Discord desktop client must be running.

## Open in VS Code

Requirements:

- Windows 10 or 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- VS Code with the C# Dev Kit extension (recommended)

```powershell
git clone <your-repository-url>
cd "Solar Launcher"
code .
```

Press `Ctrl+Shift+B` for the default build task, or run:

```powershell
.\scripts\build.ps1
dotnet run --project .\src\SolarLauncher\SolarLauncher.csproj
```

## Publish and install

For a packaged release, run `SolarLauncherSetup.exe`. It is a normal Windows setup wizard with Welcome, install options, progress, and Finish pages. It embeds the complete launcher, updates the existing installation, removes old Solar shortcuts, and registers one unversioned **Solar Launcher** entry—no command or PowerShell file is required.

From the source tree, you can instead run:

```powershell
.\scripts\publish.ps1
.\scripts\install.ps1
```

The self-contained Windows x64 app is written to `artifacts\publish\win-x64`, and the standalone installer is written to `artifacts\setup\win-x64\SolarLauncherSetup.exe`. Installation copies Solar below Local AppData and opens the personalization wizard after the Windows install finishes. Administrator rights are not required.

Local builds are unsigned, so Windows SmartScreen may show an unknown-publisher warning. Sign public GitHub releases with a trusted code-signing certificate.

## FastFlag policy

Roblox introduced a local FastFlag allowlist in September 2025. Flags outside that list are ignored, and Roblox can change the list without warning. Solar's built-in profiles are limited to rendering/cosmetic keys from the published allowlist. Custom JSON remains available with a warning for keys outside that list.

Solar never writes `IxpSettings.json`, modifies Roblox binaries, or includes physics, networking, hitbox, UI-hiding, or automation flags.

## Project map

```text
src/SolarLauncher/
├── Interop/       Windows APIs for focus-aware overlays and input display
├── Models/        Settings, game activity, and performance profiles
├── Services/      Roblox activity, Discord, launch, metrics, and registration
└── Views/         Setup, dashboard, launch screen, overlay, and overlay editor
scripts/           Build, publish, install, uninstall, and icon generation
docs/              Architecture and third-party notices
```

## Trademark and affiliation

Solar Launcher is not affiliated with or endorsed by Roblox Corporation. Roblox is a trademark of Roblox Corporation. The Solar logo in this repository was supplied by the project owner.

## License

MIT. See [LICENSE](LICENSE).
