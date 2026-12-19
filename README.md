# DialFlip

A small, unofficial Windows utility for the Huion Kamvas 13 (Gen 3). Tap a wheel center once to switch modes immediately. No radial menu, overlay or timer. Each wheel remembers its own position while the app runs.

![Clip Studio Paint defaults with rotation and zoom on top, brush size and opacity on the bottom](layout.png)

[Download the Windows beta](https://github.com/SamiCodedFox/DialFlip/releases/tag/v0.1.1-beta)

**Upgrading from 0.1?** Exit the old app before opening the new one. Saved profiles stay as they are. For the new layout, select Clip Studio Paint, export your old profile for backup, click **Load defaults**, check **Enable this profile** and click **Save changes**. To keep your custom shortcuts, simply uncheck any unwanted rows and save.

## Quick start

1. Extract the whole ZIP. Keep the Huion driver running. Stop any older dial helper first. Run DialFlip.exe as a normal user. This community beta is unsigned. If you prefer to build it yourself, see below.
2. In Huion Tablet, choose the **Clip Studio Paint** application profile, select the tablet picture and turn **Enable Dial** off. Leave **Enable Press Key** on. Do this only for the profile you plan to use. This step stops Huion from displaying its menu.
3. In DialFlip select the same app, check **Enable this profile** and click **Save changes**. Profiles start off until you enable them.
4. Open a disposable canvas and select a brush. Turn the upper dial, press its center once, and turn again. Try the lower dial too. Minimize DialFlip to keep it running. Double-click its tray icon to reopen it. The X button exits.
5. Repeat for Photoshop only if desired. Its starter profile has zoom and brush size. Fill the remaining slots with shortcuts that work in your setup.

## Make it yours

Each checked row is a mode. Type a name, click a direction button, then press a key or chord such as Ctrl and a bracket. Esc cancels recording. A label alone does not select an action. Match both shortcuts to the ones in your drawing app. Save after editing. Turn a wheel counterclockwise for the left shortcut and clockwise for the right shortcut.

The top wheel controls the canvas view. The bottom wheel controls the brush. Each starts with two modes. To add a third or fourth mode, name a blank row, set both shortcuts, check its box and save. One enabled row locks that wheel to a single action. Zero turns that wheel off. Saving or restarting returns both wheels to the first checked row.

| Wheel | 1 | 2 | 3 | 4 |
| --- | --- | --- | --- | --- |
| Top | Rotate view | Zoom | Optional | Optional |
| Bottom | Brush size | Opacity | Optional | Optional |

The Clip Studio defaults use minus and apostrophe for rotation, Ctrl with numpad minus and plus for zoom, brackets for size, and Ctrl with brackets for opacity. They reflect one US keyboard setup. Layouts and individual shortcuts vary. Standard letters, digits, function keys, punctuation, arrows and numpad keys work with Ctrl, Alt and Shift. Use single chords. Avoid commands that could discard work or close an app. Each wheel tick sends one chord.

**Export** saves the eight rows to a shareable XML file. **Import** loads them into the editor with activation unchecked. Review every shortcut before enabling and saving. Profiles stay in %LOCALAPPDATA%\DialFlip. The utility has no network calls, telemetry, automatic startup or keyboard logging. It reads the tablet interface and dispatches shortcuts to the active supported main window. Avoid turning the wheel while typing inside the drawing app.

## Troubleshooting and removal

- Menu still visible or actions doubled? Verify the selected Huion profile matches the running drawing app, and stop any other wheel utility.
- No response? Check the connected indicator, profile switch and tray Pause setting. Save, focus the main canvas and release all modifiers, pen buttons and mouse buttons. Test the shortcut on your keyboard. Both programs should run at normal privilege. If you reconnect the tablet, allow a few seconds or reopen DialFlip.
- Hover over the tray icon after switching modes to see the mode names. Right-click to pause or exit. Pausing stops shortcuts but does not restore Huion's menu.
- To undo setup, exit DialFlip and turn **Enable Dial** back on in each affected Huion profile. You can then remove the extracted folder and optionally your saved settings.

## Compatibility and development

0.1.1 beta. Windows x64 with .NET Framework 4.8 and the Huion driver. No Python, installer or admin rights required. The device filter is limited to USB VID 256C, PID 2008, MI 00, collection 01. This ID may be shared by different models. Only the Kamvas 13 (Gen 3) was used for development. Use one matching device at a time. Photoshop mappings are experimental. This is an independent project with no affiliation with Huion, CELSYS or Adobe.

From the source directory run build.cmd to compile DialFlip.exe using the Windows .NET Framework C# compiler. Run test.cmd for offline tests or test.cmd --device to probe the tablet without sending keystrokes. DialFlip.exe --preview displays an example without listening to the tablet. Icon.cs is optional source for the bundled icon. No third-party libraries are needed.

For bug reports include the tablet model, driver version, drawing app, keyboard layout, enabled slots and steps to reproduce. Please omit serial numbers, artwork and personal paths. Contributions welcome under the MIT license.
