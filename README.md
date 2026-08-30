<p align="center">
  <img src="src/app.ico" width="100" alt="MoysBrowser Logo"/>
</p>

<h1 align="center">MoysBrowser</h1>

<p align="center">
  <b>Gaming Browser</b> — blazing fast, ultra lightweight, built for gamers on any hardware
</p>

<p align="center">
  <a href="https://github.com/mousrobys/MoysBrowser/releases"><img src="https://img.shields.io/badge/ downloads-1.0.0-green?logo=windows" alt="Download"/></a>
  <img src="https://img.shields.io/github/license/mousrobys/MoysBrowser?color=4f9dff" alt="License"/>
  <img src="https://img.shields.io/badge/platform-Windows%20x64-0078d4?logo=windows" alt="Platform"/>
  <img src="https://img.shields.io/badge/.NET-8.0-purple?logo=dotnet" alt=".NET 8"/>
  <img src="https://img.shields.io/badge/WebView2-Chromium-09954d" alt="Chromium"/>
</p>

<p align="center">
  <a href="https://github.com/mousrobys/MoysBrowser/releases/latest">Download Latest Release</a>
</p>

---

## What is MoysBrowser?

**MoysBrowser** is a custom gaming browser built from scratch using **C# + WinForms + WebView2 (Chromium)**. It's designed to be **ultra lightweight** — perfect for weak PCs, laptops, and budget hardware — while still packing features that gamers actually need.

> *"Your browser shouldn't eat more RAM than your game."*

---

## Features

### Core
- **Chromium Engine** — full WebView2/Chromium rendering, supports all modern web standards
- **Tab System** — open, close, switch between tabs with keyboard shortcuts (Ctrl+T, Ctrl+W)
- **Address Bar** — auto-detects URLs vs search queries, supports multiple search engines
- **Multi-Search** — Google, Yandex, Bing, DuckDuckGo, Brave — switch instantly
- **Bookmarks** — save and manage your favorite sites
- **History** — automatic visit history with timestamps
- **Downloads** — file download tracking with progress display
- **Custom Start Page** — add your own quick-access sites to the home screen

### Gaming
- **Game Mode** — elevates process priority to Above Normal for smoother gameplay while browsing
- **FPS Overlay** — real-time frames-per-second counter injected into every page
- **RAM Boost** — one-click memory cleanup across all tabs
- **Game Mode Overlay** — visual indicator when Game Mode is active

### Performance
- **CPU/RAM Monitor** — live resource usage display in the toolbar
- **Eco Mode** — low-resource mode for very old devices
- **Process Priority Control** — dynamic priority adjustment
- **Lightweight UI** — native WinForms, no Electron bloat

### Privacy & Comfort
- **Ad Blocker** — built-in host-based ad/tracker blocking
- **Dark Mode for All Sites** — forces dark theme on every website via CSS injection
- **VPN Indicator** — visual VPN status (demo mode)
- **Custom Background** — choose from multiple dark background colors

### UI/UX
- **Full Dark Theme** — designed from ground up in black/green gaming aesthetic
- **Custom Titlebar** — frameless window with drag-to-move
- **Accent Colors** — 6 gaming accent colors (green, blue, red, yellow, purple, orange)
- **Sidebar Navigation** — quick access to bookmarks, history, downloads, settings
- **Context Menu** — screenshot, scroll to top, mute media
- **Toast Notifications** — non-intrusive feedback messages

---

## System Requirements

| Component | Requirement |
|-----------|-------------|
| OS | Windows 10/11 x64 |
| Runtime | .NET 8.0 Desktop Runtime (included in self-contained build) |
| WebView2 | Microsoft Edge WebView2 Runtime (usually pre-installed on Win 10/11) |
| RAM | 200 MB minimum |
| Disk | 200 MB |

---

## Download

Download the latest release from the [Releases page](https://github.com/mousrobys/MoysBrowser/releases/latest):

- **MoysBrowser.exe** — self-contained build (~180 MB), no installation required
- **Source Code** — .zip / .tar.gz of the full source

Just run the `.exe` — no install wizard needed.

---

## Building from Source

**Prerequisites:**
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10/11 x64

```bash
# Clone
git clone https://github.com/mousrobys/MoysBrowser.git
cd MoysBrowser

# Build
cd src
dotnet build -c Release

# Publish (self-contained)
dotnet publish -c Release -r win-x64 --self-contained true -o ../publish
```

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Language | C# 12 |
| Runtime | .NET 8.0 |
| UI | WinForms (native) |
| Browser Engine | Microsoft WebView2 (Chromium) |
| Ad Blocking | Custom host-based filter |
| FPS Counter | Injected JS + requestAnimationFrame |
| Settings | JSON (local %LOCALAPPDATA%) |

---

## Project Structure

```
MoysBrowser/
├── src/
│   ├── MainForm.cs          # Main form, UI, navigation, all features
│   ├── Settings.cs          # AppSettings, Bookmarks, History, Downloads
│   ├── Program.cs           # Entry point, high DPI config
│   ├── Perf.cs              # CPU/RAM monitoring, memory boost
│   ├── AdBlock.cs           # Host-based ad/tracker blocking
│   ├── SearchEngines.cs     # Google, Yandex, Bing, DuckDuckGo, Brave
│   ├── assets/
│   │   ├── start.html       # Start page (search, dials, perf monitor)
│   │   └── settings.html    # Settings page (full UI)
│   ├── app.ico              # App icon
│   └── MoysBrowser.csproj   # Project file
├── LICENSE                  # MIT License
├── README.md                # This file
└── .gitignore
```

---

## Changelog

### v1.0.0 (August 2026) — Initial Release

**Browser Core**
- Custom Chromium-based browser built from scratch
- Multi-tab system with visual tab strip
- Address bar with URL detection and search engine switching
- 5 search engines: Google, Yandex, Bing, DuckDuckGo, Brave
- Bookmarks system (add, view, navigate, delete)
- Visit history with timestamps
- File download tracking
- Custom quick-access sites on start page
- Keyboard shortcuts: Ctrl+T, Ctrl+W, Ctrl+L, F5, Alt+Home

**Gaming Features**
- Game Mode — process priority boost + visual overlay
- FPS overlay — real-time frame counter via JS injection
- RAM Boost — one-click memory cleanup
- CPU/RAM live monitor in toolbar

**Privacy & Performance**
- Built-in ad blocker (host-based filter list)
- Dark mode CSS injection for all websites
- Eco Mode for low-resource devices
- Process priority control

**UI/UX**
- Full dark theme (black/green gaming aesthetic)
- Custom frameless titlebar with drag support
- 6 accent colors (green, blue, red, yellow, purple, orange)
- Sidebar with icon tooltips
- Toast notification system
- Screenshot, mute media, scroll-to-top actions
- Custom background color selection
- Responsive tab strip with active tab highlighting

**Settings**
- Live settings page (HTML-based)
- Instant apply for all settings
- JSON persistence in %LOCALAPPDATA%
- Window position/size save/restore

---

## License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file.

---

## Author

Created by **MoysBrowser Team**

<p align="center">
  <sub>Built with passion for gaming. Optimized for everyone.</sub>
</p>
