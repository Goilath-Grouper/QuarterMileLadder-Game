# Quarter Mile Ladder

A drag racing game for Windows, which also runs on Bazzite and other Linux systems. Buy and tune cars, climb the ladder, and drive around the island between races.

## [Download the installer](https://github.com/Goilath-Grouper/QuarterMileLadder-Game/raw/main/QuarterMileLadder-Setup.exe)

1. Open `QuarterMileLadder-Setup.exe`.
2. Press **Install**. It downloads the newest version of the game (about 350 MB) and adds shortcuts to your desktop and Start menu.
3. Press **Play**.

**Windows will probably warn you**, because the game isn't signed by a registered publisher. If your browser holds the download back, choose **Keep**. If you see "Windows protected your PC", choose **More info**, then **Run anyway**.

You don't need to be an administrator. To remove the game, use Windows Settings > Apps.

## Without the installer

Download [QuarterMileLadder-Windows.zip](https://github.com/Goilath-Grouper/QuarterMileLadder-Game/releases/latest/download/QuarterMileLadder-Windows.zip), unzip the whole folder somewhere like your desktop, and open `QuarterMileLadder.exe`.

## Bazzite, SteamOS and other Linux

The game runs through Proton, the same thing Steam uses for Windows games. In Desktop Mode, open a terminal (Konsole or Ptyxis) and paste this:

```
curl -fsSL https://github.com/Goilath-Grouper/QuarterMileLadder-Game/raw/main/Linux/install.sh | bash
```

It downloads the newest version, sets up Proton with [umu-launcher](https://github.com/Open-Wine-Components/umu-launcher), and adds the game to your app menu. On Bazzite and SteamOS it also adds it to your Steam library, so you can start it from Gaming Mode. It never asks for your password. The first start takes a few minutes.

- **Updates:** press **Install** when the game says a new version is out, or run the line above again.
- **Remove it:** `~/Games/quarter-mile-ladder/quarter-mile-ladder.sh --remove`. Your career stays in `Documents/Quarter Mile Ladder`.
- **Controllers:** start the game from Steam and let Steam Input handle the controller.
- **Rather use Lutris or Steam by hand?** Unzip the download below, add `QuarterMileLadder.exe` as a game, and pick GE-Proton.

The Linux setup is new. If something goes wrong, open an issue here with what the terminal says.

## What you need

- Windows 10 or 11, 64-bit, or a Linux system with Vulkan 1.3 drivers
- A graphics card that runs DirectX 12
- About 1 GB of free space while it installs

## Updates and saves

The game tells you in its menu when a new version is out, and updates itself when you press **Update**. Running the installer again does the same.

Your career is in `Documents\Quarter Mile Ladder` on both systems. Updating or removing the game leaves it alone.

---

The installer's source is in [Installer](Installer), and the Linux script is in [Linux](Linux).
