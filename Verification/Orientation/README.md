# Dual orientation review

Open the production scene and choose **Cay → Rotation review** with Play Mode stopped. The editor runs the game against a temporary profile, saves captures and a [check log](test.txt) under `Temp/Rotation`, then exits Play Mode. P and L indicate the starting orientation.

| Screen | Portrait | Landscape |
| --- | --- | --- |
| Main menu | [Home](PHome.png) | [Home](LHome.png) |
| Store | [Store](PStore.png) | [Store](LStore.png) |
| Crew | [Crew](PCrew.png) | [Crew](LCrew.png) |
| Settings | [Settings](PSettings.png) | [Settings](LSettings.png) |
| Aiming | [Scope](PScope.png) | [Scope](LScope.png) |
| Defense | [Defense](PDefense.png) | [Defense](LDefense.png) |
| Reward | [Chest](PPrize.png) | [Chest](LPrize.png) |
| Victory | [Victory](PWin.png) | [Victory](LWin.png) |

The review drives the real game with simulated touches and camera render targets. It checks button bounds and overlap, the projected aim point, firing, movement, pause and resume, and both results. It targets the opponent directly to finish wins and advances the duel clock to reach losses. It also tests asymmetric safe areas, rotation during a held drag, ammo across three shots, frozen time while paused and single reward credit.

## Android emulator

The ARM64 development APK ran on a temporary Pixel 6a emulator at 540 x 1200. With Auto enabled, simulated accelerometer changes turned the same store page from [portrait](AndroidP.png) to [landscape left](AndroidL.png) and [landscape right](Reverse.png). Both [portrait lock](AndroidPortraitLock.png) and [landscape lock](AndroidLandscapeLock.png) held against the opposite sensor reading. Landscape remained selected after a process restart. Selecting Auto returned to portrait.

A second run rotated into [landscape scope](AndroidMatchL.png) during attack. The game continued from [landscape defense](AndroidDefense.png) to [portrait attack](AndroidBack.png) with 64 HP and $220 in the same process. Game logs showed no Unity or AndroidRuntime errors. URP used RGBA8 for additional light cookies because the emulator does not support GrayscaleHigh.

These checks cover layout and continuity. Physical device performance and iOS behavior remain unverified.
