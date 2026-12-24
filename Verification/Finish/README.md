# Crossfire Cay · Finishing shot

[Landscape recording](Landscape.mp4) · [Portrait recording](Portrait.mp4)

Unity Play Mode captures at 30 fps with the existing sound effects and music muted. The review uses a sandbox profile, scripted taps and aim, and shortened attack and defense phases. The cinematic runs at its normal timing. Scout uses the standard rifle in landscape. Viper uses the legendary rifle in portrait and needs one fewer shot.

| Event | Landscape | Portrait |
| --- | --- | --- |
| Single block fractures, then breaks | 2?3 s | 2?3 s |
| Slow motion and muzzle flash | 8.23 s | 7.67 s |
| Bullet reaches the enemy | 9.73 s | 9.17 s |
| Camera returns across the arena | 11.67 s | 11.11 s |
| Original Victory Idle animation starts | 13.03 s | 12.47 s |
| Victory panel fades in | 15.17 s | 14.60 s |
| Open Chest tap | 16.83 s | 16.27 s |
| Reward reveal | 17.97 s | 17.40 s |

The capture checks the pending lethal shot, one impact, restored time, one win, playback of the original clip, and one opened chest. See [victory checks](recording.txt).

## Defeat regression

[Landscape defeat](DefeatLandscape.mp4) / [Portrait defeat](DefeatPortrait.mp4)

The defeat review starts in defense with one HP. Both recordings show the incoming shot, the fall and the defeat screen. The review checks the original 68-frame delay, normal time scale, no win credit and a successful Retry immediately after capture. See [defeat checks](defeat.txt).

## Concrete inspection

[Before the hit](Intact.png) · [Front](Front.png) · [Reverse](Rear.png) · [Arena](Far.png)

Each concrete block keeps its original mesh, atlas and orientation until it breaks. The renderer stores the first and latest impact relative to the block base. Both faces show the same damage as the block settles or the camera moves. Splash damage can still mark multiple blocks. The gameplay damage values are unchanged.

## Repeat in Unity

With the game scene open, run **Cay → Record finish review**. Both MP4s and the frame checks are written to `Temp/FinalShot`. Use **Cay / Record defeat review** for the separate loss captures. Each capture run overwrites the temporary review log. Run **Cay → Arena review** separately to inspect both wall faces and the three arena layouts. **Cay → Play verification** covers the regular battle loop.

[Capture checks](recording.txt) · [Arena checks](arena.txt) · [Play checks](play.txt)
