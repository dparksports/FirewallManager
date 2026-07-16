# 🔥 Firewall Manager

A modern, sleek **Windows Firewall management UI** built with WPF (.NET 10). Visualize, toggle, and manage your Windows Firewall rules with a beautiful dark-themed interface — powered by native PowerShell commands under the hood.

![Firewall Manager](https://img.shields.io/badge/Platform-Windows-blue?logo=windows) ![.NET](https://img.shields.io/badge/.NET-10.0-purple?logo=dotnet) ![License](https://img.shields.io/badge/License-MIT-green) ![Version](https://img.shields.io/badge/Version-1.0.0-cyan)

---

## ✨ Features

- 🔐 **Inbound & Outbound Rules** — Browse all Windows Firewall rules organized by group, with separate tabs for enabled and disabled rules
- 🔄 **Auto-Refresh** — Keeps rule lists automatically updated in the background (default: every 1 second, configurable)
- 🚀 **Launch at Login** — Optionally register the app to start automatically after user login via registry
- 🤖 **Ask AI** — Integrated Gemini AI assistant to explain firewall rules and groups in plain English
- 🎨 **Firewall Profiles** — Quickly apply preset profiles: Strict, Home/Office, Gaming/Media, or Shield Up (Block All)
- 🔁 **Toggle Rules** — Enable or disable individual rules or entire groups with one click
- 🧹 **Reset to Defaults** — Restore Windows Firewall to factory settings when needed
- 🌑 **Dark Theme** — Sleek VS Code–inspired dark UI with neon cyan accents

---

## 🖥️ Requirements

- **Windows 10 / 11**
- **.NET 10.0 Runtime** (Windows Desktop)
- **Administrator privileges** (required for reading/modifying firewall rules)

---

## 🚀 Getting Started

### Option A: Download Release
1. Go to the [Releases](../../releases) page
2. Download the latest `FirewallManager.exe`
3. Right-click → **Run as Administrator**

### Option B: Build from Source
```bash
git clone https://github.com/dparksports/FirewallManager.git
cd FirewallManager
dotnet build -c Release
# Run as Administrator:
.\bin\Release\net10.0-windows\FirewallManager.exe
```

> ⚠️ **Important**: The app requires elevation (Run as Administrator) to read and modify Windows Firewall rules.

---

## ⚙️ Settings

Access the **Settings** tab to configure:

| Setting | Description | Default |
|---------|-------------|---------|
| Launch after login | Registers app in Windows startup via registry | Off |
| Enable Auto-Refresh | Automatically refreshes rule lists in the background | On |
| Refresh Interval | How often rules are refreshed (1s, 2s, 5s, 10s, 30s) | 1 second |

---

## 🗂️ Project Structure

```
FirewallManager/
├── App.xaml / App.xaml.cs          # Application entry point
├── MainWindow.xaml / .cs           # Host window
├── Views/
│   ├── FirewallSettingsView.xaml   # Main firewall UI (rules, settings)
│   └── FirewallSettingsView.xaml.cs
├── Helpers/
│   ├── SettingsManager.cs          # Persistent app settings (JSON)
│   ├── StartupManager.cs           # Windows registry startup management
│   └── FirewallConfigManager.cs    # Rule override tracking
├── Models/
│   └── GeminiClient.cs             # Gemini AI API client
├── Services/
│   └── FirewallProfileService.cs   # Preset firewall profile logic
├── AskAiWindow.xaml / .cs          # AI chat window
└── app.manifest                    # UAC elevation manifest
```

---

## 🤖 AI Assistant

Click **Ask AI** on any rule or group (via right-click context menu) to get an explanation of what the rule does, whether it's safe to disable, and best-practice recommendations — powered by Google Gemini.

---

## 📋 Firewall Profiles

| Profile | Description |
|---------|-------------|
| Custom (Current) | No changes, keeps your current configuration |
| Strict (Public) | Blocks most inbound, allows only essential outbound |
| Home / Office | Balanced rules for trusted networks |
| Gaming / Media | Opens ports for games and media streaming |
| Shield Up | Blocks all inbound connections (maximum security) |

---

## 📄 License

MIT License — see [LICENSE](LICENSE) for details.

---

## 👤 Author

**Dan Park** — [dpark.sports@gmail.com](mailto:dpark.sports@gmail.com)

---

> Built with ❤️ using WPF, .NET 10, and PowerShell
