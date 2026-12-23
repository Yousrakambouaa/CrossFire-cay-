# Crossfire Cay

## Play

Open this directory in Unity 6000.3.24f1. Open [Crossfire Cay](Assets/Cay/Crossfire%20Cay.unity) and press Play. The camera, lighting, and game entry point are serialized in the scene. The menu and arena are built when the game runs. Try 450 × 900 and 900 × 450 in Game view. Resize during a match to switch layouts. On mobile, **Settings → Orientation** cycles through Auto, Portrait and Landscape. The selection is saved locally. Auto supports upright portrait and both landscape directions.

The Android development build writes `Builds/CrossfireCay.apk` locally. It targets ARM64, OpenGL ES 3 and Android 8.0 or later. The package identifier is `com.crossfirecay.palmpoint`. The game is single-player and runs offline. No external purchases or advertising are included.

| Situation | Touch or mouse | Keyboard |
|---|---|---|
| Attack | Tap to scope, drag to adjust aim. Tap again or press FIRE repeatedly. Hold the aim contact and use a second finger on FIRE. | Space to scope, WASD or arrows to aim, Space to shoot |
| Unscope | Release and stop tapping, or right-click. Settings can keep the scope open. | Esc |
| Hide and dodge | Drag sideways or hold LEFT or RIGHT. Move after the yellow sight locks red. Collect cash by crossing it. | A and D or left and right |
| Pause | Press pause between the health bars in portrait or beside the opponent's health in landscape. | Esc while unscoped |

The first long press also fires on release. Reloading starts only when the magazine empties. Ammunition carries between attack phases. The first contract allows seven seconds per offensive phase. Stay behind cover for defense, or evade once the enemy stops tracking. Barrel splash follows horizontal distance along the fighter's lane.

On Palm Point each wall has 13 blocks in five staggered rows. A rifle hit fractures a fresh block and a follow-up can open a firing line. Blocks drop when they lose all support. A starting Tidewatch takes three hits to break a fresh crate. Barrels can damage multiple nearby blocks at once.

Start with Scout, Tidewatch, $200 and a chest. Completing a contract unlocks the next one. Replays earn rewards. In the Store, buying another copy creates a level-one duplicate. The Armory merges two equal ranks or spends cash to upgrade the best copy. The highest owned rank applies. Removing an upgraded rifle selects Tidewatch. Helmets reduce head damage. Vests reduce body and blast damage and raise health. Crew changes base health.

Chest contents are credited when opening starts. Both Skip and Continue are presentation controls. The project saves locally in PlayerPrefs under `Cay.Local.1`. Settings offers a two-step reset from the main menu.

## Project guide

- [Field Guide](Assets/Cay/Production/Field%20Guide.asset) holds contracts, weapon stats, equipment, prices, health, protection, blast tuning and content references.
- [Duel](Assets/Cay/Duel.cs) owns phase timing, AI, the ammo clock and hit resolution. Collision uses deterministic lane-space regions. Each projectile resolves against at most one live obstacle and one fighter.
- [Breakage](Assets/Cay/Breakage.cs) draws impact marks and animates solid fragments and dust. High quality pools 48 pieces and 10 clouds per duel. Low quality pools 24 pieces and 5 clouds. Falling blocks use the same positions for rendering and hit tests.
- [Island](Assets/Cay/Island.cs), [Performer](Assets/Cay/Performer.cs) and [RifleGrip](Assets/Cay/RifleGrip.cs) handle staging, props, destruction, motion and attachments.
- [Profile](Assets/Cay/Profile.cs) owns inventory, currency, settings and rewards. [CayGame](Assets/Cay/CayGame.cs) coordinates state with Controls, Menus and BattleUI. [Inspection](Assets/Cay/Inspection.cs) renders inventory and crew previews.
- [Feedback](Assets/Cay/Feedback.cs) routes music, game sounds and interface audio through separate mixer groups and reuses burst effects.

The Cay menu in Unity contains **Play verification** and **Android development build**. Run verification with the production scene open and Play Mode stopped. It uses an isolated profile and writes captures to Temp. [Saved results](Verification/PlayMode.txt) and [screenshots](Verification/Frames) are retained outside Temp. The test runner drives the public input methods and also runs combat-only simulations.

The project already includes imported source files and assembled prefabs. Reimporting the Downloads library is unnecessary to play or build. The editor assembly commands are for rebuilding content after source changes.

## Asset notes

The supplied crossFire library provided the cast, Mixamo motion, painted textures, illustrated backgrounds, sheets, firearms, equipment, scenery, pickups and chest. Original files in Downloads remain unchanged. The Kenney Pirate Kit notice is in [ProductionTools](ProductionTools/Kenney-License.txt). The Roboto notice is included in StreamingAssets. Seven Cartoon FX Remaster effects use their existing supported shaders. Legacy WarFX demos are excluded from the build.

The game uses original instrumental and effects recordings generated with Sound. The score was split into six cues. Twelve sound effects were trimmed and level-adjusted. The game-ready clips are in `Assets/Cay/Source/Sounds`. Original recordings and continuation data stay local. The optional Python import tools require the original production library or source recordings. See [clip measurements](Verification/Audio.txt).
