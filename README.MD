# Quarter Mile Ladder

**A drag racing career game by Half Mile Studios.** Start with next to nothing, build a car in your own garage, and race your way up the ladder from class D to the outlaws of tier X. Between races there is an island to drive around, jobs to work, bets to win and a life to keep together.

Free for Windows. It also runs on Bazzite, SteamOS and other Linux systems.

## [Download the installer](https://github.com/Goilath-Grouper/QuarterMileLadder-Game/raw/main/QuarterMileLadder-Setup.exe)

1. Open `QuarterMileLadder-Setup.exe`.
2. Press **Install**. It downloads the newest version of the game (about 430 MB) and adds shortcuts to your desktop and Start menu.
3. Press **Play**.

**Windows will probably warn you**, because the game isn't signed by a registered publisher. If your browser holds the download back, choose **Keep**. If you see "Windows protected your PC", choose **More info**, then **Run anyway**.

You don't need to be an administrator. To remove the game, use Windows Settings > Apps.

## What's in the game

### Racing
- **The ladder:** twelve races in every tier, with bosses to beat. Clear D to S and the outlaws of tier X are waiting.
- **Hands-on drag racing:** heat the tires, hold the revs in the green, launch on the lights, shift by hand and pick your moment for the nitrous.
- **Underground races:** street circuits through the city, where ramming is allowed and a wrecked car earns nothing.
- **Tournaments:** eight drivers, three rounds, one winner.
- **Wagers:** bet in-game cash or race for pink slips. Lose more than you have and their crew comes for you or your car.
- **Sponsor events:** win races, build fame and earn medals on the sponsors' own tracks.

### Building cars
- Engine swaps, turbos, superchargers, twin-charged setups and nitrous
- Gearboxes, cooling, brakes, suspension, traction bars and parachutes
- Half and full tube chassis that make room for any engine
- Tuning, a dyno, stance, paint and body parts
- Crash damage that stays until you repair it
- Dealers, used cars, an auction house and a black market

### Life on the island
- Drive between shops, homes and race tracks, and watch out for the police
- Legal and illegal careers, where every shift is a small game that fits the job
- Homes to rent or buy, each with its own garage
- A character creator, salon and clothes
- Food, mood, dates and a family, all of which affect how you race

### Playing with others
- Split screen for two players on one computer
- Online races with ranks and leaderboards, with no account to make

### Languages
English, Spanish, Portuguese, French, German, Russian and Chinese. The announcer and some of the small text are in English.

## Controls

| Action | Default key |
|---|---|
| Burnout and launch revs | Hold Space |
| Shift up | Up arrow or left Shift |
| Shift down | Down arrow or left Ctrl |
| Nitrous | N |
| Steer in a drag race | Left and right arrows |
| Drive around the island | Arrows or W A S D |
| Change camera | C |
| Go into a shop | E |
| Full screen or window | Alt+Enter |

Every key can be changed under **Settings > Keys**. Controllers and steering wheels work too.

## What you need

- Windows 10 or 11, 64-bit, or a Linux system with Vulkan 1.3 drivers
- A graphics card that runs DirectX 12
- About 1.5 GB of free space while it installs

If it runs slowly, use **Settings > Graphics > Low**. NVIDIA DLSS is available on RTX cards.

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
- **Rather use Lutris or Steam by hand?** Unzip the download above, add `QuarterMileLadder.exe` as a game, and pick GE-Proton.

The Linux setup is new. If something goes wrong, open an issue here with what the terminal says.

## Updates and saves

The game tells you in its menu when a new version is out, and updates itself when you press **Update**. Running the installer again does the same.

Your career is in `Documents\Quarter Mile Ladder` on both systems. Updating or removing the game leaves it alone.

## Made with AI

Quarter Mile Ladder was made with 100% AI, including its code, art, text and announcer voice. Character bodies are shaped from the free MakeHuman base mesh.

## Found a problem?

Open an [issue](https://github.com/Goilath-Grouper/QuarterMileLadder-Game/issues) with what happened and the version number.

Every car and character name in the game is invented. NVIDIA does not sponsor or endorse this game.

---

The installer's source is in [Installer](Installer), and the Linux script is in [Linux](Linux).
