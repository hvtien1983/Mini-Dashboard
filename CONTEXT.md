# Project Context

## Goal
Mini-dashboard/widget for Windows, draggable to secondary monitor, daily use.

## Architecture
- .NET 8 WPF, MVVM with CommunityToolkit.Mvvm
- Folders: Models, ViewModels, Views, Services, Controls, Widgets, Helpers, Resources
- DPI-aware PerMonitorV2 via app.manifest

## MainWindow
- 360x540 default, resizable, MinWidth/MinHeight
- WindowStyle=None, AllowsTransparency=True, dark mode default
- Custom header with DragMove
- Buttons: Pin (Topmost), Minimize to tray, Close

## WindowStateService
- Saves Left/Top/Width/Height/Topmost to settings.json in AppData
- Restores on startup; bounds check falls back to primary screen center

## Tabs
1. Info - digital clock, date, CPU/RAM stats
2. Tasks - todo list (add/complete/delete, JSON persistence) + Pomodoro timer
3. Relax - placeholder for mini-games / audio player

## NuGet
- CommunityToolkit.Mvvm 8.3.2
- Hardcodet.NotifyIcon.Wpf 2.0.1

