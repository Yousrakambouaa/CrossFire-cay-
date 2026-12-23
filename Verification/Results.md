# Crossfire Cay verification

## Unity Editor

The [test runner](../Assets/Cay/Editor/CayChecks.cs) ran in Play Mode with the Android build target on Unity 6000.3.24f1. The tests used a disposable local profile. The [run log](PlayMode.txt) records the checks.

| Area | Observed result |
|---|---|
| Input | A queued touch that started and ended in one frame opened Crew. Simulated presses, drags and releases exercised the other controls. |
| Duel | Seven accepted shots in one scoped session used seven rounds. Two broke one concrete block, one passed through the gap, three broke a crate and one detonated a barrel. |
| Cover | Each Palm Point wall had 13 blocks. A separate test positioned the enemy behind the neighboring block and then behind the gap. Only the shot through the gap hit. Removing both supports beneath a block moved its collision region to ground level. |
| Rendering | The active renderers passed the material and shader checks after the barrel blast. The captures below show the damage stages and debris. |
| Defense | Moving across cash raised the balance by $20. Targeting, pause and resume, defeat, retry and leaving a battle worked. |
| Combat rules | Zone damage, misses, range falloff, cover removal, single blast resolution, rate limiting and empty-magazine reload passed. |
| Repeated combat | The deterministic harness ran 60 battles, ten per contract. It produced 30 wins when aiming at the head and 30 losses when withholding fire. This checks reachability of both outcomes. It does not measure player win rates. |
| Progression | Purchase confirmation, merge, equipment protection, insufficient funds, save serialization, chest credit, skip, continue and opening a post-victory chest passed. |
| Display | The Editor captured 450 × 800, 450 × 900 and 450 × 1000 home screens. The other portrait captures use 450 × 900. |
| Equipment | All 48 combinations of four actors, three rifles, helmet on or off and vest on or off produced finite transforms across six poses. The visual lineup checks sampled seven poses. Individual hand, hair, rifle and fabric intersections still need artist review. |
| Performance | One 450 × 900 Editor defense interval measured 121 frames over 2.004 seconds, about 60.4 FPS. No sustained mobile frame rate or thermal claim follows from this sample. |

## Destruction in Play Mode

[Staggered wall](Frames/Wall.png) ? [Fracture](Frames/Fracture.png) ? [Concrete dust](Frames/Rubble.png) ? [Open gap](Frames/Impacts.png)

[Split grain](Frames/Boards1.png) ? [Breaking planks](Frames/Wood2.png) ? [Settled boards](Frames/Boards2.png)

[Barrel blast](Frames/Barrel.png) ? [Rising smoke](Frames/Smoke.png)

## Selected Play Mode captures

[Home](Frames/Home.png) · [Crew](Frames/Crew.png) · [Store](Frames/Store.png) · [Armory](Frames/Armory.png) · [Contracts](Frames/Contracts.png) · [Settings](Frames/Settings.png)

[Ready](Frames/Ready.png) · [Scope](Frames/Scope.png) · [Defense](Frames/Defense.png) · [Victory](Frames/Won.png) · [Defeat](Frames/Defeat.png) · [Chest](Frames/Reward.png)

[Aiming lineup](Frames/Rifle%20Aiming%20Idle.png) · [Crouching](Frames/Idle%20Crouching.png) · [Victory lineup](Frames/Victory%20Idle.png)

## Audio

[Audio measurements](Audio.txt) cover 18 mono PCM clips. The mixer has separate Music, Effects and Interface groups. Some related UI, reward and hit cues share the same recording at different pitches. In-game balance and haptics need a real handset.

## Android destruction check

The updated ARM64 development APK built with zero errors. On a read-only Pixel 6a emulator at 540 ? 1200, touch input opened a [single gap](AndroidGap.png) with two rounds. The [crate after two hits](AndroidWood.png) shows exposed grain. A separate run with three rounds left [boards on the sand](AndroidCollapse.png). The sampled game processes logged no Unity or AndroidRuntime errors. The emulator showed a System UI timeout during cold startup and recovered after choosing Wait.

SurfaceFlinger recorded 24 presentation timestamps spanning 1.608 seconds during the crate test, about 14.3 FPS. SwiftShader and ARM translation make this unsuitable for estimating performance on a phone. Sustained performance and sound balance on hardware remain unverified.

## Android baseline before the destruction update

The first build exhibited an unresponsive startup and corrupted text with Vulkan on a cold, software-rendered Pixel 6a emulator. A clean relaunch with OpenGL ES showed a readable menu, tropical duel, ammunition use and defensive targeting. The Android graphics setting was changed to OpenGL ES 3.

The final development package built with zero errors. Android SDK tools verified its [v2 signature](Signature.txt) and [manifest](Package.txt). It targets ARM64, minimum API 26 and target API 36. The temporary read-only Pixel 6a emulator used API 37, ARM translation, SwiftShader graphics and a 540 × 1200 display override. Its audio was disabled.

Using the default launch settings, the [main menu](AndroidMenu.png) opened with $200. The [first chest](AndroidChest.png) granted $57 and a duplicate Tidewatch. The [armory](AndroidArmory.png) merged the duplicate into a level-two rifle. With Stay Scoped enabled, two shots finished [Palm Point](AndroidResult.png) in one attack. The $125 bounty and a single $74 chest credit brought the [wallet to $456](AndroidProgress.png). The next contract was The Landing.

After a force-stop and [fresh app launch](AndroidRestart.png), the game retained $456, zero unopened chests, the second contract and the [equipped level-two rifle](AndroidSavedGear.png). In The Landing, a tap entered the [scope](AndroidScope.png). The attack timed out without firing. Holding right in defense moved Scout behind a crate and [collected $20](AndroidDefense.png), raising cash to $476. The final launch logs showed no Unity or AndroidRuntime errors in the sampled sessions. The temporary emulator was closed after testing.

The Unity build reported a mobile performance warning about OnMouse callbacks in imported WarFX demo scripts. The production scene uses the new Input System and is the only scene in the build list. The emulator reported a URP fallback to RGBA8 for additional light cookies. Physical-device performance, temperature, battery use, hardware cutouts and haptics remain untested.
