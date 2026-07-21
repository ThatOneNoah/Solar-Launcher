# Reference projects and third-party notices

Solar Launcher has its own UI, services, assets, and product identity. The projects below were used as technical references where noted.

## Bloxstrap

- Repository: https://github.com/bloxstraplabs/bloxstrap
- License: MIT
- Consulted for Windows bootstrapper behavior and Roblox Player log markers used to detect joins, disconnects, place IDs, and server addresses. Solar's watcher is an original, smaller implementation built around the same public client-log behavior. No Bloxstrap branding, Discord Application ID, or UI was reused.

## input-overlay

- Repository: https://github.com/univrsal/input-overlay
- License: GPL-2.0
- Consulted only for the general interaction idea of displaying keyboard and mouse state in an overlay. Solar's WPF layout and Windows hook implementation are original and do not incorporate its GPL source or assets.

## DiscordRichPresence

- Package: https://www.nuget.org/packages/DiscordRichPresence
- Source: https://github.com/Lachee/discord-rpc-csharp
- License: MIT
- Used as the Discord desktop RPC client. Users supply their own Discord Application ID and Solar image asset key.

## Platform and web APIs

Solar uses Windows and .NET 8 APIs for the UI, process discovery, global hotkey, read-only input display, and overlay behavior. It uses public Roblox metadata and thumbnail endpoints for game details and `ipwho.is` for approximate server geolocation.
