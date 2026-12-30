# Security Policy & Transparency

## Zero External Dependencies
`Roblox Multi Tab` is written entirely from scratch in C# (`.NET Framework 4.8`, native `x64`).
- **No NuGet packages** and **no third-party DLLs**.
- **No code obfuscation** — anyone can audit the full source code or compile it locally / verify GitHub Actions release builds.
- **No telemetry, analytics, Discord webhooks, or third-party servers.**

## Network Endpoints Allowlist
The application **only** connects directly to official Roblox HTTPS endpoints:
- `https://users.roblox.com` — validate session cookie & lookup usernames/user IDs
- `https://auth.roblox.com` — request CSRF token & single-use launch authentication ticket
- `https://apis.roblox.com` — resolve Place ID → Universe ID
- `https://games.roblox.com` — fetch game name & public server list
- `https://presence.roblox.com` — refresh Online / In Game status
- `https://economy.roblox.com` — optional Robux balance check
- `https://assetgame.roblox.com` — official `PlaceLauncher.ashx` game launch parameter
- `https://api.github.com/repos/taipham61/Roblox-Multi-Tab/releases/latest` — optional notify-only update check (never downloads or executes binaries)

## Local Data Encryption
- Account tokens are stored **only locally** in `accounts.dat` next to the executable (never uploaded anywhere).
- Default encryption: **Windows DPAPI (`CurrentUser`)** with entropy.
- Optional **Master Password**: **PBKDF2-SHA256 (150,000 iterations) + AES-256-CBC + HMAC-SHA256** (Encrypt-then-MAC).
- `accounts.dat` and `settings.json` are excluded by `.gitignore` and never included in releases.

## Safe Usage Rules
- Always download binaries from the official **GitHub Releases** page of this repository (or build from source using `.\build.ps1`).
- Verify the **SHA-256** hash against `SHA256SUMS.txt` attached to each release.
- **Never share your `.ROBLOSECURITY` cookie** with anyone.

## Reporting a Vulnerability
If you discover a security issue, please contact **taipham618** privately via GitHub Security Advisories or Discord DM instead of posting sensitive details publicly.
