# Mini Dashboard

A compact Windows desktop widget/dashboard built with C# and WPF on .NET 10. Designed to be dragged to a secondary monitor and used daily.

## Features

- MVVM architecture using CommunityToolkit.Mvvm
- Borderless window with 8 theme presets (5 dark, 3 light) and adjustable background opacity (20-100%), with live preview in Settings
- Custom draggable TitleBar: Settings, Pin (always on top), Minimize to system tray, Maximize/Restore
- Two layout modes, chọn trong Settings:
  - **Pane**: one or two panes (vertical or horizontal split); each pane shows a widget picked from a dropdown
  - **Board**: multiple widgets at once, laid out as Pinterest-style masonry columns; drag the "⋮⋮" handle to reorder (a dashed placeholder shows where it will drop), drag the bottom edge of a card to resize it (snaps to 30px steps), add/remove widgets with the floating "+" button, layout and sizes persist
- Widgets: Clock (số hoặc kim), Gmail Inbox, Koi Pond, Weather (34 tỉnh/thành), SysMonitor (Hệ thống); kế hoạch: todo, pomodoro, pet, garden, relax
- Gmail Inbox: read-only, auto sign-in, label picker, unread indicator, click a mail to open it in Gmail
- Window position and size persisted via settings.json in AppData (multi-monitor aware)
- Local data in SQLite
- DPI-aware (PerMonitorV2) via app.manifest

## Run

``dotnet run``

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
