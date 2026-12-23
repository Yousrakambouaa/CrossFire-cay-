# Crossfire Cay arena review

Open [the side-by-side viewer](index.html) locally with its Before and After folders. The original frames came from the same production scene at revision 13b4eb7. The scope and orbit captures use the gameplay camera. Inspection views deliberately move the camera and hide the HUD. The two crate damage comparisons use a closer angle to show the hit and collapse.

| What to check | Before | After |
|---|---|---|
| Right stack behind a roof support | [Scope](Before/RightScope.png) | [Clear aim](After/RightScope.png) |
| Single concrete hit | [Front](Before/Front.png) | [Front](After/Front.png) · [Rear](After/Rear.png) · [End](After/End.png) |
| Hit visible through victory | [Final angle](Before/Orbit0-162.png) | [Rotation](After/Orbit0-102.png) · [Final angle](After/Orbit0-162.png) |
| Barrel warnings | [Enemy](Before/BarrelFalse.png) | [Enemy](After/BarrelFalse.png) · [Player](After/BarrelTrue.png) · [Reverse](After/ReverseTrue.png) |
| Crate damage | [Left flank](Before/LeftScope.png) | [Upper crate](After/StackHit.png) · [Collapse](After/StackGone.png) · [Settled planks](After/Boards2.png) |
| Texture filtering | [Breakwater](Before/Layout2.png) | [Breakwater](After/Layout2.png) |
| Water, dock and shelters | [Channel](Before/Arena.png) | [Channel](After/Arena.png) · [Pier](After/Pier.png) · [Far shore](After/Beach.png) |

## Reproduction

Open the production scene in Unity 6000.3.24f1 on the Android target. Run **Cay → Arena review** in Edit Mode, wait for Play Mode to end, then run **Cay → Play verification**. Each run uses a disposable profile. The two tests write their captures to `Temp/Arena` and `Temp` respectively.

- The [arena run](review.txt) checked one damaged block, all untouched block renderers and their original paint, the gap, 34 crate instances across three layouts and both lanes, three victories and a bottom-first crate collapse. The exhaustive crate pass invokes the production hit resolver directly to reach both lanes without changing AI or movement. A separate three-shot test uses the rifle's normal firing path.
- The [gameplay run](PlayMode.txt) exercised input, seven scoped shots, shooting through an opening and into a neighboring block, blast damage, defensive play and 60 simulated battles. The final runs produced no console errors or warnings. The 450 × 900 Editor defense sample measured 121 frames over 2.003 seconds. The earlier sample measured 121 over 2.004 seconds. These short samples cannot establish sustained device performance.
- The initial test reproduced isolated health changes. The visible defects came from surface orientation, a one-sided mark, the height of the damaged mesh and texture sampling. The fix leaves the shared paint untouched and supplies damage coordinates to the hit renderer alone. The arena import processor cleans selected meshes and reflects the original painted barrel half at import time.

## Android development build

The rebuilt APK completed with zero build errors. On a read-only Pixel 6a emulator with a 540 ? 1200 display override, the Android System UI timed out during boot. After it recovered, the game relaunched. The sampled game process logged no Unity or AndroidRuntime errors. Screenshots show [one damaged block](AndroidBlock.png), [the right stack after the top box was destroyed](AndroidFlank.png) and [settled boards after three hits](Android.png).

| Three-shot crate sequence | Presentation timestamps | Elapsed | Average FPS |
|---|---:|---:|---:|
| [First completed sample](AndroidFrames.txt) | 28 | 4.251 s | 6.4 |
| [Repeat](AndroidRepeat.txt) | 63 | 2.749 s | 22.6 |
| [Second repeat](AndroidRepeat2.txt) | 62 | 2.700 s | 22.6 |

The first sample included a 1.37 second frame gap. The previous build's single short sample was 14.3 FPS. The emulator uses ARM translation and software rendering. The sample lengths and startup conditions differ, so these figures cannot establish a mobile speedup or rule out regressions on physical devices. Sound balance and haptics remain untested on a phone.

A separate post-import check of all 15 arena prop types found no out-of-range UVs, zero-length normals, degenerate triangles or faces with an average normal opposed to their winding.
