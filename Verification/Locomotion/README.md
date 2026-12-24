# Crossfire Cay movement review

Open [the local viewer](index.html) with its adjacent folders intact. It plays 149 consecutive Unity Play Mode frames at 30 Hz, with slower playback and a scrubber. Select a character, rifle and movement below the player to inspect a particular pose. The left image follows the player, the right follows the opponent. The [arena capture](Arena.png) uses the normal gameplay camera.

## What changed

The original low poses let the hips drift away from the actor and the boots cross or drop into the floor. The old import skeleton also produced a backward lean on the replacement clips. The four new FBXs have fresh Humanoid mappings and retain the project's animation references.

Footwork uses each model's skinned bind pose, thigh and shin lengths and sole clearance. It controls the pelvis, knee bend planes and planted feet before RifleGrip runs. The arena has two flat sand surfaces at world height zero. The solver assumes level lanes and would need ground sampling for slopes or steps. The original forward-only walk and run, death and celebration retain their authored leg motion.

Full lateral speed increased from 3.65 to 5.2 metres per second. The player accelerates to full speed in about 59 ms, brakes to a stop in 50 ms and reverses in about 97 ms. Enemy movement speeds and attack timing are unchanged. A held direction continues from the warning into defense.

## How to repeat the checks

- **Cay → Live dodge review** starts 12 sandbox battles at 30 Hz and writes to `Temp/LiveDodge`. The test equips the same model and rifle on both sides, including combinations outside the normal mission roster. It scripts mirrored movement during the introduction and shortens phase timers. During cover and defense it drives the game's touch handlers, including quick reversals and a long swipe followed by a short reversal. Two additional inspection cameras render only the fighters. The main camera continues to render the battle.
- **Cay → Stride review** plays all 18 controller states on the four models in a separate inspection lineup and saves front and side views in `Temp/Stride`. The original movement baseline was recorded before replacing the clips. The revised strafe shots include lateral travel.
- **Cay → Grip review** separately samples 16 armed animations on all 12 model and rifle combinations. **Cay → Play verification** checks the ordinary match loop and equipment. **Cay → Rotation review** checks touch movement and rotation in the editor.

## Reading the measurements

[Contact measurements](contacts.txt) use metres. A0 through A3 correspond to Scout, Rook, Brick and Viper. R0 through R2 correspond to Tidewatch, Reef Runner and Sunbreaker.

- The sole range is the lowest vertex of the baked character body sampled every third frame. Both boots can leave the ground for a short part of a running step.
- The planted step is the largest horizontal displacement between two consecutive sampled ankle positions when both were within 0.5 mm of that ankle's standing contact height. It measured about 0.1 mm across the tested sequences.
- Wrist drift measures movement relative to the rifle. The [separate grip check](grips.txt) includes firing, reloading and hit reactions.
- With simulation steps at 30, 60, 90 and 120 Hz, a half-second hold moved the player 2.4464 m from rest. After a 0.1 s reversal and 0.1 s release, the player stopped at 2.2482 m at all four rates.

These checks ran in Unity Editor. They do not measure physical touchscreen latency or phone frame rates.
