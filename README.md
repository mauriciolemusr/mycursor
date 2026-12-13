# MyCursor

**A cursor you can see, in the games and apps you pick.**

No installer, no account, no network. One small file for Windows.

[![Release](https://img.shields.io/github/v/release/mauriciolemusr/mycursor)](https://github.com/mauriciolemusr/mycursor/releases/latest)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-lightgrey)
![Size](https://img.shields.io/badge/size-55%20KB-blue)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

![MyCursor](docs/hero.png)

## Why

A small pointer is easy to lose in a busy game. MyCursor puts a big, colorful one on top, only where you want it:

- **Targeted.** It shows only while a game or app from your list is in front. On the desktop and in other apps you see your normal pointer.
- **Small.** One file of about 55 KB. No installer, no admin rights, no extra downloads.
- **Easy to check.** It draws its own window. It never reads or touches the game. The whole source is about 2,000 lines of C#, and it has no network code.
- **Yours.** Ring, dot, crosshair or your own PNG. Size, color, thickness, opacity and outline are all yours to change.

## Features

- Add any game or app from a list. Albion Online is in the list by default.
- Pick the window with one click. The tool fills in the window name for you.
- Ring, dot, crosshair, or a custom PNG
- Size from 8 to 400 px, thickness, ring fill, opacity, outline
- Any color: nine presets, a color picker, or a hex code
- One switch turns the automatic cursor on or off
- Start with Windows (optional)
- Click-through: it never takes focus from the game
- A test mode that shows the cursor everywhere, so you can try it without a game
- Settings save as you change them, in a plain text file

![Shapes](docs/shapes.png)

## Install

You need **Windows 10 or 11**.

1. Download `MyCursor.exe` from the [latest release](https://github.com/mauriciolemusr/mycursor/releases/latest).
2. Double-click it. A small icon appears in the tray (click the **^** near the clock if you do not see it).
3. Start your game. Your cursor shows in the game.

Windows may show "Windows protected your PC", because the file is new and not code-signed. Click **More info**, then **Run anyway**. You can also read the source and build it yourself (see [Development](#development)).

> The game must run in **borderless or windowed mode**. A true fullscreen game can hide any overlay.

## Add a game or app

Right-click the tray icon, choose **Settings**, and open the **Games and apps** tab.

![Games and apps tab](docs/settings-games.png)

1. Click **Add...**
2. Click **Pick the window (5 seconds)**.
3. Switch to your game or app before the count ends. The tool reads the name of the window that is in front and fills it in.
4. Type a label (any name you like, it is only for your list). Click **OK**.

Untick an entry to pause it. The cursor never shows in a window that is not in the list.

**What is the window name?** It is the text in the top bar of the window, for example `Albion Online Client`. The cursor shows when the window in front has this text in its name.

- Use at least 3 letters, so one entry cannot match every window.
- If part of the name changes (a server name, a file name), keep only the fixed part. For example, use `Albion Online`, not the full title.
- You can type the name by hand instead of using "Pick the window".
- **Window class** is optional. Leave it empty unless two apps share the same name.

## Customize

Open the **Cursor** tab.

![Cursor tab](docs/settings.png)

| Option | What it does |
| --- | --- |
| Shape | Ring, dot, crosshair, or your own PNG |
| Size | 8 to 400 pixels |
| Thickness | Width of the ring band or crosshair line |
| Ring fill | How much color fills the inside of a ring |
| Opacity | 10% to 100% |
| Color | Any color, nine presets, or a hex code like `#FF3DA5` |
| Outline | A thin edge so the cursor stays visible on any background |
| Image | A PNG with a transparent background. The middle of the picture sits on your pointer. |

Changes apply at once and are saved.

The pictures in this README use a drawn mock scene. They contain no game footage.

## Turn it on or off

| Control | What it does |
| --- | --- |
| **Show my cursor automatically...** (top of the settings window) | Off means the cursor never shows. The app keeps running. |
| **Cursor on** (tray menu) | The same switch, from the tray |
| **Start with Windows** | Starts the tray app when you sign in |
| **Test mode** | Shows the cursor in every window |
| **Exit** (tray menu) | Closes the app |

## How it works

Every 8 ms, while a game or app from your list is in front, the program reads the pointer position and moves its own small window there. That is all.

To know which window is in front, it reads the **name (title) and class of the foreground window**. It reads window text only. It never looks up which process owns the window.

It does **not**:

- open or read any game process or its memory
- inject a DLL or hook any function
- read or change the game's graphics
- send or fake any mouse or keyboard input
- touch any anti-cheat
- connect to the internet

You can check this. The calls that read the pointer and draw the window are in [`src/Native.cs`](src/Native.cs). Two small extras: [`src/Startup.cs`](src/Startup.cs) writes one value in your own registry (only when you turn on "Start with Windows"), and the "About / GitHub" menu item opens this page in your browser.

## Read this first: your game's rules

Some game makers ban overlays and tools that change how the game looks. For example, the makers of **Albion Online** have said in public that overlays are not allowed, and their terms of service ban software that "modifies the gaming experience". Their staff also say there is no guarantee that any third-party tool is safe.

This tool is only cosmetic. It draws in its own window and never touches the game. That is still **your risk**. The author cannot promise that any game maker will agree, and cannot promise your account will be safe.

Check the rules of each game before you add it. If you are not sure, ask the game's support. Most makers say to email them the exact tool and what it does.

## Your data

Everything stays on your computer.

| What | Where |
| --- | --- |
| Settings | `%APPDATA%\MyCursor\settings.ini` (plain text, you can edit it; delete it to reset everything) |
| Start with Windows | One value named `MyCursor` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` |

## Troubleshooting

| Problem | Fix |
| --- | --- |
| The cursor does not show in my game | Run the game in borderless or windowed mode. Check that the game is in the list and ticked. Check that **Show my cursor automatically** is on. |
| The cursor shows in the wrong window | The window name is too short. Select the entry, click **Edit**, and use more of the name. |
| The cursor stops matching after a game update or a server change | The window name changed. Edit the entry and keep only the fixed part. |
| I cannot find the tray icon | Click the **^** near the clock. Start the app again to see a message that it is running. |
| "MyCursor is already running" | Only one copy runs at a time. Use the tray icon. |
| Windows blocks the file | Click **More info**, then **Run anyway**. |
| I want to see it without a game | Turn on **Test mode** in the settings window. |

## Uninstall

1. Right-click the tray icon, turn off **Start with Windows**, then choose **Exit**.
2. Delete `MyCursor.exe`.
3. Delete the folder `%APPDATA%\MyCursor` if you want to remove your settings.

Nothing else is installed.

## Development

You need Windows 10 or 11. You do not need Visual Studio or the .NET SDK. The C# compiler that comes with Windows is enough.

```
git clone https://github.com/mauriciolemusr/mycursor.git
cd mycursor
build.cmd                                                          # writes dist\MyCursor.exe
powershell -ExecutionPolicy Bypass -File tests\app-check.ps1      # opens real windows
powershell -ExecutionPolicy Bypass -File tests\runtime-check.ps1  # overlay, switch, list, memory
dist\MyCursor.exe --shots docs                                     # rebuild the pictures in docs\
```

**Tests.** `tests/app-check.ps1` opens real windows. It checks that the cursor shows when a listed app opens and is in front, hides for any other app, shows again when you switch back, hides when the listed app closes, and shows when it opens a second time. `tests/runtime-check.ps1` checks the overlay, the switch, the list, the click-through window styles, the pointer position, memory use (about 30 MB) and a clean exit. Both pass on Windows 11, checked with Albion Online. A few checks read your real foreground window, so keep the mouse still for a moment while they run.

**Command-line options**

| Option | What it does |
| --- | --- |
| `--settings <file>` | Use another settings file |
| `--everywhere` | Show the cursor in every window |
| `--open-settings` | Open the settings window at start |
| `--tab <n>` | With `--open-settings`: 0 = Cursor, 1 = Games and apps |
| `--seconds <n>` | Quit after n seconds (for tests) |
| `--shots <folder>` | Write the README pictures and quit |
| `--export-png <file> <size>` | Save the current cursor as a PNG and quit |

## License

[MIT](LICENSE) © Mauricio Lemus

This project is not made by, or connected to, any game maker. Game names are the trademarks of their owners.
