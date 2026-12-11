# Mini Dashboard

A compact Windows desktop widget/dashboard built with C# and WPF on .NET 8. Designed to be dragged to a secondary monitor and used daily.

## Features

- MVVM architecture using CommunityToolkit.Mvvm
- Modern dark-themed borderless window
- Custom draggable header (DragMove)
- Pin/Always-on-Top toggle
- Minimize to system tray
- Multi-monitor position persistence via settings.json in AppData
- DPI-aware (PerMonitorV2) via app.manifest
- Three tabs: Info, Tasks, Relax

## Run

``dotnet run``
