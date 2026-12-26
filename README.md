# Soft Horizon

> **AI disclosure**  
> Soft Horizon, including its code, user interface, and documentation, was generated using **ChatGPT**.
>
> Austint30 made this while playing Microsoft Flight Simulator 2024, with ChatGPT coding in the background.

Soften sudden cockpit movement in **Microsoft Flight Simulator 2024** on Windows. Fly on a monitor or in VR. The view follows your turns and banks while taking some of the shake out of turbulence.

This solves a problem that I've had with MSFS for years, and basically any other flight simulator for that matter. It feels great up until you start hitting some turbulence or major wind gusts. The, your view starts getting jerked around. In real life, your head would've preserved its momentum and kept looking straight through the turbulence while the aircraft moved around you. This is especially much more immersive in VR as it better simulates you head's physics. Thanks to ChatGPT, I've been able to finally build a solution to this! I coded this entirely while flying in MSFS 2024 and used voice dictation to prompt ChatGPT. It's pretty fascinating what AI can do nowadays.

**Microsoft Flight Simulator 2020** has not been tested with Soft Horizon. I can’t guarantee that it will work with that version.

![Side-by-side cockpit views. On the left the horizon rocks with each bump. On the right the horizon moves less and the cockpit shifts slightly.](docs/comparison.gif)

**Watch the horizon and the top of the dashboard.** Both sides hit the same bumps. On the right, Soft Horizon lets the cockpit move a little around you while the view outside stays steadier.

## Start flying

1. [Open the download page](https://github.com/Austint30/SoftHorizon/releases/tag/v0.1) and select **SoftHorizon.exe** under **Assets**. Save it somewhere easy to find, like your Desktop.
2. Double-click **SoftHorizon.exe**. It runs on its own. You can leave the simulator’s Community folder alone.
3. Start a flight, sit in the pilot seat and unpause. Select **Turn on smoothing** or press **Ctrl + Alt + F12**.
4. Minimize the app and fly. Press the same shortcut to turn smoothing off again.

![Soft Horizon ready for a flight with smoothing at 55% and small bumps at 75%](docs/start.png)

The app follows your Windows color preference.

## Find Soft Horizon while flying

By default, clicking **X** or minimizing keeps Soft Horizon running in the Windows system tray. Your shortcut still works. Look beside the clock or click the little arrow to show hidden icons. A green dot means smoothing is active.

Double-click the icon to reopen the window. Right-click it to switch smoothing on or off, change these options, or choose **Exit Soft Horizon** to quit and return camera control to the simulator.

- **Minimize to tray** is on by default. Uncheck it if you prefer **X** to quit.
- **Start with Windows** is optional. Save the app where you plan to keep it before turning this on. Smoothing always starts off.

## Find a comfortable setting

Start with **55% Strength** and **75% Small bumps**. Try one change at a time.

| What you notice | What to try |
| --- | --- |
| The cockpit moves too much around you | Lower **Strength** to 35%. |
| Small, quick bumps still shake the view | Raise **Small bumps** to 90%. |
| Quick vibrations feel worse | Lower **Small bumps** to 35% or try 0%. |

### Change the shortcut

Select **Change**, then press your new keys together. Try **Ctrl + Shift + F9** if those keys are free. Choose a combination you don’t use for another flight control. It works while the app is minimized. Press **Esc** to cancel.

![Shortcut window showing how to record keys or restore the default](docs/shortcut.png)

### Adjust just one direction

Open **Fine tuning**. For example, if banking feels too strong, set **Roll** to **70%**. Leave **Pitch** and **Yaw** at **100%** to keep their usual feel. Select **Done** to return, or **Reset fine tuning** to restore the fine-tuning defaults.

![Example showing roll reduced to 70% while pitch and yaw stay at 100%](docs/tuning.png)

## If the view looks wrong

Turn smoothing off, return to the pilot seat and turn it on again. After pausing, give the camera a moment to settle. Close other camera apps if the camera stays busy. In VR, turn smoothing off if the movement feels uncomfortable.

To remove Soft Horizon, uncheck **Start with Windows**, choose **Exit Soft Horizon** from the tray and delete the downloaded file.
