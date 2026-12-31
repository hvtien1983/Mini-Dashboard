# Mini Dashboard

A compact Windows desktop widget/dashboard built with C# and WPF on .NET 10. Designed to be dragged to a secondary monitor and used daily.

## Features

- MVVM architecture using CommunityToolkit.Mvvm
- Borderless Dashboard with 10 theme presets (5 dark, 5 light), live preview in Settings
- Board layout: masonry columns, drag to reorder, resize cards, add/remove widgets
- Desktop widgets: send any card to the desktop (right-click its title), drag, resize from the bottom-right corner, position and size are remembered
- Liquid Glass for desktop widgets, simulated from your wallpaper, with adjustable clarity, panel strength and frame width
- Per-widget settings window (⚙ on the card, or right-click)
- Starts in the system tray, single instance, optional start with Windows
- Widgets: Clock, Gmail Inbox, Koi Pond, Weather, System Monitor, YouTube Audio, Vietnamese Lunar Calendar, AI Quota for Claude and Codex, Launcher, GitHub Watch, Clipboard (planned: todo, pomodoro, pet, garden, relax)
- Launcher (Mở nhanh) opens apps, files, folders, links and commands. Drop files or browser links to add buttons, drag to reorder, or open a whole group with ▶. Removing the widget keeps its groups and buttons.
- Launcher starts group members in order. Hidden commands report failures when they finish without delaying later items. Commands use your profile folder by default and require a local working directory.
- GitHub Watch (Theo dõi GitHub) shows merge-ready PRs and build results for up to 30 repositories. Install Git for Windows with Git Credential Manager, click **Đăng nhập GitHub**, then **Chọn dự án**. Tray alerts continue while hidden by default (at least five minutes between polls). Disconnecting leaves Git signed in.
- Local data in SQLite, DPI-aware (PerMonitorV2)

## Run

``dotnet run``

The app starts in the tray: double-click the icon to open the Dashboard.

For daily use, publish first, then enable **Start with Windows** from the published copy:

``dotnet publish -c Release -o D:\Apps\MiniDashboard``

## Clipboard widget

While the card exists, Clipboard listens for new copies of plain text and images, including while the Dashboard is in the tray. The default board includes the card. Pause before copying sensitive data. The widget respects opt-out flags provided by apps and cannot identify unmarked secrets. Resuming skips the current clipboard.

Click a row or press Enter to copy it again. Use the row menu to pin, rename or delete, and ＋ to create a text pin. Search ignores Vietnamese accents. Clear history keeps pins. Deletions can be undone for ten seconds.

The widget keeps 20 recent items by default and up to 100 pins. Windows DPAPI protects local files in the app data folder under `clipboard` for the current user. Removing the card keeps saved data. Turn off history persistence to keep recent items in memory only. Pins are still saved.

## Gmail widget setup

The Gmail widget needs your own Google OAuth client (the file is not in the repo).

1. In [Google Cloud Console](https://console.cloud.google.com), create a project and enable **Gmail API**.
2. Configure the OAuth consent screen: User type **External**, then add your Gmail address under **Test users**.
3. Create **Credentials > OAuth client ID** with application type **Desktop app**, then download the JSON.
4. Save it as `Resources/credentials.json`. It is copied to the output folder by the project file and listed in `.gitignore`. Never commit it.
5. Run the app and click **Sign in**. The token is stored in `%LocalAppData%\MiniDashboard\gmail-token`, and later launches sign in automatically.

Notes:

- The app only requests read-only access (`gmail.readonly`).
- While the Google Cloud app is in *Testing* mode, the token expires after about 7 days. Click **Sign in** again, or publish the app to production.
- Google shows an "unverified app" warning on first sign-in. This is expected for a personal app: choose **Advanced** and continue.

## Documentation

- `CONTEXT.md`: short project context
- `ARCHITECTURE.md`: design, database, widgets, roadmap (in Vietnamese)
