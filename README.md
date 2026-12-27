# Screen Off

Keep your Windows PC awake while the local screen is black. Choose privacy mode for remote work or turn the display off while downloads and other apps keep running.

**[Download ScreenOff.exe](https://github.com/soulrahulrk/ScreenOff/releases/latest/download/ScreenOff.exe)** · [Release notes and checksum](https://github.com/soulrahulrk/ScreenOff/releases/latest)

![Screen Off window with buttons for privacy mode and display power, plus the Ctrl + Alt + P restore shortcut](docs/screen-off.png)

The app runs as a single portable executable. It is unsigned. You can also [build it from source](#build-and-check) using the Windows .NET Framework compiler.

Designed for Windows 10 version 2004 or newer with .NET Framework 4.8. Tested on a Windows 10 laptop with traditional S3 sleep.

## Everyday use

Double-click **ScreenOff.exe** and choose one of the two buttons.

* **Start privacy mode** covers every local display in black. Typing and mouse movements leave the cover in place. Press **Ctrl + Alt + P** to restore the screen. From a remote session you can also open the app again or click the moon icon in the notification area. If another app already uses this shortcut, Screen Off will explain the conflict and leave the displays visible.
* **Turn display off** waits just over a second, then asks Windows to power down the display. Press Escape during the delay to cancel. Move the mouse, swipe the touchpad or press a key to return. If another program wakes the display without input, a black cover stays in place until input arrives. A lit LCD can still emit some light.

Both modes ask Windows to keep the computer awake until you return. Closing the lid, choosing Sleep, a critical battery, a screen saver or a Windows lock policy can still interrupt the session. A locked PC, UAC prompts and secure desktop screens are controlled by Windows.

## Privacy limits

The black window covers the desktop without blocking local input. A pointer, notifications and certain full-screen windows may still be visible. A person at the keyboard can operate the computer. Use Windows lock when access control matters.

The app asks Windows to exclude its black windows from supported capture methods so remote software can still see the desktop. Check your specific remote session before relying on it. Some remote tools may show black or stop refreshing. The app does not start a remote service. It installs no driver, scheduled task, service or startup entry and makes no permanent brightness or power-plan changes.

## Shortcuts and automation

Use these commands in PowerShell from the download folder.

| Command | Action |
| --- | --- |
| `.\ScreenOff.exe` | Open the panel, or restore the screen if a mode is active |
| `.\ScreenOff.exe --privacy` | Start privacy mode directly |
| `.\ScreenOff.exe --off` | Request display power off |
| `.\ScreenOff.exe --wake` | Restore the screen if a mode is active |

For direct access from the desktop, create a shortcut to the executable and append ` --privacy` to the shortcut target, outside the closing quote.

## Build and check

Extract this folder to a writable location. Run `build.cmd` to compile with the Windows .NET Framework C# compiler. It generates an icon and builds the single executable. Only **Screen Off.exe** needs to be copied to the desktop. To remove the app, restore the screen and delete that file.

Run `check.cmd` with the app closed to run UI, power-request and restore checks. This creates local preview images, shows a small color swatch and briefly uses the restore hotkey. It does not turn off the monitor. The live power test is separate from this suite.

## Attribution

The black overlay implementation adapts OverlayForm from [FaQxD233/ScreenOff](https://github.com/FaQxD233/ScreenOff) under the [MIT license](LICENSE). The executable contains the original notice as a resource. The virtual display driver, keyboard hooks, admin task and idle features are omitted. The panel, artwork, power fallback and restore handling are implemented for this edition.
