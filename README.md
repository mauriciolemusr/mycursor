# MyCursor

A big, colorful cursor for the games you pick, on Windows. It shows **only while one of your games is in front**. On the desktop and in other apps, you see your normal pointer.

![Default cursor](docs/hero.png)

- One small file (about 50 KB). No installer, no admin rights, no extra downloads.
- Add any game or app from a list. Albion Online is in the list by default.
- Pick a ring, dot, crosshair or your own PNG. Change size, color, thickness, opacity and outline.
- One switch turns the automatic cursor on or off. Another starts it with Windows.
- Click-through. It never takes focus from the game.

## Install

1. Download `MyCursor.exe` from the [latest release](https://github.com/mauriciolemusr/mycursor/releases/latest).
2. Double-click it. A small icon appears in the tray (click the **^** near the clock if you do not see it).
3. Start your game. Your new cursor shows in the game.

Windows may say "Windows protected your PC" because the file is new and not code-signed. Click **More info**, then **Run anyway**. You can also read the source and build it yourself (below).

The game must run in **borderless or windowed mode**. A true fullscreen game can hide any overlay.

## Add your games and apps

Open the settings (right-click the tray icon, then **Settings**), and go to the **Games and apps** tab.

![Games and apps tab](docs/settings-games.png)

1. Click **Add a game...**
2. Click **Pick the window (5 seconds)**.
3. Switch to your game before the count ends. The tool reads the window title and class and fills them in.
4. Shorten the title if part of it changes (for example a server name). Click **OK**.

Untick a game to pause it. The cursor never shows in an app that is not in the list.

## Turn it on or off

- **Show my cursor automatically when a game from the list is in front** (top of the settings window, and **Cursor on** in the tray menu). Off means the cursor never shows, and the app keeps running.
- **Start with Windows** starts the tray app when you sign in.
- **Test mode** shows the cursor in every window, so you can see it without a game.

## Customize

![Cursor tab](docs/settings.png)

| Option | What it does |
|---|---|
| Shape | Ring, dot, crosshair, or your own PNG |
| Size | 8 to 400 pixels |
| Thickness | Width of the ring band or crosshair line |
| Ring fill | How much color fills the inside of a ring |
| Opacity | 10% to 100% |
| Color | Any color, nine presets, or a hex code like `#FF3DA5` |
| Outline | A thin edge so the cursor stays visible on any background |
| Image | A PNG with a transparent background. The middle of the picture sits on your pointer. |

Changes apply at once and are saved.

![Shapes](docs/shapes.png)

The pictures use a drawn mock scene. They do not contain any game footage.

## How it works

Every 8 ms, while a game from your list is in front, the program reads the pointer position and moves its own small window there. That is all.

To know which game is in front, it reads the **class and title of the foreground window**. It reads window text only. It never looks up which process owns the window.

It does **not**:

- open or read any game process or its memory
- inject a DLL or hook any function
- read or change the game's graphics
- send or fake any mouse or keyboard input
- touch any anti-cheat
- connect to the internet (the program has no network code)

You can check this. The whole program is in `src/`, about 2,000 lines. The calls that read the pointer and draw the window are in `src/Native.cs`. Two small extras: `src/Startup.cs` writes one value in your own registry (only when you turn on "Start with Windows"), and the "About / GitHub" menu item opens this page in your browser.

## Tested

The test `tests/app-check.ps1` opens real windows and checks that the cursor shows when a listed app opens and is in front, hides for any other app, shows again when you switch back, hides when the listed app closes, and shows when it opens a second time. `tests/runtime-check.ps1` checks the overlay, the switch, the list, click-through, pointer position, memory (about 30 MB) and a clean exit. Both pass. Checked on Windows 11 with Albion Online.

## Read this first: your game's rules

Some game makers ban overlays and tools that change how the game looks. For example, the makers of **Albion Online** have said in public that overlays are not allowed, and their terms of service ban software that "modifies the gaming experience". Their staff also say there is no guarantee that any third-party tool is safe.

This tool is only cosmetic. It draws in its own window and never touches the game. That is still **your risk**. The author cannot promise that any game maker will agree, and cannot promise your account will be safe.

Check the rules of each game before you add it. If you are not sure, ask the game's support. Most makers say to email them the exact tool and what it does.

This project is not made by, or connected to, any game maker. Game names are the trademarks of their owners.

## Settings file

Saved in `%APPDATA%\MyCursor\settings.ini`. It is plain text, and you can edit it. Delete it to reset everything.

## Uninstall

1. Right-click the tray icon, turn off **Start with Windows**, then choose **Exit**.
2. Delete `MyCursor.exe`.
3. Delete the folder `%APPDATA%\MyCursor` if you want to remove your settings.

Nothing else is installed.

## Build from source

You need Windows 10 or 11. You do not need Visual Studio or the .NET SDK. The C# compiler that comes with Windows is enough.

```
build.cmd
```

This writes `dist\MyCursor.exe`. To check it, run:

```
powershell -ExecutionPolicy Bypass -File tests\runtime-check.ps1
```

The check starts the program several times with temporary settings. It tests: the overlay window, that the on/off switch and the games list decide what shows, the click-through window styles, that the cursor sits on the pointer, memory use, and a clean exit. A few checks look at your real foreground window. Keep the mouse still for a moment while it runs.

Command-line options:

| Option | What it does |
|---|---|
| `--settings <file>` | Use another settings file |
| `--everywhere` | Show the cursor in every window |
| `--open-settings` | Open the settings window at start |
| `--tab <n>` | With `--open-settings`: 0 = Cursor, 1 = Games and apps |
| `--seconds <n>` | Quit after n seconds (for tests) |
| `--shots <folder>` | Write the README pictures and quit |
| `--export-png <file> <size>` | Save the current cursor as a PNG and quit |

## License

MIT. See [LICENSE](LICENSE).
