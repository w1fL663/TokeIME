# TokeIME

Official TokeIME build with an English user interface.

TokeIME is a Windows tray utility that blocks selected keyboard shortcuts while a configured program is in the foreground. It can block input-method switching shortcuts or any custom shortcut you define.

## Features

- Automatic shortcut blocking when a configured program is in the foreground
- Add currently running programs from an icon list
- Desktop search for shortcuts and EXEs, including desktop folders
- Custom blocked shortcuts with direct key capture, including Tab
- Independent system-wide swaps for Ctrl, Alt, CapsLk, Tab and Shift, each with direct key capture
- Optional prompt when a new program opens (off by default)
- No DLL injection and no network access

## Run

```text
TokeIME.exe
```

Manual launch opens Settings. Use `--startup` for a silent tray-only launch.

## Configuration

Configuration directory:

```text
%APPDATA%\TokeIME\config.json
```

The Windows startup entry is stored as `TokeIME`.

## Build

From this folder (exit any running TokeIME first; the build writes `TokeIME.exe` directly):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Permissions

- TokeIME starts with normal user privileges by default, so launching it and starting it at sign-in do not show a UAC prompt.
- If the target program runs as administrator, TokeIME may not be able to block its shortcuts or deliver key swaps into it unless TokeIME is elevated as well. In that case, right-click the tray icon and choose "Restart as Administrator..." and confirm the UAC prompt. The elevated instance replaces the running one; cancelling the prompt keeps the current instance running.
- "Start with Windows" always launches TokeIME with normal privileges. After signing in, use "Restart as Administrator..." from the tray menu if you need to block or swap keys in an elevated program.
- If a TokeIME instance is already running, right-clicking the EXE and choosing "Run as administrator" only activates the existing instance. Use the tray menu item or exit TokeIME first.

## Notes

- Added programs and custom shortcuts are stored locally.
- It is recommended to use Add Running and Desktop Search, which are more accurate.
- Blocked shortcuts are swallowed before they reach the foreground program, so game actions bound to the same combinations will not trigger either. Uncheck conflicting defaults, remove custom shortcuts, or rebind them in-game.
- Custom shortcuts support Ctrl, Alt and Shift only; the Win modifier and F1–F24 are not supported. Win+Space is not a default option.
- Foreground changes are handled through the Windows foreground event for an immediate lock update; the 400 ms timer remains as a fallback.
- Desktop Search uses the icon file and index saved in the shortcut's "Change Icon" settings when present; otherwise it uses the target EXE icon. Microsoft Store apps use their package logo assets.
- "Add Running" only detects processes that currently have a visible main window: the window must be shown normally and not minimized, hidden, or cloaked by Windows. Background or tray-only programs without a visible window will not appear in the list; open their window first or use Desktop Search instead.
- Programs running as administrator also require TokeIME to be running as administrator (use "Restart as Administrator..." from the tray menu). Otherwise Add Running may not list the program properly, and shortcut blocking and key swaps may not take effect on it.
- The Chinese and English builds share the same configuration file and single-instance lock, so run only one of them at a time.

## How hard shortcut blocking works

"Hard blocking" does not simulate another key and does not switch the input method to English. TokeIME inspects each keystroke in a `WH_KEYBOARD_LL` low-level keyboard hook. When "Enable TokeIME" is checked, the foreground program is in the auto-lock list, and the key matches an enabled default shortcut (`Ctrl+Shift`, `Alt+Shift`, `Ctrl+Space`) or a custom shortcut, the hook returns `1` to drop the keystroke from the system input chain. The defaults are matched using the current system Ctrl/Alt state; custom shortcuts use modifier state tracked by the hook. TokeIME also remembers the blocked key and swallows its key-up event, so the target program does not receive a stray key-up caused by the missing key-down. The blocked shortcut never reaches the game or other program and does not trigger the input method. If a game uses the same combination, that action will not fire either; rebind it in the game or disable the conflicting item in TokeIME.

## Key swaps and why you must rebind in game

The "Key Swaps" section lists Ctrl, Alt, CapsLk, Tab and Shift. Each key can have its own independent one-to-one swap:

- Click a key to open the capture popup and press its partner key. For example, click Ctrl then press F1 to get `Ctrl ↔ F1`, or click Alt then press Q to get `Alt ↔ Q`.
- Each key can be in only one swap. A key already used by another swap shows a conflict message; unsupported keys show "This key is not supported." Press the source key again or click Cancel to abort.
- Click a configured key again to clear that pair, or click "Clear All" to remove every swap.
- Targets include Ctrl, Alt, CapsLk, Tab, Shift, Esc, Space, Enter, Backspace, Insert, Delete, Home, End, Page Up, Page Down, arrow keys, A–Z, 0–9 and F1–F12.
- Click Save to apply. `Ctrl ↔ F1` sends F1 when you press Ctrl and Ctrl when you press F1. With `CapsLk ↔ F1`, Caps Lock sends F1 without toggling the Caps Lock state or triggering the input method, and F1 sends Caps Lock and keeps the toggle function.
- Swaps take effect system-wide while TokeIME is running, regardless of "Enable TokeIME" or the program list. Exiting TokeIME or clearing a pair restores the original keys.

Key swaps happen at the system input layer: the hook swallows the physical key and injects the other key in the pair with `keybd_event`. Injected events carry TokeIME's own marker, so the hook skips them and does not swap them again. Programs only see the replacement key; they do not know which physical key you pressed. TokeIME never edits game or application key-binding files.

Game and application bindings name the key the program receives, not the physical key you press. With `Ctrl ↔ F1`:

- To trigger an action by pressing physical Ctrl, bind that action to F1 in the game/application (physical Ctrl sends F1).
- To trigger an action by pressing physical F1, bind that action to Ctrl in the game/application (physical F1 sends Ctrl).

The same rule applies to `CapsLk ↔ F1`: an action you want to trigger by pressing the physical Caps Lock key must be bound to F1 in the game. Change the bindings in the application's or game's own control settings; TokeIME does not rewrite your existing bindings.
