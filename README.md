# Beyond Head Tracker

Use a Bigscreen Beyond 2 to look around in flat-screen games that support
[opentrack](https://github.com/opentrack/opentrack). This unofficial Windows app
reads headset rotation over USB and sends yaw, pitch and roll to opentrack on the same PC.

**Windows 11 · Public beta · English and Japanese UI · MIT**

## Downloads

Open **Releases** on this repository and expand **Assets** under **v0.9 beta**.

| File | Contents |
| --- | --- |
| `BeyondHeadTracker_v0.9_beta_Windows.zip` | Portable Windows app, English instructions and license |
| `BeyondHeadTracker_v0.9_beta_JA.pdf` | Optional Japanese user guide |

Choose the Windows ZIP to run the app. GitHub's automatic source archives are for developers.
No Python, SteamVR, base stations or installer are required for this bridge.
The headset's desktop display and game integration still need their own software.

## First run

1. Extract the Windows ZIP. Close any previous tracker bridge and HID test utilities.
2. Start the official Beyond 3DoF mode if you use its virtual desktop.
3. In opentrack, select **UDP over network** as input, set port **4242**, select
   the output supported by your game, and click **Start**.
4. Rest the headset on a stable desk and launch **BeyondHeadTracker.exe**.
   Leave it still for about two seconds. Wait for **Still** or **Tracking**.
5. Put on the headset, face forward and press the main **/ ?** key.
   Turn your head and check the input in opentrack. Invert individual axes there if needed.

The app sends only rotation. The three position channels stay at zero.
A game that requires SteamVR for other reasons may still need it.

## Controls and drift

- **Recenter** changes the forward reference for the bridge. The official desktop
  has its own recenter command, usually **Ctrl + Alt + Home**.
- The shortcut works in the background. The game can also receive that key.
  Choose another key or **OFF** if it conflicts. The numeric keypad slash is separate.
- The language button switches between English and Japanese. **Hide to tray**
  keeps tracking active. Double-click the tray icon to restore or right-click to exit.
- If the view drifts, rest the headset on a stable desk for **5–6 seconds**.
  Avoid desk vibrations. Put it back on and recenter. Repeat after warming up if needed.
  A gyro alone cannot provide an absolute heading. Some yaw drift is expected.
- **Gyro bias** shows the current correction in sensor units (LSB). Normal updates
  do not increment **Recoveries**. A difference of at least 8 LSB across the three
  axes requires roughly four additional seconds of stable readings and other checks.
  A very slow, steady turn can resemble a stationary bias.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Looking for headset | Check the USB connection, close competing readers and reconnect. Leave the headset still after reconnecting. |
| Stuck calibrating | Rest the headset on a rigid surface away from typing and vibration. |
| Sending but no in-game movement | Check opentrack's input, port and game output. Sending confirms only local UDP transmission. |
| Drift persists | Restart the bridge with the headset stationary, then recenter after putting it on. |
| No window | Check the system tray. Only one copy runs per session. |

## Compatibility and privacy

Tested on one Beyond 2 setup with Windows 11. Other units, firmware versions
and simultaneous Watchman devices need testing. The app uses the first matching
28DE:2300 interface with valid 0x20 reports. The beta executable is unsigned.

The app opens the HID interface for reading only. It does not modify headset
firmware or the official calibration files. It sends six little-endian doubles
to 127.0.0.1 on UDP port 4242. Only language and shortcut preferences persist in
`%LOCALAPPDATA%\BeyondHeadTracker\prefs.txt`. Delete that file with the app closed
to reset preferences. The app has no telemetry.

## Feedback and source

Open an issue with your headset model, Windows version, app version, opentrack
settings, symptoms and steps to reproduce. Remove serial numbers and personal
paths from screenshots. Feedback from other Beyond 2 units is especially helpful.

To build from the repository, run `src\build.cmd` on Windows with the .NET
Framework C# compiler. The script creates the app and runs synthetic tests in
`src`. No personal sensor recordings are included.

[MIT license](LICENSE). Independent project, unaffiliated with Bigscreen or opentrack.
