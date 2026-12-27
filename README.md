# Screen Off

One button turns the local Windows screen black while the computer keeps running. Click the same button remotely or press **Ctrl + Alt + P** to bring the display back. The app stays open for the next toggle.

**[Download ScreenOff.exe](https://github.com/soulrahulrk/ScreenOff/releases/latest/download/ScreenOff.exe)** · [Release notes and checksum](https://github.com/soulrahulrk/ScreenOff/releases/latest)

![Screen Off window showing the single Turn display off button and Ctrl + Alt + P shortcut](docs/screen-off.png)

## Use it

1. Run **ScreenOff.exe**. No installation or administrator privileges are needed.
2. Click **Turn display off**. The app covers local monitors, including the taskbar area, in black. Mouse movement, typing and ordinary clicks leave the cover in place.
3. Press **Ctrl + Alt + P** or click **Turn display on** in a compatible remote session. The window stays open. The same shortcut also works when minimized.

Reopening the executable brings up the existing window without changing the display state. Use the minimize button to get the panel out of the way. Closing the app removes its covers, releases the shortcut and restores the usual idle behavior. If another app uses the shortcut, Screen Off will keep the display visible until the key combination is free.

## How it works

The cover is a full-screen, click-through black window on each monitor. Screen Off uses the Windows shell's full-screen indication and checks whether other windows have moved above the cover. It leaves the taskbar settings unchanged and asks Windows to keep the computer awake while the covers are active.

The cover stays black even if a mouse or remote session would normally wake the display. An LCD backlight can remain on. The app does not cut power to the panel or change your brightness.

Windows is asked to leave the covers out of supported screen capture methods. Remote software that honors that request can show the desktop and the toggle. Other capture methods may show black. Check your remote client first. The app provides no remote access service.

**The screen remains unlocked.** Local clicks and keystrokes still reach your apps. The pointer, secure Windows prompts, the Start menu or certain special windows may still appear. Use Windows lock when you need to restrict access. Closing the lid, choosing Sleep, low battery or a Windows lock policy can still interrupt work.

## Build and check

Designed for Windows 10 version 2004 or newer with .NET Framework 4.8. Tested on Windows 10. The portable executable is unsigned.

Download the source, extract it to a writable folder and run `build.cmd`. The script uses the Windows .NET Framework C# compiler to build the icon and **Screen Off.exe**.

Close Screen Off before running `check.cmd`. The checks show small test windows, temporarily register the shortcut and generate previews. They exercise both directions of the toggle, monitor changes, input pass-through, taskbar coverage, power requests and cleanup. They do not black out the full screen.

## Attribution

The black overlay implementation adapts OverlayForm from [FaQxD233/ScreenOff](https://github.com/FaQxD233/ScreenOff) under the [MIT license](LICENSE). The executable contains the original notice. This edition uses no virtual display driver, keyboard hooks, scheduled task or startup entry.
