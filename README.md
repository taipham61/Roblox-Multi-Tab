<p align="center">
  <img src="src/Assets/logo_emblem.png" alt="Roblox Multi Tab Logo" width="112" />
</p>

<h1 align="center">Roblox Multi Tab</h1>

<p align="center">
  <strong>Open-source native 64-bit Windows multi-instance account manager & AFK game optimizer for Roblox.</strong><br/>
  Zero external dependencies • Portable single <code>.exe</code> • English & Tiếng Việt • Founded by <strong>taipham618</strong>
</p>

<p align="center">
  <img alt="License: MIT" src="https://img.shields.io/badge/License-MIT-38BDF8.svg" />
  <img alt="Platform: Windows x64" src="https://img.shields.io/badge/Platform-Windows%20x64-F97316.svg" />
  <img alt=".NET Framework 4.8" src="https://img.shields.io/badge/.NET%20Framework-4.8-2563EB.svg" />
  <img alt="Dependencies: Zero" src="https://img.shields.io/badge/Dependencies-Zero-22C55E.svg" />
</p>

---

## Features / Tính năng nổi bật

- **Native In-Process Multi-Instance (`x64`)**
  - Run multiple Roblox accounts simultaneously with **no Admin prompt** and **no helper `.exe`**.
  - Acquires `ROBLOX_singletonMutex` and closes `\ROBLOX_singletonEvent` directly via Windows native APIs (`NtQueryInformationProcess` + `DuplicateHandle`).
  - Automatically locks `RobloxCookies.dat` (and pauses locking cleanly during login/import) to prevent **Error 773**.
  - Window tools: **Grid**, **Cascade**, **AFK Compact Tiles (`480×300`)**, **Minimize All**, and **Close All**.
- **Game & Multi-Tab AFK Optimizer**
  - **4 Quick Presets:** `Default`, `Balanced`, `Low Multi-Tab`, `Ultra AFK` (plus automatic `Custom` state when tweaked).
  - **Real FPS Cap (`5–999 FPS`)** via `GlobalBasicSettings_13.xml` (`FramerateCap`) — compatible with Roblox's Fast Flag Allowlist.
  - Graphics controls (Shadows, Post-FX, Grass & Wind, Lowest Textures, DPI Scaling, Quality `1–10`, Renderer `D3D11`/`Vulkan`/`OpenGL`, Mute AFK Audio) with automatic snapshot & restore when unchecked.
  - Live **RAM Trimmer (`EmptyWorkingSet`)** manual/auto interval, **CPU Priority** (`Normal`/`Below Normal`/`Idle`), and safe temp/log/download **Cache Cleaner**.
- **Account Management & Smart Launching**
  - Strictly uses **Global Roblox** (never `RobloxPCVNG`) for Roblox App login & `Direct Join`.
  - Sign in via **Roblox App**, 1-Click session import, or bulk paste / drag-and-drop **`.ROBLOSECURITY` cookies**.
  - Join via **Place ID**, **Job ID**, **VIP Server Link**, **Server List**, random server shuffle, or **Follow Player**.
  - Groups, aliases, notes, search filter, hide usernames toggle, live status dots, and Robux balance check.
- **Modern Logo-Matched UI & Bilingual Support**
  - Dark slate theme with Coral → Orange & Electric Cyan accents + **Classic Light** preset.
  - Default **English** with live **English / Tiếng Việt** switching in **Settings** (no restart required).

## Security & Privacy
Read [SECURITY.md](SECURITY.md) for the complete endpoint allowlist and encryption details.
- **100% open-source (MIT)**, **no obfuscation**, **zero NuGet packages**, **zero telemetry / webhooks**.
- Accounts are stored **locally only** in `accounts.dat`, encrypted with **Windows DPAPI (`CurrentUser`)** or optional **PBKDF2-SHA256 (150,000 iterations) + AES-256-CBC + HMAC-SHA256**.
- Releases are built transparently via [GitHub Actions](.github/workflows/release.yml) with `SHA256SUMS.txt`.

## Build From Source
Requirements: Windows 10/11 (64-bit) with Visual Studio 2022/2026 (or Build Tools) supporting `.NET Framework 4.8`.

```powershell
.\build.ps1
```

Output executable: `dist\Roblox Multi Tab.exe`

*(You can also pass a custom output folder: `.\build.ps1 -OutputPath bin\x64\Release\`.)*

## License & Author
Released under the [MIT License](LICENSE).  
**Founder / Author:** `taipham618`
