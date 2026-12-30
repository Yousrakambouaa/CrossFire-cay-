# Crossfire Cay

**An offline, single-player sniper duel for Android.** You have seven seconds on Palm Point to line up a shot. Your rival slips behind a cracked wall. Do you wait for them to move, or spend another round breaking through?

<p align="center">
  <img src="media/Home.png" width="30%" alt="Crossfire Cay home screen">
  <img src="media/Scope.png" width="30%" alt="Aiming through the scope on Palm Point">
  <img src="media/urban-city-defense.png" width="30%" alt="Urban City UI preview with Brick’s red sight line locked on Scout and separate dodge buttons">
  <br>
  <sub>Home · Palm Point attack · Urban City defense (UI preview)</sub>
</p>

<p align="center">
  <strong><a href="media/palm-point.mp4">▶ Watch the Palm Point duel</a></strong> · 19 seconds · 720p MP4 · 7.6 MB
</p>

## How a duel works

You and an AI rival take turns attacking and defending. The clock resets when your next attack begins. **The damage to cover stays, and so does the ammo count in your magazine.**

**On attack**, drag the scope to aim. Take a clear shot, break a block, or hit a barrel to damage several nearby sections at once. A block can fall when it loses its last support, opening a wider gap than you aimed for.

<p align="center">
  <img src="media/breach.gif" width="48%" alt="Two hits break through the same concrete block">
  <img src="media/blast.jpg" width="48%" alt="A barrel explodes beside the opposing wall">
</p>

**On defense**, watch the enemy sight line. Yellow means it still follows you. When it turns red, the aim is locked. Step out of its path or get behind a block that can take the hit.

**On the winning shot**, time slows and the camera follows the round across the arena. The full clip continues through the victory celebration and chest reveal.

<p align="center">
  <a href="media/palm-point.mp4"><img src="media/final-shot.gif" width="608" alt="Slow-motion finishing shot across Palm Point. Open the full duel video."></a>
  <br>
  <sub>Recorded in Unity Play Mode with shorter turns, combat sounds on and music muted.</sub>
</p>

## Campaign

Win a contract to unlock the next one, or replay earlier fights to earn cash. The **14 contracts** start with six on Tropical Island, followed by two each at Desert Outpost, Abandoned Farm, Urban City and Industrial Harbour.

[![The five arenas in campaign order](media/map.jpg)](media/map-portrait.jpg)

[View the vertical map](media/map-portrait.jpg) · [See the final two contracts](media/contracts.jpg)

## Crew and equipment

Start with Scout and the Tidewatch. Your choice of operative sets your base health. A vest adds health and reduces body and blast damage, while a helmet protects against headshots.

<p align="center">
  <img src="media/brick.jpg" width="48%" alt="Brick, the heavy operative, in the crew menu">
  <img src="media/armory.jpg" width="48%" alt="Rifle selection and upgrades in the Armory">
</p>

| Rifle | Base power | Shots per second | Magazine | Reload |
| :--- | ---: | ---: | ---: | ---: |
| Tidewatch | 34 | 2.5 | 19 | 1.70 s |
| Reef Runner | 28 | 3.5 | 27 | 1.32 s |
| Sunbreaker | 58 | 1.75 | 14 | 1.48 s |

The Reef Runner gives you the most follow-up shots to break cover. The Sunbreaker hits hardest when you only get one opening. Reloading starts when the magazine runs dry. In the Armory, spend cash to upgrade an item or merge two copies of the same rank.

## Controls

Rotate your phone during a duel or choose **Auto**, **Portrait** or **Landscape** under **Settings → Orientation**.

| Action | Touch | Keyboard in Unity |
| --- | --- | --- |
| Open scope and fire | Tap to scope, then tap again or press **FIRE** | Space to scope, then Space to fire |
| Aim | Drag while scoped | WASD or arrow keys |
| Dodge | Drag sideways or hold **LEFT** or **RIGHT** | A / D or ← / → |
| Pause | Tap the pause icon | Esc to leave the scope, then Esc to pause |

## Technology

| System | How it works |
| --- | --- |
| Unity 6.3 and C# | [Duel.cs](Assets/Cay/Duel.cs) handles turn timing, enemy decisions, ammunition and hit detection. Falling blocks use the same positions for drawing and collision checks. |
| Universal Render Pipeline 17.3 | A [custom shader](Assets/Cay/Island.shader) gives the scenery its printed comic look. [Breakage.cs](Assets/Cay/Breakage.cs) reuses debris and dust effects, with smaller pools on low quality. |
| Unity Input System and uGUI | [Controls.cs](Assets/Cay/Controls.cs) handles touch, mouse and keyboard input. The [portrait](Assets/Cay/BattleUI.cs) and [landscape](Assets/Cay/WideBattle.cs) layouts share the same duel state. |
| ScriptableObjects | The [Field Guide](Assets/Cay/Production/Field%20Guide.asset) stores contract settings, equipment stats and prices so they can be tuned in the Unity Inspector. |
| AudioMixer and PlayerPrefs | [Feedback.cs](Assets/Cay/Feedback.cs) separates music, combat sounds and interface audio. [Profile.cs](Assets/Cay/Profile.cs) saves progress, inventory and preferences locally. |

## Run in Unity

1. Open the project root in **Unity 6000.3.24f1** and let Unity finish importing assets and packages.
2. Open [Crossfire Cay.unity](Assets/Cay/Crossfire%20Cay.unity) and press **Play**.
3. Try **450 × 900** and **900 × 450** in Game view to check both orientations during a match.

**Verification** — Stop Play Mode with the scene open and select **Cay → Play verification**. The checks use a separate player profile.

**Android development build** — Install Android Build Support with the SDK, NDK and OpenJDK, then select **Cay → Android development build**. Unity writes `Builds/CrossfireCay.apk`. The minimum Android version is 8.0 (API 26).

## License and credits

**Copyright © 2026 Yousra KAMBOUA. All rights reserved.**

Crossfire Cay is proprietary commercial software. Public viewing does not grant permission to copy, modify, redistribute or extract game assets. See the [proprietary license](LICENSE) and [third-party notices](THIRD_PARTY.md).
