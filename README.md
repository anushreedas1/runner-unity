# Runner

A 3D endless runner for Android, built from scratch in Unity 6. You run along a ruined stone causeway above a misty abyss, dodging boulders, water, fire jets and stone pillars, with a monster on your heels. Collect coins, grab power-ups and see how far you can get.

[![Download the Android APK](https://img.shields.io/badge/Download-Android%20APK-e8bb55?style=for-the-badge&logo=android&logoColor=black)](https://github.com/anushreedas1/runner-unity/releases/latest/download/runner.apk)

**Direct download link:** https://github.com/anushreedas1/runner-unity/releases/latest/download/runner.apk

All versions and release notes are on the [Releases page](https://github.com/anushreedas1/runner-unity/releases).

<p>
  <img src="docs/menu.png" width="23%" />
  <img src="docs/gameplay.png" width="23%" />
  <img src="docs/shop.png" width="23%" />
  <img src="docs/gameover.png" width="23%" />
</p>

## How to install

1. Open the download link on your Android phone, or tap the button above
2. Open the downloaded file, and allow installs from your browser when asked
3. If Android shows a Play Protect warning, choose **Install anyway**. The game isn't from the Play Store.

The game is Android only, so it won't install on an iPhone.

## Gameplay

- **Swipe controls:** left and right to change lane, up to jump, down to slide
- **Five obstacle types**, each needing a different move: boulders, water channels, fire jets, stone pillars and broken walls
- **A chasing monster:** the first hit lets it catch up, and the second one ends the run
- **Power-ups:** coin magnet, shield and double points
- **Coin shop** with unlockable character colors, saved between runs
- **Pause menu** with a resume countdown, and the game pauses itself if you leave the app
- **Speed that builds** the longer you survive

## Controls

| Action | Phone | Keyboard (in the editor) |
|---|---|---|
| Change lane | Swipe left or right | Arrow keys or A and D |
| Jump | Swipe up | Up arrow, W or Space |
| Slide | Swipe down | Down arrow or S |
| Pause | Pause button or the Back button | Esc or P |

## How it's built

Almost everything is generated with code, so there are very few asset files:

- **Procedural world:** the path, the cliff walls and the scenery are built in real time as you run
- **Generated art:** the stone, wood, rock and water textures, the sunset sky, the particle fire, and the interface icons are all painted by code
- **Synthesised audio:** every sound effect and the music loop are generated at startup
- **Unity 6** with the Universal Render Pipeline, the new Input System, and a custom animation player for the characters

## Running the project

1. Open the project in Unity 6000.6 or a close version, with Android Build Support installed.
2. Open `Assets/Scenes/SampleScene`.
3. Press Play to run it in the editor, or use File > Build Profiles > Android to build an APK.

## Characters

The hero and monster use free characters and animations from [Mixamo](https://www.mixamo.com). Adobe's terms don't allow sharing the raw files, so they are not in this repo. To run the project with them, download your own characters and animations as Humanoid FBX files and place them in `Assets/Characters/`. Without them the game falls back to simple placeholder shapes.

## Credits

- Environment pieces: [Quaternius, Ultimate Modular Ruins Pack](https://quaternius.com/packs/ultimatemodularruins.html) (CC0)
- Characters and animations: [Mixamo](https://www.mixamo.com) (not included)
- All other code, textures, sounds and effects were written for this project

## License

The code is released under the MIT License (see `LICENSE`). Third-party assets keep their own licenses, as listed above.