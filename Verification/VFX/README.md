# Crossfire Cay combat VFX review

[Landscape recording](Landscape.mp4) · [Portrait recording](Portrait.mp4) · [Shot log and profiling results](Review.txt)

The silent H.264 clips show Unity Play Mode in Palm Point. The [review driver](../../Assets/Cay/Editor/VfxReview.cs) sets the aim, fires through the duel, shortens some waits, and uses a disposable profile with armor. The opening unscoped shot shows the muzzle from the gameplay camera. The recordings use a fixed simulation step of 30 frames per second, independent of rendering speed. The final frame marks entry into Results, before the panel fades in.

| Event | Landscape, 768 × 432, Quality VFX | Portrait, 432 × 768, Eco VFX |
|---|---|---|
| Player shot | 0.50 s | 0.50 s |
| Concrete breaks | 1.90 s | 1.90 s |
| Wood breaks | 4.17 s | 3.50 s |
| Sand strike | 4.93 s | 4.93 s |
| Enemy-side barrel | 5.70 s | 5.70 s |
| Incoming armor hit | 7.83 s | 7.83 s |
| Incoming fire detonates near barrel | 8.90 s | 8.90 s, outside the narrow view |
| Finishing round leaves rifle | 13.00 s | 10.33 s |
| Finishing impact | 14.50 s | 11.83 s |
| Recorded frames | 599 | 519 |
| Shots / impact callbacks | 15 / 15 | 10 / 10 |

The review checked rendered frames at the muzzle, cover, sand, armor, barrels, and just before and after the final hit. Both finishing shots took 45 simulation frames. The log records the duel's registered points. The visual close-up uses the pose of the struck character. Barrel ignition uses the center of the barrel volume, with the initial spark at the bullet entry point.

## Editor measurements

Unity 6000.3.24f1 on Intel HD Graphics 5500, Direct3D 11, URP. Each profile used the advanced rifle for 14 shots at wood, concrete, a barrel, stacked cover and sand. Recording and readback were off. Both profiles used the same 768 × 432 render target and uncapped frame rate. Only the VFX tier changed. The game normally couples these tiers to the existing Quality 60 and Eco 30 settings.

| Metric | Quality | Eco |
|---|---:|---:|
| Frames sampled | 103 | 75 |
| Mean frame time | 38.82 ms | 57.82 ms |
| 95th percentile | 70.79 ms | 106.41 ms |
| Worst frame | 188.27 ms | 451.83 ms |
| Peak live Unity particles | 69 | 30 |
| Peak active effect roots and sprite accents | 11 | 8 |
| Peak active mesh fragments, counted separately | 48 | 24 |
| Mean draw calls per frame, whole scene | 143.28 | 123.41 |
| Mean main thread time | 38.44 ms | 57.21 ms |
| Mean synchronous shot handling | 1.77 ms | 3.15 ms |
| Worst synchronous shot handling | 7.57 ms | 12.09 ms |

Eco reduced peak debris by half and live particles by 57%. It had slower frames in this run. The main thread, including any waits, spanned almost the whole frame. Synchronous shot handling includes game logic and effect activation. It excludes later simulation and rendering and cannot account for the largest stalls by itself. Debris adds up to 48 individually rendered meshes, and a scoped blast puts several transparent layers over the same pixels. These are candidates for further profiling. The render thread counter was unavailable and GPU cost was not measured, so the cause of the worst stalls remains unresolved.

These short samples are sensitive to Editor and system load. A prior iteration measured 37.38 ms and 38.72 ms respectively. Neither mobile frame budget is established. No APK was built and no physical device was tested.

## Implementation and reproduction

The checkout contained seven production Cartoon FX prefabs and no WarFX or SimpleFX prefabs. The runtime uses CFXR Flash, Hit A, Ground Hit, Hit Misc F Smoke, Explosion 1 and Hit D 3D. It reuses the explosion spark emitter for metal and combines the comic art with particles and mesh debris. The system leaves rain, poison, and fireworks out of combat. It uses shared materials, capped pools, scaled lifetimes and reduced counts beyond 16 metres. The source prefabs and level layout are unchanged.

Open the Crossfire Cay scene and choose **Cay → Record VFX review** in Edit Mode to regenerate the recordings and log. The run overwrites the two MP4s and Review.txt and places selected frame samples under Temp.
