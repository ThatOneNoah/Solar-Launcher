# Architecture

Solar Launcher is a single WPF executable organized around small services and explicit safety boundaries.

The repository also contains `SolarLauncher.Setup`, a separate WPF setup executable. The publish script embeds a compressed self-contained Solar Launcher payload into `SolarLauncherSetup.exe`. The installer validates its per-user destination, replaces only known Solar shortcuts, registers uninstall metadata, and then opens the launcher's personalization wizard.

## Launch path

1. `RobloxLocator` scans `%LocalAppData%\Roblox\Versions` for the newest official player.
2. `FastFlagService` backs up the current `ClientAppSettings.json` and atomically writes the selected renderer profile.
3. `RobloxLaunchService` starts the discovered official `RobloxPlayerBeta.exe` directly with Roblox's app launch mode, bypassing any third-party protocol handler.
4. `LaunchSplashWindow` provides the Solar-branded handoff while the Roblox process appears.
5. `OverlayCoordinator` waits for `RobloxPlayerBeta`, tracks its foreground/minimized state, and owns the overlay, activity watcher, and Discord presence lifetime.

## Game activity path

`RobloxActivityWatcher` tails the newly created official Roblox Player log with read-only file sharing. It recognizes join, replication, server-address, leave, and disconnect entries; it does not inspect process memory or network packets. Public Roblox web endpoints provide the universe name, creator, and game icon. `ServerLocationService` performs one cached `ipwho.is` lookup for the detected server IP.

`DiscordPresenceService` only initializes when the user enables the feature and supplies their own Discord Application ID. It shares the game name and icon, approximate server location, session start time, and a game-page button, then clears presence on disconnect or process exit.

## Overlay path

The overlay is a transparent, no-activate WPF window sized to the Roblox window. Extended Windows styles make it click-through. It is shown only when the foreground process is Roblox; this naturally keeps the overlay below any application the user switches to.

The editor stores each widget's X/Y position as a normalized fraction of the usable canvas after subtracting the widget's scaled size. `OverlayLayoutMapper` applies those anchors to the live Roblox window, so right/bottom placement remains right/bottom at another resolution. It also translates the original raw-pixel settings format on first use without discarding the user's layout.

- `FpsSampler` counts desktop composition intervals through `DwmFlush`.
- `PingSampler` probes the detected Roblox server by ICMP when available, with a neutral connectivity fallback before a server is known.
- `GlobalInputService` uses read-only low-level Windows hooks while the overlay is visible. Only eight current pressed/not-pressed states are kept in memory. Nothing is logged or transmitted.

## Data and recovery

- Preferences: `%LocalAppData%\SolarLauncher\settings.json`
- Backups: `%LocalAppData%\SolarLauncher\Backups`
- Roblox settings: newest official version's `ClientSettings\ClientAppSettings.json`

The overlay-editor global hotkey is registered with Windows for the lifetime of the main launcher window. The launcher window may be hidden, but its handle remains alive so the shortcut still works.

Writes are atomic where practical, and FastFlag changes are reversible from the app.

## Explicit non-goals

- DLL or script injection
- Roblox process-memory access
- binary patching or cache poisoning
- packet inspection or modification
- macros, aim assistance, or gameplay automation
- bypassing Roblox's local FastFlag allowlist
