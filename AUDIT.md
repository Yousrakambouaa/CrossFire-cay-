# Crossfire Cay | Android performance audit

2026-12-29 | Mali-G52 | 2-3 GB RAM | Unity 6

[Priorities](#9-verdict-and-priorities) | [Device protocol](#10-exact-measurements-to-take-on-device) | [Largest assets](#appendix-d-largest-30-assets-payloads) | [Meshes](#appendix-e-mesh-inventory) | [Textures](#appendix-f-texture-imports)

**GUESS** Verdict **A (optimize)**. Start with a sustained 30 fps tier. Keep the duel rules, actor system and arena authoring until traces identify a bottleneck. The most actionable risks are the default 60 fps full-resolution path, city scenery and texture residency. No evidence here justifies a whole-game rebuild.

**MEASURED** means a count, hash, file size or calculation from this snapshot, never a new device capture. **READ FROM FILES** covers settings, code paths, derived construction limits and historical logs. **GUESS** marks priorities, proposed targets and unverified effects. **NOT CHECKED** marks unavailable observations. Each tag covers its paragraph, list item or indicated table.

**NOT CHECKED** No Unity launch, import, build, Play Mode or device run. No live timings, player memory or effective Android GPU formats. Paths in code discussions are relative to Assets/Cay unless stated. Sizes in MiB use 1,048,576 bytes. Log units are preserved.

## 1. Project

**READ FROM FILES** ProjectSettings/ProjectVersion.txt specifies 6000.3.24f1 (4e7b9b5b6244). Packages/manifest.json lists 46 direct entries. Packages/packages-lock.json records 59 total. Full inventory follows in Appendix A.

**READ FROM FILES** URP, Input System and uGUI have direct uses in CayGame, Controls and InkUI. The Assets C# scan found no explicit Timeline, AI Navigation, Visual Scripting or NUnit usage. Verification uses custom editor scripts including CayChecks. No Timeline or Visual Scripting graph files surfaced.

**GUESS** Review com.unity.ai.navigation, timeline, visualscripting and multiplayer.center first for removal in a separate branch. Check asset dependencies, editor workflows and a clean Android build before removal. IDE integrations, Unity MCP, collab-proxy and test-framework may serve developers outside game code. A manifest entry alone establishes no player cost. Pin MCP's moving main reference for reproducibility.

**NOT CHECKED** No package was removed or proven safe to uninstall. Indirect dependencies, reflection and team tooling may matter.

**MEASURED** Recursive logical sizes include metadata, caches and verification where named. Child rows overlap parents. Excludes .git and loose root files. Live cache sizes can drift.

**MEASURED** applies to every row below.

| Folder | Files | MiB |
| --- | --- | --- |
| .vscode | 3 | 0.00 |
| Assets | 887 | 160.61 |
| Library | 47665 | 2486.17 |
| Logs | 20 | 3.48 |
| media | 33 | 12.83 |
| Packages | 2 | 0.01 |
| ProductionTools | 5 | 0.01 |
| ProjectSettings | 25 | 0.06 |
| Temp | 812 | 22.78 |
| UserSettings | 4 | 0.06 |
| Verification | 985 | 152.81 |
| Assets/Cay | 738 | 157.01 |
| Assets/JMO Assets | 127 | 3.48 |
| Assets/Settings | 14 | 0.07 |
| Assets/StreamingAssets | 2 | 0.01 |
| Assets/Cay/Production | 124 | 3.15 |
| Assets/Cay/Resources | 180 | 54.30 |
| Assets/Cay/Source | 338 | 99.15 |
| Assets/Cay/Editor | 36 | 0.16 |
| Assets/Cay/Source/Art | 118 | 11.52 |
| Assets/Cay/Source/Cast | 16 | 39.28 |
| Assets/Cay/Source/Compare | 8 | 19.75 |
| Assets/Cay/Source/Motions | 64 | 8.79 |
| Assets/Cay/Source/Props | 90 | 15.94 |
| Assets/Cay/Source/Sounds | 36 | 3.88 |


## 2. Saved scene and runtime construction

**READ FROM FILES** ProjectSettings/EditorBuildSettings.asset enables the only scene, Assets/Cay/Crossfire Cay.unity. Its three roots are Cay camera (Transform, Camera, AudioListener, URP camera data), Afternoon sun (Transform, directional Light) and Crossfire Cay (Transform, CayGame with Field Guide assigned). Scene-level render, lightmap, occlusion and NavMesh settings are serialized. No saved arena, Canvas, fighters, active volume object or prefab instances.

**READ FROM FILES** Production/Field Guide.asset is the CayBook dependency hub. It references 28 models, 7 particle prefabs, 59 art entries, 18 sounds, mixer, fonts, sand and wave materials, five empty arena music slots, six items, four cast entries and 14 missions. CayBook.Arena maps zero-based missions 0-5 to the island, 6-7 desert, 8-9 farm, 10-11 city and 12-13 harbour.

**READ FROM FILES** CayGame.cs:33-47 loads the profile, locates Camera.main, subscribes to the Canvas callback, creates an audio and effects bus, builds Field HUD, sets quality and opens Home. Feedback provisions 10 effects, 2 music and 1 interface source. Draw at 190 rebuilds pages for menu, store, crew, campaign, match, pause, rewards and results, with separate wide layouts. Inspection creates a booth, second orthographic camera, ARGB32 depth-24 target and model for preview pages.

**READ FROM FILES** StartBattle at 212 disposes the old island and constructs Island, Duel, scenery, cover, cash, two Performers, rifles, gear and hit callbacks. ArenaSet builds non-island scenery. Chest creates another island with the reward prop. VictoryShot creates a projectile mesh, material and texture. Returning Home clears effects and disposes the island. The tiny scene file therefore says little about match load.

## 3. Prefabs and references

**MEASURED** 46 prefabs across Production (35), Resources/Impacts (4) and vendor originals (7). Appendix B gives component counts. No repeated saved scene arrangements.

**READ FROM FILES** Island.Put uses existing prefabs for repeated props, including four dock platforms. ArenaSet.Place:64-119 wraps raw imported FBX model assets in fresh pivots and reassigns materials. City creates repeated cube slabs for road paint, posts and awnings. Harbour combines fitting groups at 226-238. Other repeated code-built objects include InkUI.Node controls and cards, 48 Breakage pieces, SoftCover section pivots and two palm renderers per actor. These have no separate authored wrapper prefab. Raw FBX imports are model assets.

**GUESS** Reusable layout data or prefabs could reduce maintenance for repeated card hierarchies and building arrangements. Converting every slab to a prefab would leave its geometry and submission cost intact.

**MEASURED** Scanned 104 text assets (.unity, .prefab, .asset, .controller, .mat, .mixer) for non-built-in GUIDs against Assets and Library/PackageCache metadata, exact local {fileID} tokens against document anchors and null m_Script fields. 178 nonzero references between these text assets resolved to target document IDs, 0 unmatched nonzero local tokens, 11 unresolved unique external GUIDs, all under Settings. No unresolved scene or prefab GUIDs or null scene/prefab script tokens. Reward chest contains Hinge and production CFXR Explosion 1 contains Sparks.

**MEASURED** Settings/DefaultVolumeProfile.asset contains five null scripts (lines 56, 251, 426, 868, 977) on CopyPasteTestComponent1/2/3, VolumeComponentSupportedEverywhere and VolumeComponentSupportedOnAnySRP. Four further script GUIDs for OutlineVolumeComponent, TestAnimationCurveVolumeComponent, OasisFogVolumeComponent and TestVolume do not resolve. None of these nine document IDs occurs as a local fileID reference in the profile. The global settings reference the profile. PC_Renderer.asset:22-34 contains seven unresolved probe debug resources.

**MEASURED** applies to every row below.

| Unresolved GUID | Owner |
| --- | --- |
| 60f3b30c03e6ba64d9a27dc9dba8f28d | Assets/Settings/DefaultVolumeProfile.asset |
| 0fd9ee276a1023e439cf7a9c393195fa | Assets/Settings/DefaultVolumeProfile.asset |
| 5a00a63fdd6bd2a45ab1f2d869305ffd | Assets/Settings/DefaultVolumeProfile.asset |
| 74955a4b0b4243bc87231e8b59ed9140 | Assets/Settings/DefaultVolumeProfile.asset |
| e5c6678ed2aaa91408dd3df699057aae | Assets/Settings/PC_Renderer.asset |
| 03cfc4915c15d504a9ed85ecc404e607 | Assets/Settings/PC_Renderer.asset |
| 53a11f4ebaebf4049b3638ef78dc9664 | Assets/Settings/PC_Renderer.asset |
| 8f96cd657dc40064aa21efcc7e50a2e7 | Assets/Settings/PC_Renderer.asset |
| 57d7c4c16e2765b47a4d2069b311bffe | Assets/Settings/PC_Renderer.asset |
| 24ec0e140fb444a44ab96ee80844e18e | Assets/Settings/PC_Renderer.asset |
| b9a23f869c4fd45f19c5ada54dd82176 | Assets/Settings/PC_Renderer.asset |

**READ FROM FILES** Field Guide:336-341 has five null arenaMusic entries. CayGame:235-238 falls back to danger or duel. The art array includes Texture2D fileID 2800000 for both Roboto font GUIDs in addition to 57 images. Verify those generated font subassets on Android because CayBook.Pic dereferences a.name without a null guard.

**NOT CHECKED** Unity importer resolution, package remaps, imported binary subasset IDs, all runtime string keys and effects of obsolete fields. These are serialized anomalies, with no demonstrated Android failure. Inspect the active profile and renderer in a disposable copy before any repair.

## 4. Code and per-frame work

**MEASURED** 52 C# files, 24 Cay non-Editor files. Nine partial CayGame files span 1855 physical lines including comments and supporting types. Largest files below include vendor and Editor code. Line counts omit trailing blank lines.

**MEASURED** applies to every row below.

| File | Lines | Bytes |
| --- | --- | --- |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Scripts/CFXR_Effect.cs | 915 | 25685 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Editor/CFXR_MaterialInspector.cs | 604 | 19630 |
| Assets/Cay/CayGame.cs | 529 | 25657 |
| Assets/Cay/Duel.cs | 476 | 24516 |
| Assets/Cay/ArenaSet.cs | 461 | 22692 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Editor/CFXR_ShaderImporter.cs | 423 | 18658 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Scripts/CFXR_ParticleText.cs | 419 | 16850 |
| Assets/Cay/CombatVfx.cs | 379 | 18687 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Editor/CFXR_Styles.cs | 362 | 11989 |
| Assets/Cay/Operations.cs | 325 | 15743 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Scripts/CFXR_Effect.CameraShake.cs | 287 | 7208 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Editor/CFXR_ExpressionParser.cs | 275 | 7323 |
| Assets/Cay/Editor/CayChecks.cs | 261 | 16502 |
| Assets/Cay/Editor/ExpansionReview.cs | 250 | 14149 |
| Assets/Cay/Editor/VfxReview.cs | 228 | 12980 |

**READ FROM FILES** CayGame spans BattleUI.cs, CayGame.cs, Controls.cs, Crew.cs, Menus.cs, Operations.cs, VictoryShot.cs, WideBattle.cs, WideMenus.cs. It owns navigation, input, profile mutations, phase callbacks, HUD, camera, shot presentation and audio dispatch. Duel separates combat math but Barrier.skin and TraceRay couple hit tests to MeshCollider. Island maps barrier state to renderer damage and effect lifetimes. SoftCover couples collision geometry, debris movement and effects. Performer coordinates animation, equipment and pose solvers. Feedback and CombatVfx already isolate much of playback.

### All frame callbacks found under Assets

**READ FROM FILES** applies to every row below.

| File and line | Work and conditions |
| --- | --- |
| CayGame.cs:410 Update | Android rotation, layout and redraw on resize, UI animation, audio, campaign or crew, input, idle island, chest, results. Positive-dt match adds duel, island, two poses, camera, HUD, footsteps and end logic. Flight skips normal camera/HUD. |
| CayGame.cs:465 LateUpdate | Preview rotation, cinematic flight or finish camera, results fade. |
| CombatVfx.cs:299 LateUpdate | Scan pooled bursts, expire roots and follow anchors. |
| Footwork.cs:148 LateUpdate | Per actor, solve stance, hips and legs after animation. |
| RifleGrip.cs:125 LateUpdate | Per enabled armed actor, aim, transitions, recoil and two arms. |
| CFXR_Effect.cs:556 Update (vendor) | Effect animation and lifecycle, lazy particle lookup at 575 and possible Destroy at 585. CayFactory:101-102 removes behaviours and lights from production copies. |
| Performer.cs:56 Update(args) | Manual call per fighter from PoseActors, skipped for flight. No Unity message. |
| BattleUI.cs:121 UpdateThreatLine | Canvas.willRenderCanvases during defense, TraceRay and project muzzle and endpoint, change laser rect. Can run per canvas render callback. |

**MEASURED** No FixedUpdate definitions in Assets. Two EditorApplication.update subscriptions are editor-only (CFXR_Effect:697 and CFXR_EmissionBySurface:31). Appendix C inventories direct call sites in non-Editor Cay scripts. Package and engine internals are outside the scan.

**READ FROM FILES** Steady work includes Island.Tick:168 iterating cover, blocks, cash and flying pickups, Breakage.Tick:159 stepping pooled debris and Duel tracing during defense. BattleUI:76-119 changes bars and rects, caches HP, cash, seconds and ammo, formats reload tenths and sometimes uppercases the title. CayGame:430 formats the win counter on every winning results update, even once complete. No direct per-frame GameObject.Find, Instantiate or LINQ query found in normal match ticks.

**READ FROM FILES** Event paths matter. Controls:80 uses InkUI.Find for pointer zones. CayBook:85-87 uses capturing Array.Find predicates for models, images and audio, including repeated Sfx calls. Island:142,151,193 destroys broken hard props and collected cash and looks up a renderer on wall impact. ArenaSet:437 enumerates child renderers on scars. NewBus, end shots, redraw and arena teardown also destroy objects. VFX and fragments already reuse pools.

**READ FROM FILES** Construction concentrates Instantiate, GetComponent(s), Resources.Load, sharedMaterials arrays and new materials in ArenaSet, Island, Performer, CombatVfx and Inspection. Footwork:117-123 reads mesh vertices at initialization. SoftCover:49-64 reads section vertices and destroys the source container. ArenaSet:229 copies combine data to an array then uploads the mesh with CPU access discarded. Profile:21,30 uses LINQ to initialize and validate saves. InkUI:78-101 destroys a whole page and creates UI nodes on navigation or layout changes.

**GUESS** Profile frame allocations before caching. Start with the results label, changing HUD strings, audio lookups and repeated component arrays on hit. Large transitions may dominate infrequent spikes. Struct construction such as new Vector3 is insufficient evidence of GC.

## 5. Assets

**MEASURED** 430 non-meta payloads under Assets total 159.31 MiB. SHA-256 over all of those files returned 0 byte-identical groups. Cast and Compare have four same-named FBX pairs with matching source triangle counts but different hashes. No claim of semantic equivalence. Compare is 19.75 MiB on disk including metadata. Appendix D ranks the 30 largest source files, E lists meshes, F textures and G sounds.

**MEASURED** 108 FBX files include 32 motion files without mesh geometry. Building1_Large has 41,788 triangles with seven material indices, Building2_Large 15,072 with seven used of nine declared. The four city building sources total 73,604 triangles once each.

**READ FROM FILES** ArenaSet.City:378-423 places 12 buildings in two rows plus seven more. Counts by Building1/2/3/4 are 2/6/7/4. Multiplying by source triangles gives 261,996 for buildings alone before culling, excluding other props and extra passes. This is placed geometry before visibility tests. Place replaces material arrays. No LOD selection in that loop.

**MEASURED** Of 130 source images, 64 request uncompressed import, 65 request mips, none request Read/Write or streaming mips, and none enable an Android override. All use automatic platform texture format. Source/Art contains 57 images and two fonts. Source dimensions can exceed import caps.

**READ FROM FILES** Scene to Field Guide references keep art reachable. Resources has 89 payloads (54.06 MiB source), including GripLibrary, four Operative portraits, arena models and images, impact prefabs, materials and textures. Resources implies build inclusion, while actual loading depends on references and access. StreamingAssets contains only Roboto-LICENSE.txt (10465 bytes). Retain its license function.

**MEASURED** applies to every row below.

| Direct folder only | Payloads | MiB | Types |
| --- | --- | --- | --- |
| Assets/Cay/Resources | 5 | 10.74 | .asset x1, .png x4 |
| Assets/Cay/Resources/Arenas | 72 | 42.07 | .fbx x44, .jpg x13, .png x15 |
| Assets/Cay/Resources/Impacts | 12 | 1.25 | .mat x4, .prefab x4, .png x3, .tga x1 |

**READ FROM FILES** All 18 WAV .meta files share loadType 0 (Decompress On Load), compressionFormat 1 (Vorbis), quality 1, sampleRateSetting 0 (preserve), inactive override 44100, preloadAudioData 0, loadInBackground 0, forceToMono 0, normalize 1 and no platform overrides. The source files are already mono. First playback and music transitions warrant a trace.

**NOT CHECKED** Android transcoding, effective texture dimensions, CPU copies after import, streaming or decoded memory at peak, actual submeshes and which unreferenced source assets ship.

## 6. Rendering

**READ FROM FILES** ProjectSettings/QualitySettings.asset selects these defaults. GraphicsSettings.asset points to PC_RPAsset as fallback. GUIDs resolve to Assets/Settings. Renderer modes match the installed URP UniversalRenderer.cs enum.

**READ FROM FILES** applies to every row below.

| Setting | Android quality 0 Mobile | Standalone quality 1 PC |
| --- | --- | --- |
| Pipeline and renderer | Mobile_RPAsset / Mobile_Renderer | PC_RPAsset / PC_Renderer |
| Rendering path and features | Forward, empty feature list | Forward+, active SSAO feature |
| Depth and opaque textures | Both off | Both on |
| HDR / MSAA / serialized scale | On / 1x / 1 | On / 1x / 1 |
| Main shadows | 1024, one cascade, 36 distance | 2048, four cascades, 36 distance |
| Soft / additional shadows | Off / off | On / on |
| Additional lights setting | Per pixel, limit field 4 | Per pixel, limit field 4 (clustered path) |
| SRP Batcher / dynamic batching | On / off | On / off |

**READ FROM FILES** Cay camera has HDR and shadows enabled, post-processing off, AA mode 0. Afternoon sun is directional, intensity 1, hard shadows. No runtime light creation found in Cay gameplay. Five vendor prefabs contain Light components, production FX copies have none. No scene Volume. Default and sample profiles in the project do not establish active camera effects.

**READ FROM FILES** Profile.cs:19 and CayGame.Quality:128-133 default new saves to high, target 60 fps, vSyncCount 0, scale 1, shadow distance 36. Low targets 30 fps, scale 0.75, distance 15. This mutates the current pipeline asset without changing the quality index. Low requests 56.25% of high's scaled scene pixels at equal output resolution, before rounding. It also reduces effects and crew preview density. It does not switch HDR off.

**READ FROM FILES** Island.shader (Cay/Printed color) samples a base map and main light shadow and implements scenery, flow, glazing and damage paths. Local CAY_SCENERY, instancing, main shadow and fog keywords multiply variants. Grip.shader uses fog. Both reuse URP Lit ShadowCaster and DepthOnly. Impact.shader uses Transparent queue and SrcAlpha with material destination blend. Four CFXR shader sources accompany particle FX. Global URP settings enable unused, unused post-processing and runtime debug stripping.

**MEASURED** 43 standalone .mat files resolve to Printed color (24), Impact (4), CFXR Glow (1), Procedural Ring (4) and Ubershader (10). GripLibrary also embeds four hand materials. Editor.log shader records below concern D3D11 vertex programs only.

**READ FROM FILES** applies to every row below.

| Shader | Full | Settings | Built-in | Scriptable |
| --- | --- | --- | --- | --- |
| Cay/Impact | 1 | 1 | 1 | 1 |
| Cay/Grip ink | 4 | 4 | 2 | 2 |
| Cay/Printed color | 48 | 32 | 8 | 8 |

**READ FROM FILES** CombatVfx.Initialize:42-70 allocates 16 burst roots for 11 kinds (5 smoke, 2 spark, 9 singles). Low limits selection to two per row. Per-system limits are further clamped for detail and smoke. LateUpdate also drives sprite layers. InkUI and BattleUI draw overlapping panels, scope, flashes, warnings and labels. Inspection:20-34 uses another camera with HDR off, gear density 2 and crew density capped at 2 or 1.5 and longest edge 1024. Close disables the root and destroys the target and root.

**GUESS** Dense bursts over a full-screen scope or alpha panels can stress fragment throughput. HDR bandwidth, extra render targets, shadow draws and CPU submission deserve separate tests. SRP Batcher enabled does not guarantee compatible draws, especially with per-renderer property blocks.

**NOT CHECKED** GLES3 retained variants and compiled programs, first-use stalls, actual HDR attachment, shadow coverage, depth copies, batching reasons, overdraw and GPU time.

## 7. Character and physics load

**READ FROM FILES** Four cast prefabs each serialize one Animator and one SkinnedMeshRenderer, shared Cast.controller, culling mode 0 and offscreen skin updates enabled. Performer:18-29 rebinds the Animator, initializes Footwork then RifleGrip. RifleGrip:94-119 swaps the body mesh and adds two offscreen-updated skinned palms. Death and Victory Idle disable the palms and restore the original body.

**READ FROM FILES** applies to every row below.

| Steady construction case | Animators | Skinned renderers created | Gameplay colliders |
| --- | --- | --- | --- |
| Home or gear preview alone | 0 | 0 | 0 |
| Crew booth alone | 1 | 3 | 0 |
| Armed battle | 2 | 6 | 0 or 2 MeshColliders |
| Death or celebration | 2 while both retained | 6 with palms disabled per unarmed actor | Surviving enabled cover only |

**READ FROM FILES** Armed body options have 9,251-11,111 source triangles plus two 3,100-triangle hands each, giving 30,902-34,622 for two armed actors before culling, rifles, attachments and shadows. This arithmetic range does not guarantee all pairings. Footwork reads vertices and bindposes. Blindly disabling mesh readability risks startup failures. The separate hand and sleeve assets also carry readable flags.

**READ FROM FILES** Duel:118-139 scans live barrier Bounds then optionally raycasts the individual skin. Duel:194-204 and SoftCover:41-42 create one collider per lane on bags (mission 6) or hay (8,9), zero elsewhere, using zero-based IDs. Both soft surfaces can be active before destruction. Section pivots, 48 reusable fragments and cash move by script. No Rigidbody or Collider documents found in the scene or prefabs, all 108 ModelImporter addColliders flags are 0.

**NOT CHECKED** Simultaneous runtime peaks, delayed destruction overlap, actual visible and shadowed skins, solver CPU cost, collider cooking, ray count and any engine-created objects. These are construction counts for normal flows.

## 8. Build and previous captures

**READ FROM FILES** ProjectSettings/ProjectSettings.asset:174-189,275,298-299,540-580,849-854 and Editor/CayFactory.cs:146-162 specify com.crossfirecay.palmpoint, Android IL2CPP, ARM64 only (mask 2), manual OpenGL ES 3 only (0b000000), minimum API 26, target automatic (0), Android multithreaded rendering and static batching enabled, dynamic batching disabled. stripEngineCode is on. managedStrippingLevel is empty, with no explicit Android tier. Debug and release minification are off. The Cay build menu requests BuildOptions.Development.

**READ FROM FILES** Verification/Package.txt records a prior arm64-v8a package requiring GLES 3.0, min 26, target and compile 36. This does not establish the settings or size of a future release.

**READ FROM FILES** The matching historical report is Windows. %LOCALAPPDATA%/Unity/Editor/Editor.log:7589 onward lists Cay assets and the log copies Crossfire Cay.exe. Library/LastBuild.buildreport contains Win64 / Standalone. The earlier Editor-prev.log:174647 report lists Assets/Rush, so it is excluded. Windows log values below are uncompressed build accounting, unrelated to Android install size or live RAM.
~~~text
Uncompressed usage by category (Percentages based on user generated assets only):
Textures               65.7 mb	 76.6% 
Meshes                 16.1 mb	 18.8% 
Animations             877.7 kb	 1.0% 
Sounds                 646.0 kb	 0.7% 
Shaders                799.4 kb	 0.9% 
Other Assets           1.3 mb	 1.5% 
Levels                 2.4 kb	 0.0% 
File headers           175.6 kb	 0.2% 
Total User Assets      85.7 mb	 100.0% 
Complete build size    176.4 mb
Used Assets and files from the Resources folder, sorted by uncompressed size:
 6.0 mb	 3.4% Assets/Cay/Source/Art/BackdropShop.png
 6.0 mb	 3.4% Assets/Cay/Source/Art/BackdropCay.png
 5.1 mb	 2.9% Assets/Cay/Resources/GripLibrary.asset
 4.0 mb	 2.3% Assets/Cay/Source/Art/Scope.png
 2.7 mb	 1.5% Built-in Texture2D: Splash Screen Unity Logo
 2.7 mb	 1.5% Assets/Cay/Source/Cast/Main player sniper.png
 2.7 mb	 1.5% Assets/Cay/Source/Cast/Elite female sniper.png
 2.7 mb	 1.5% Assets/Cay/Source/Cast/Heavy enemy.png
 2.7 mb	 1.5% Assets/Cay/Source/Cast/Enemy sniper.png
~~~
**NOT CHECKED** No matching Android category report located in project Logs, project text logs or current and previous Unity Editor logs. No current APK/AAB size verified. Capture a clean Android release BuildReport, per-asset packed bytes, symbols, native libraries, split download and installed bytes separately.
**MEASURED** Historical Verification/Arena/*.txt timestamp gaps in milliseconds, consecutive valid second-column values divided by 1,000,000 assuming nanoseconds. Nearest-rank percentiles. Device, scenario, warm-up and timestamp semantics are unverified. Do not use these short traces as a Mali-G52 baseline.

**MEASURED** applies to every row below.

| File stem | Intervals | Min | p50 | p95 | p99 | Max |
| --- | --- | --- | --- | --- | --- | --- |
| AndroidFrames | 27 | 15.72 | 66.62 | 366.19 | 1366.58 | 1366.58 |
| AndroidRepeat | 62 | 15.87 | 37.41 | 66.14 | 120.05 | 120.05 |
| AndroidRepeat2 | 61 | 9.33 | 46.15 | 76.76 | 99.19 | 99.19 |


## 9. Verdict and priorities

**GUESS** Choose **A (optimize)**. A small scene, two normal fighters, bounded effects, scripted debris and a separate combat model give useful starting points. The excessive-looking counts are concentrated in specific assets and presentation paths. No device trace establishes that broad replacement would help. Escalate to B only for a measured bottleneck that survives narrower changes, such as ArenaSet construction or InkUI page recreation. C would put save migration, combat timing, touch handling, orientation and existing verification at risk.

### Five largest suspected costs, in investigation order

**GUESS** applies to every row below.

| Rank | Suspected cost and evidence pointer | How to distinguish it |
| --- | --- | --- |
| 1 | Full-resolution HDR world, directional shadows and blended layers at the high default (section 6) | Compare matched GPU frame and tiler/fragment times with scale, HDR, shadows and particles isolated. |
| 2 | City geometry and material submissions (section 5), plus repeated farm scenery | Compare Gridlock vs Palm Point visible triangles, shadow casters, batches, SetPass and render-thread time. |
| 3 | Art and readable mesh residency on 2 GB, especially the guide and grip library (sections 5 and 8) | Compare Android texture and mesh snapshots at Home, battle and after returning. Check Android PSS separately. |
| 4 | Synchronous arena and page construction, including preview target recreation (sections 2 and 4) | Compare first and repeated navigation, rotation and retry using allocation stacks and longest frame. |
| 5 | Offscreen animation, skinning and custom poses (section 7) | Measure scoped vs unscoped solver, Animator and skinning time. Check whether hidden bodies still contribute. |

### First five tasks and risks

**GUESS** applies to every row below.

| Order | Action after this audit | Risk and acceptance test |
| --- | --- | --- |
| 1 | Capture the baseline below with a clean release and a matching profiling build. | Development overhead can change the bottleneck. Reproduce stalls in release before calling them player regressions. |
| 2 | Trial the existing low tier as the new-save default on this hardware. Independently test HDR off and shorter or disabled shadows at a fixed cap. | Preserve explicit player settings. Compare scope legibility, cover silhouettes, highlights and touch latency. |
| 3 | Prototype low-detail building facades and fewer material slots for Building1 and Building2. Preserve small spatial groups for culling. | Check both orientations, long sightlines, finish camera, pop-in, shadows and memory. Keep only measured frame wins. |
| 4 | Inspect BackdropShop, BackdropCay, Scope, portraits and hand meshes in Android memory. Trial supported compression and smaller caps selectively, then split long-lived guide references if needed. | Check alpha fringes and text, first-use hitches and memory recovery. Retain CPU access for meshes read by Footwork or SoftCover. |
| 5 | Fix the largest traced spike. Reuse preview targets and recurring UI or cache arena setup if construction dominates. If actor work dominates, gate hidden work with pose tests. | Watch retained pools, stale callbacks and changed poses. Replay retry, rotation while aiming, reload, laser alignment, victory and save restore. |


## 10. Exact measurements to take on device

**NOT CHECKED** All measurements below are pending. Keep one row per device, build, quality, orientation, scenario and run. Save raw traces as well as summary values.

**GUESS** Use a 30 fps baseline (33.33 ms budget) and test 60 fps separately (16.67 ms). As a trial gate, require sustained p95 CPU active and GPU times below the selected budget, report every missed presentation deadline, and flag any gameplay gap over 100 ms. Establish the memory ceiling from the weakest phone under pressure. No fixed safe PSS follows from installed RAM alone.

**NOT CHECKED** Record exact handset, RAM and available RAM at boot, SoC, GPU renderer/core count if exposed, GLES/driver, Android/API, app version and commit, IL2CPP configuration, build flags, current URP asset, saved high flag, frame cap, physical resolution, actual render dimensions and refresh. Hold brightness, battery saver, background load, starting temperature, charging state and refresh constant. Use a 2 GB and 3 GB G52 phone if possible. Document any substitution.

**NOT CHECKED** Run a non-development release for pacing, thermal and memory validation. Use an otherwise matched Development build for Unity Profiler Timeline, Rendering, UI, Audio, Physics and Memory, with Deep Profile off. Use separate runs for allocation call stacks, memory snapshots and frame captures. Use Perfetto FrameTimeline where supported, or SurfaceFlinger presentation timestamps. Use a supported Mali counter tool for GPU detail. Record unavailable counters explicitly. CPU wait markers alone cannot establish GPU time.

**NOT CHECKED** Capture five process-cold launches per device, force-stopping between runs without deleting player data. Record first-ever install launch separately. Measure tap to first presented frame, interactive Home, first input response, StartBattle to controllable frame, first shot, first sound, first effect and first scope. Report all samples, median and worst in ms.

**NOT CHECKED** For both quality settings and both orientations repeat each route three times. Warm up for 30 s then collect 120 s of steady gameplay per route, replaying as necessary and tagging loads separately. Use identical equipment and input paths. Include Palm Point (0), Dust Patrol (6, bags), Haywire (8, hay), Gridlock (10, buildings) and Heavy Lift (13, harbour). Capture unscoped movement, scope, rapid fire, reload, defense laser, cover collapse plus barrel burst, cash pickup, slow-motion win, loss and results. Separately run Home to Crew, change all four actors, inspect weapons, open chest, rotate ten times, retry ten matches and return Home. Include background/resume.

**NOT CHECKED** Collect the following metrics in every applicable segment.

**NOT CHECKED** applies to every row below.

| Area | Record and compare |
| --- | --- |
| Presentation | Frame count and elapsed time, presented fps, interval p50/p90/p95/p99/max ms, missed vsync count and percentage over target budget, over 50 ms and over 100 ms. Keep loading and steady samples separate. |
| CPU | Main, render and worker active ms at p50/p95/p99 and worst-frame stack. Separate pacing, sync and present waits. Attribute scripts, animation, skinning, physics, Canvas rebuilds, culling, uploads and shader creation. |
| GPU | GPU frame and pass ms, utilization, frequency, vertex/tiler and fragment activity, bandwidth and overdraw if available. Capture normal city, scoped burst, shadow map and Crew preview. Record target sizes, formats, stores, resolves and copies. |
| Submission | Visible and shadow triangles, vertices, draw calls, batches, SetPass, SRP batch breaks and reasons, instanced draws, renderer and caster count, UI batches, particles alive, layers and active cameras. Capture typical and peak frames. |
| Memory | At launch, idle Home, Crew, each arena, burst, retry 1/5/10, Home after 60 s and resume, record total PSS/RSS, private dirty, graphics/EGL if exposed, native, managed used/reserved, Unity tracked/untracked, textures by name/format/mips, meshes, buffers, RTs, audio, materials and object counts in MiB or counts. Do not sum overlapping tools. |
| GC and lifetime | Bytes per frame, allocations per action, collections per minute and pause ms, peak transition overlap, retained object counts and PSS change per retry. Check low-memory callbacks, process death, ANRs and logcat. |
| Actors and collision | Per-frame maximum active and allocated Animators, enabled and visible skins, bones, solver calls and ms, enabled colliders by type, rigidbodies, raycasts per frame, cooks and physics steps/ms. Sample before and after soft collapse and during retry overlap. |
| Audio and input | Active voices, DSP and streaming CPU, clip load/decode ms and underruns. Measure tap-to-visible-shot latency over 20 shots with high-speed video, median and p95, and rotation-to-stable-HUD ms. |
| Sustained load | Loop the worst arena 30 minutes per tier. Log battery temperature, thermal state, CPU/GPU clocks, pacing and PSS every 30 s. Compare first and last five minutes, throttling onset, crash or OS kill. |
| Isolation | At fixed cap and camera vary only one of render scale, shadows, HDR, VFX, preview, building detail or hidden actor work per diagnostic build. Report deltas in p95 ms and peak MiB. The existing high switch changes several at once. |
| Build | Save clean release category log, per-asset packed sizes, GLES variant counts before/after stripping, APK or delivered split bytes, native libraries, app data and cache after first complete tour. |

**NOT CHECKED** Example readouts during a separate diagnostic run. Sample memory at the checkpoints above. Retain timestamps and correlate with the route. These commands were not run.

~~~text
adb shell dumpsys meminfo com.crossfirecay.palmpoint
adb shell dumpsys thermalservice
adb shell dumpsys battery
adb shell dumpsys display
adb shell dumpsys SurfaceFlinger --list
~~~

## Appendix A. Packages

**READ FROM FILES** Depth 0 is direct. For Git packages the final column includes the resolved commit where recorded.

**READ FROM FILES** applies to every row below.

| Package | Depth | Source | Lock version or reference |
| --- | --- | --- | --- |
| com.coplaydev.unity-mcp | 0 | git | https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main @ 81542a7e86292b5c4c21b1782c5af23b567f45ce |
| com.unity.ai.navigation | 0 | registry | 2.0.14 |
| com.unity.burst | 2 | registry | 1.8.30 |
| com.unity.collab-proxy | 0 | registry | 2.13.6 |
| com.unity.collections | 2 | registry | 2.6.8 |
| com.unity.ext.nunit | 1 | builtin | 2.0.5 |
| com.unity.ide.rider | 0 | registry | 3.0.40 |
| com.unity.ide.visualstudio | 0 | registry | 2.0.26 |
| com.unity.inputsystem | 0 | registry | 1.20.0 |
| com.unity.mathematics | 2 | registry | 1.3.3 |
| com.unity.multiplayer.center | 0 | builtin | 1.0.1 |
| com.unity.nuget.mono-cecil | 3 | registry | 1.11.6 |
| com.unity.nuget.newtonsoft-json | 1 | registry | 3.2.2 |
| com.unity.render-pipelines.core | 1 | builtin | 17.3.0 |
| com.unity.render-pipelines.universal | 0 | builtin | 17.3.0 |
| com.unity.render-pipelines.universal-config | 1 | builtin | 17.0.3 |
| com.unity.searcher | 2 | registry | 4.9.5 |
| com.unity.shadergraph | 1 | builtin | 17.3.0 |
| com.unity.test-framework | 0 | builtin | 1.6.0 |
| com.unity.test-framework.performance | 3 | registry | 3.5.0 |
| com.unity.timeline | 0 | registry | 1.8.13 |
| com.unity.ugui | 0 | builtin | 2.0.0 |
| com.unity.visualscripting | 0 | registry | 1.9.12 |
| com.unity.modules.accessibility | 0 | builtin | 1.0.0 |
| com.unity.modules.adaptiveperformance | 0 | builtin | 1.0.0 |
| com.unity.modules.ai | 0 | builtin | 1.0.0 |
| com.unity.modules.androidjni | 0 | builtin | 1.0.0 |
| com.unity.modules.animation | 0 | builtin | 1.0.0 |
| com.unity.modules.assetbundle | 0 | builtin | 1.0.0 |
| com.unity.modules.audio | 0 | builtin | 1.0.0 |
| com.unity.modules.cloth | 0 | builtin | 1.0.0 |
| com.unity.modules.director | 0 | builtin | 1.0.0 |
| com.unity.modules.hierarchycore | 1 | builtin | 1.0.0 |
| com.unity.modules.imageconversion | 0 | builtin | 1.0.0 |
| com.unity.modules.imgui | 0 | builtin | 1.0.0 |
| com.unity.modules.jsonserialize | 0 | builtin | 1.0.0 |
| com.unity.modules.particlesystem | 0 | builtin | 1.0.0 |
| com.unity.modules.physics | 0 | builtin | 1.0.0 |
| com.unity.modules.physics2d | 0 | builtin | 1.0.0 |
| com.unity.modules.screencapture | 0 | builtin | 1.0.0 |
| com.unity.modules.subsystems | 1 | builtin | 1.0.0 |
| com.unity.modules.terrain | 0 | builtin | 1.0.0 |
| com.unity.modules.terrainphysics | 0 | builtin | 1.0.0 |
| com.unity.modules.tilemap | 0 | builtin | 1.0.0 |
| com.unity.modules.ui | 0 | builtin | 1.0.0 |
| com.unity.modules.uielements | 0 | builtin | 1.0.0 |
| com.unity.modules.umbra | 0 | builtin | 1.0.0 |
| com.unity.modules.unityanalytics | 0 | builtin | 1.0.0 |
| com.unity.modules.unitywebrequest | 0 | builtin | 1.0.0 |
| com.unity.modules.unitywebrequestassetbundle | 0 | builtin | 1.0.0 |
| com.unity.modules.unitywebrequestaudio | 0 | builtin | 1.0.0 |
| com.unity.modules.unitywebrequesttexture | 0 | builtin | 1.0.0 |
| com.unity.modules.unitywebrequestwww | 0 | builtin | 1.0.0 |
| com.unity.modules.vectorgraphics | 0 | builtin | 1.0.0 |
| com.unity.modules.vehicles | 0 | builtin | 1.0.0 |
| com.unity.modules.video | 0 | builtin | 1.0.0 |
| com.unity.modules.vr | 0 | builtin | 1.0.0 |
| com.unity.modules.wind | 0 | builtin | 1.0.0 |
| com.unity.modules.xr | 0 | builtin | 1.0.0 |


## Appendix B. Prefab inventory

**MEASURED** Counts are explicit YAML documents and serialized material list entries, including null slots and particle trail entries. GO means GameObject, SMR skinned renderer, MR regular mesh renderer, PS particle system and MB MonoBehaviour. Slots are neither unique materials nor draw counts.

**MEASURED** applies to every row below.

| Prefab | GO | Animator | SMR | MR | PS | Lights | MB | Slots |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Assets/Cay/Production/Advanced sniper rifle.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/boat-row-large.prefab | 3 | 0 | 0 | 2 | 0 | 0 | 0 | 2 |
| Assets/Cay/Production/Body armor.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Cash bundle.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/CFXR Explosion 1.prefab | 7 | 0 | 0 | 0 | 6 | 0 | 0 | 12 |
| Assets/Cay/Production/CFXR Flash.prefab | 6 | 0 | 0 | 0 | 5 | 0 | 0 | 10 |
| Assets/Cay/Production/CFXR Hit A (Red).prefab | 7 | 0 | 0 | 0 | 6 | 0 | 0 | 12 |
| Assets/Cay/Production/CFXR Hit D 3D (Yellow).prefab | 4 | 0 | 0 | 0 | 3 | 0 | 0 | 6 |
| Assets/Cay/Production/CFXR2 Ground Hit.prefab | 2 | 0 | 0 | 0 | 2 | 0 | 0 | 4 |
| Assets/Cay/Production/CFXR3 Hit Misc F Smoke.prefab | 2 | 0 | 0 | 0 | 2 | 0 | 0 | 4 |
| Assets/Cay/Production/CFXR4 Firework 1 Cyan-Purple (HDR).prefab | 2 | 0 | 0 | 0 | 1 | 0 | 0 | 2 |
| Assets/Cay/Production/Coastal rock.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Damaged concrete block.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Elite female sniper.prefab | 43 | 1 | 1 | 0 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Enemy sniper.prefab | 43 | 1 | 1 | 0 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Explosive barrel.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/flag-high.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/green bunch (1).prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/green bunch.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Heavy enemy.prefab | 43 | 1 | 1 | 0 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Intact concrete block.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Legendary sniper rifle.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Main player sniper.prefab | 35 | 1 | 1 | 0 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/mast-ropes.prefab | 4 | 0 | 0 | 3 | 0 | 0 | 0 | 3 |
| Assets/Cay/Production/Palm tree.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Protective helmet.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Reward chest.prefab | 6 | 0 | 0 | 3 | 0 | 0 | 0 | 3 |
| Assets/Cay/Production/ship-large.prefab | 7 | 0 | 0 | 6 | 0 | 0 | 0 | 6 |
| Assets/Cay/Production/ship-wreck.prefab | 17 | 0 | 0 | 16 | 0 | 0 | 0 | 16 |
| Assets/Cay/Production/Standard sniper rifle.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/structure-fence.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/structure-platform-dock.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/structure-roof.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/tower-watch.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Production/Wooden supply crate.prefab | 2 | 0 | 0 | 1 | 0 | 0 | 0 | 1 |
| Assets/Cay/Resources/Impacts/WFX_BImpact Concrete NoCollision.prefab | 2 | 0 | 0 | 0 | 2 | 0 | 0 | 4 |
| Assets/Cay/Resources/Impacts/WFX_BImpact Metal.prefab | 2 | 0 | 0 | 0 | 2 | 0 | 0 | 4 |
| Assets/Cay/Resources/Impacts/WFX_BImpact Sand.prefab | 3 | 0 | 0 | 0 | 3 | 0 | 0 | 6 |
| Assets/Cay/Resources/Impacts/WFX_BImpact Wood NoCollision.prefab | 2 | 0 | 0 | 0 | 2 | 0 | 0 | 4 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Explosions/CFXR Explosion 1.prefab | 7 | 0 | 0 | 0 | 6 | 1 | 1 | 12 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Explosions/CFXR4 Firework 1 Cyan-Purple (HDR).prefab | 2 | 0 | 0 | 0 | 1 | 1 | 1 | 2 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR Hit A (Red).prefab | 7 | 0 | 0 | 0 | 6 | 1 | 1 | 12 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR Hit D 3D (Yellow).prefab | 4 | 0 | 0 | 0 | 3 | 1 | 1 | 6 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Impacts/CFXR2 Ground Hit.prefab | 2 | 0 | 0 | 0 | 2 | 0 | 1 | 4 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Misc/CFXR Flash.prefab | 6 | 0 | 0 | 0 | 5 | 1 | 1 | 10 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Misc/CFXR3 Hit Misc F Smoke.prefab | 2 | 0 | 0 | 0 | 2 | 0 | 1 | 4 |


## Appendix C. Runtime call sites

**MEASURED** Line numbers by textual match, outside Editor folders in Assets/Cay. The scan includes matching declarations, custom Find, Duel.FindOpening (combat logic), mixer group lookup and array searches, construction and teardown. It excludes comments beginning with // and does not infer frequency. A dash indicates no match.

**MEASURED** applies to every row below.

| Cay file | Find family | GetComponent family | Instantiate | Destroy | Query or copy | Resources.Load |
| --- | --- | --- | --- | --- | --- | --- |
| ArenaSet.cs | - | 72, 150, 151, 167, 205, 234, 235, 437 | 70, 204 | 457, 458 | 229 | 67, 83, 110, 155 |
| BattleUI.cs | - | - | - | - | - | - |
| Breakage.cs | - | - | - | 193 | - | - |
| CayBook.cs | 85, 86, 87 | - | - | - | - | - |
| CayGame.cs | 381 | - | - | 35, 142, 261 | - | - |
| CombatVfx.cs | 52 | 55, 67 | 53 | 136, 137, 138 | - | 51 |
| Controls.cs | 80 | - | - | - | - | - |
| Crew.cs | - | - | - | - | - | 110 |
| Duel.cs | 256, 281, 282 | - | - | - | - | - |
| Feedback.cs | 18 | - | - | - | - | - |
| Footwork.cs | - | 117 | - | - | - | - |
| GripLibrary.cs | - | - | - | - | - | - |
| InkUI.cs | 95 | 79, 101 | - | 78 | - | 119 |
| Inspection.cs | - | 44 | 56 | 87, 88 | - | - |
| Island.cs | - | 118, 120, 151, 202 | 98 | 142, 193, 202, 203 | - | - |
| Menus.cs | - | - | - | - | - | - |
| Operations.cs | - | - | - | - | - | 43 |
| Performer.cs | - | 20 | 18, 24, 42 | - | - | - |
| Profile.cs | 10, 11 | - | - | - | 21, 30 | - |
| RifleGrip.cs | - | 95 | - | - | - | 94 |
| SoftCover.cs | - | 40, 42, 49, 59 | - | 64, 210, 211 | - | 70 |
| VictoryShot.cs | - | - | - | 120, 121, 122 | - | - |
| WideBattle.cs | - | - | - | - | - | - |
| WideMenus.cs | - | - | - | - | - | - |


## Appendix D. Largest 30 Assets payloads


**MEASURED** applies to every row below.

| Rank | Path | Bytes | MiB |
| --- | --- | --- | --- |
| 1 | Assets/Cay/Resources/GripLibrary.asset | 10994200 | 10.48 |
| 2 | Assets/Cay/Source/Cast/Main player sniper.fbx | 5751776 | 5.49 |
| 3 | Assets/Cay/Source/Cast/Heavy enemy.fbx | 5561552 | 5.30 |
| 4 | Assets/Cay/Source/Compare/Main player sniper.fbx | 5488604 | 5.23 |
| 5 | Assets/Cay/Source/Cast/Elite female sniper.fbx | 5343136 | 5.10 |
| 6 | Assets/Cay/Source/Cast/Enemy sniper.fbx | 5236928 | 4.99 |
| 7 | Assets/Cay/Source/Compare/Heavy enemy.fbx | 5233836 | 4.99 |
| 8 | Assets/Cay/Source/Cast/Main player sniper.png | 5131083 | 4.89 |
| 9 | Assets/Cay/Source/Compare/Elite female sniper.fbx | 5044028 | 4.81 |
| 10 | Assets/Cay/Source/Compare/Enemy sniper.fbx | 4933516 | 4.70 |
| 11 | Assets/Cay/Source/Cast/Heavy enemy.png | 4807182 | 4.58 |
| 12 | Assets/Cay/Source/Cast/Elite female sniper.png | 4682731 | 4.47 |
| 13 | Assets/Cay/Source/Cast/Enemy sniper.png | 4577107 | 4.37 |
| 14 | Assets/Cay/Resources/Arenas/Home2.png | 2654838 | 2.53 |
| 15 | Assets/Cay/Resources/Arenas/Home3.png | 2615326 | 2.49 |
| 16 | Assets/Cay/Resources/Arenas/Brick.png | 2588670 | 2.47 |
| 17 | Assets/Cay/Resources/Arenas/Home4.png | 2448102 | 2.33 |
| 18 | Assets/Cay/Resources/Arenas/Home1.png | 2351920 | 2.24 |
| 19 | Assets/Cay/Source/Art/BackdropCay.png | 2209578 | 2.11 |
| 20 | Assets/Cay/Resources/Arenas/Trail.png | 2195108 | 2.09 |
| 21 | Assets/Cay/Resources/Arenas/Walk.png | 2165775 | 2.07 |
| 22 | Assets/Cay/Resources/Arenas/Meadow.png | 2163173 | 2.06 |
| 23 | Assets/Cay/Resources/Arenas/Field.png | 2098702 | 2.00 |
| 24 | Assets/Cay/Resources/Arenas/Dune.png | 2065303 | 1.97 |
| 25 | Assets/Cay/Source/Props/Stone.png | 1983188 | 1.89 |
| 26 | Assets/Cay/Source/Art/BackdropShop.png | 1979447 | 1.89 |
| 27 | Assets/Cay/Source/Props/Sand.png | 1945060 | 1.85 |
| 28 | Assets/Cay/Resources/Arenas/Street.png | 1889126 | 1.80 |
| 29 | Assets/Cay/Resources/Arenas/Quay.png | 1846558 | 1.76 |
| 30 | Assets/Cay/Resources/Arenas/Planks.png | 1805562 | 1.72 |


## Appendix E. Mesh inventory

**MEASURED** Binary FBX Objects parsed directly. Triangles sum n-2 per polygon from PolygonVertexIndex, once per geometry definition. Mats counts material definitions per file. Each geometry lists triangles / distinct LayerElementMaterial index values. Zero indices means none encoded, not necessarily no rendered material. RW is ModelImporter isReadable. Motion files with no geometry are included. These are source counts before import welding, triangulation changes, instancing or renderer overrides.

**MEASURED** applies to every row below.

| FBX | Geometries | Triangles | Mats | Geometry triangles / indices | RW | Auto colliders |
| --- | --- | --- | --- | --- | --- | --- |
| Assets/Cay/Resources/Arenas/Building1_Large.fbx | 1 | 41788 | 7 | Cube 41788/7 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Building2_Large.fbx | 1 | 15072 | 9 | Cube.007 15072/7 | 0 | 0 |
| Assets/Cay/Source/Cast/Heavy enemy.fbx | 1 | 11972 | 1 | tripo_node_db6bf8bd 11972/1 | 1 | 0 |
| Assets/Cay/Source/Compare/Heavy enemy.fbx | 1 | 11972 | 1 | tripo_node_db6bf8bd 11972/1 | 1 | 0 |
| Assets/Cay/Source/Cast/Elite female sniper.fbx | 1 | 9958 | 1 | tripo_node_e21990ee 9958/1 | 1 | 0 |
| Assets/Cay/Source/Compare/Elite female sniper.fbx | 1 | 9958 | 1 | tripo_node_e21990ee 9958/1 | 1 | 0 |
| Assets/Cay/Source/Cast/Main player sniper.fbx | 1 | 9886 | 1 | tripo_node_3c423fc5 9886/1 | 1 | 0 |
| Assets/Cay/Source/Compare/Main player sniper.fbx | 1 | 9886 | 1 | tripo_node_3c423fc5 9886/1 | 1 | 0 |
| Assets/Cay/Source/Cast/Enemy sniper.fbx | 1 | 9852 | 1 | tripo_node_c5fd586a 9852/1 | 1 | 0 |
| Assets/Cay/Source/Compare/Enemy sniper.fbx | 1 | 9852 | 1 | tripo_node_c5fd586a 9852/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/Building4.fbx | 1 | 9740 | 7 | Cube.001 9740/7 | 0 | 0 |
| Assets/Cay/Source/Props/Reward chest.fbx | 3 | 8612 | 3 | Mesh_0 3558/1, Mesh_1 9/1, Mesh_2 5045/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/TowerWindmill.fbx | 2 | 7827 | 7 | Cylinder.008 4915/7, Cylinder.006 2912/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Building3_Big.fbx | 1 | 7004 | 6 | Cube.001 7004/6 | 0 | 0 |
| Assets/Cay/Source/Props/Legendary sniper rifle.fbx | 1 | 6906 | 1 | tripo_mesh_4218ed11 6906/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/Tractor.fbx | 1 | 5738 | 1 | tripo_mesh_7f98de59 5738/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Jeep.fbx | 1 | 5702 | 1 | tripo_mesh_b8d0e37d 5702/1 | 0 | 0 |
| Assets/Cay/Source/Props/Standard sniper rifle.fbx | 1 | 5668 | 1 | tripo_mesh_888897c4 5668/1 | 1 | 0 |
| Assets/Cay/Source/Props/Advanced sniper rifle.fbx | 1 | 5652 | 1 | tripo_mesh_4be176d0 5652/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/BagsPieces.fbx | 9 | 5360 | 0 | Section0 502/0, Section1 638/0, Section2 442/0, Section3 594/0, Section4 996/0, Section5 834/0, Section6 290/0, Section7 526/0, Section8 538/0 | 1 | 0 |
| Assets/Cay/Resources/Arenas/HayPieces.fbx | 9 | 5347 | 0 | Section0 468/0, Section1 570/0, Section2 461/0, Section3 692/0, Section4 600/0, Section5 574/0, Section6 785/0, Section7 556/0, Section8 641/0 | 1 | 0 |
| Assets/Cay/Resources/Arenas/BigBarn.fbx | 5 | 4224 | 4 | Cube.034 3384/4, Cube.009 232/3, Cube.012 232/3, Cube.017 188/2, Cube.016 188/2 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Tent.fbx | 1 | 3726 | 1 | tripo_mesh_1c34332b 3726/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Locker.fbx | 1 | 3120 | 5 | Cube.021 3120/5 | 0 | 0 |
| Assets/Cay/Resources/Arenas/WaterTower.fbx | 1 | 2507 | 3 | Cube.006 2507/3 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Ruptured.fbx | 1 | 2480 | 1 | tripo_mesh_94b28e18 2480/1 | 0 | 0 |
| Assets/Cay/Source/Props/ship-wreck.fbx | 16 | 2282 | 1 | Scene 1118/1, Scene 72/1, Scene 72/1, Scene 72/1, Scene 72/1, Scene 72/1, Scene 72/1, Scene 72/1, Scene 72/1, Scene 72/1, Scene 84/1, Scene 24/1, Scene 144/1, Scene 36/1, Scene 144/1, Scene 84/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/SmallBarn.fbx | 4 | 2176 | 4 | Cube.013 1568/4, Cube.008 232/3, Cube.023 188/2, Cube.022 188/2 | 0 | 0 |
| Assets/Cay/Source/Props/Palm tree.fbx | 1 | 1992 | 1 | tripo_mesh_3fef5358 1992/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/Bags.fbx | 1 | 1934 | 1 | tripo_mesh_1dd54e5e 1934/1 | 0 | 0 |
| Assets/Cay/Source/Props/Body armor.fbx | 1 | 1924 | 1 | tripo_mesh_b40805b3 1924/1 | 1 | 0 |
| Assets/Cay/Source/Props/Protective helmet.fbx | 1 | 1872 | 1 | tripo_mesh_9db77bad 1872/1 | 1 | 0 |
| Assets/Cay/Source/Props/ship-large.fbx | 6 | 1849 | 1 | Scene 1225/1, Scene 88/1, Scene 180/1, Scene 180/1, Scene 88/1, Scene 88/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/house1.002.fbx | 6 | 1618 | 2 | house1.002 1150/2, Cube.010 180/1, Cube.013 72/1, Cube.014 72/1, Cube.015 72/1, Cube.001 72/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/OpenBarn.fbx | 1 | 1612 | 5 | Cube.045 1612/5 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Silo.fbx | 1 | 1592 | 5 | Cylinder.007 1592/5 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Windmill.fbx | 2 | 1440 | 2 | Cube.020 716/2, Cube.021 724/2 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Hay.fbx | 1 | 1428 | 1 | tripo_mesh_7352d396 1428/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Fence.fbx | 1 | 1412 | 1 | tripo_mesh_4411d087 1412/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Steel.fbx | 1 | 1342 | 1 | tripo_mesh_9d4cd777 1342/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Freight.fbx | 1 | 1336 | 2 | Cube.012 1336/2 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Police_car.fbx | 5 | 1316 | 1 | Cylinder.005 144/1, Cylinder.006 144/1, Cylinder.007 144/1, Cylinder.008 144/1, Cube.003 740/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Taxi.fbx | 5 | 1256 | 1 | Cylinder.013 144/1, Cylinder.014 144/1, Cylinder.015 144/1, Cylinder.016 144/1, Cube.005 680/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Car_Hatchback.fbx | 5 | 1194 | 1 | Cylinder.001 144/1, Cylinder.002 144/1, Cylinder.003 144/1, Cylinder.004 144/1, Cube.002 618/1 | 0 | 0 |
| Assets/Cay/Source/Props/green bunch (1).fbx | 1 | 992 | 1 | tripo_mesh_3b1e0a20 992/1 | 1 | 0 |
| Assets/Cay/Source/Props/green bunch.fbx | 1 | 988 | 1 | tripo_mesh_63c39fcc 988/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/house9.002.fbx | 4 | 973 | 2 | house9.002 649/2, Cube.012 180/1, Cube.002 72/1, Cube.018 72/1 | 0 | 0 |
| Assets/Cay/Source/Props/Explosive barrel.fbx | 1 | 960 | 1 | tripo_mesh_e2ad14b9 960/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/house6.002.fbx | 2 | 912 | 2 | house6.002 732/2, Cube.011 180/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Reservoir.fbx | 1 | 872 | 3 | Cylinder.030 872/3 | 0 | 0 |
| Assets/Cay/Resources/Arenas/cactus_2.001.fbx | 1 | 840 | 3 | cactus_2.001 840/3 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Wheat.fbx | 1 | 770 | 1 | tripo_mesh_f61f055d 770/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Ducts.fbx | 1 | 688 | 3 | Cylinder.024 688/2 | 0 | 0 |
| Assets/Cay/Source/Props/Coastal rock.fbx | 1 | 680 | 1 | tripo_mesh_310ad62d 680/1 | 1 | 0 |
| Assets/Cay/Source/Props/Wooden supply crate.fbx | 1 | 618 | 1 | tripo_mesh_125cd6c1 618/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/cactus_3.005.fbx | 1 | 576 | 1 | cactus_3.005 576/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/trafficlight_A.fbx | 1 | 508 | 1 | trafficlight_A 508/1 | 0 | 0 |
| Assets/Cay/Source/Props/Cash bundle.fbx | 1 | 496 | 1 | tripo_mesh_ee77ad48 496/1 | 1 | 0 |
| Assets/Cay/Source/Props/Intact concrete block.fbx | 1 | 496 | 1 | tripo_mesh_99464c31 496/1 | 1 | 0 |
| Assets/Cay/Source/Props/Damaged concrete block.fbx | 1 | 432 | 1 | tripo_mesh_3b05c763 432/1 | 1 | 0 |
| Assets/Cay/Source/Props/structure-fence.fbx | 1 | 356 | 1 | Scene 356/1 | 1 | 0 |
| Assets/Cay/Source/Props/mast-ropes.fbx | 3 | 350 | 1 | Scene 128/1, Scene 136/1, Scene 86/1 | 1 | 0 |
| Assets/Cay/Source/Props/structure-roof.fbx | 1 | 348 | 1 | Scene 348/1 | 1 | 0 |
| Assets/Cay/Source/Props/structure-platform-dock.fbx | 1 | 324 | 1 | Scene 324/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/Cargo.fbx | 1 | 264 | 2 | Cube.038 264/2 | 0 | 0 |
| Assets/Cay/Source/Props/tower-watch.fbx | 1 | 248 | 1 | Scene 248/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/rock_1.001.fbx | 1 | 228 | 3 | rock_1.001 228/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/firehydrant.fbx | 1 | 180 | 1 | firehydrant 180/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Skid.fbx | 1 | 176 | 1 | Cube.001 176/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/streetlight.fbx | 1 | 176 | 1 | streetlight 176/1 | 0 | 0 |
| Assets/Cay/Source/Props/boat-row-large.fbx | 2 | 174 | 1 | Scene 118/1, Scene 56/1 | 1 | 0 |
| Assets/Cay/Source/Props/flag-high.fbx | 1 | 144 | 1 | Scene 144/1 | 1 | 0 |
| Assets/Cay/Resources/Arenas/dumpster.fbx | 1 | 126 | 1 | dumpster 126/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/rock_2.007.fbx | 1 | 76 | 4 | rock_2.007 76/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/bush.fbx | 1 | 72 | 1 | bush 72/1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/bench.fbx | 1 | 44 | 1 | bench 44/1 | 0 | 0 |
| Assets/Cay/Source/Motions/Crouch Strafe Run Left.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Crouch To Standing With Rifle.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Crouch Walk Strafe Left.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Crouch Walk Strafe Right.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Crouched Run.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Crouched Strafe Run.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Death From Front Headshot.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Death.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Dying.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Firing Rifle.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Hit Reaction (1).fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Hit Reaction (2).fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Hit Reaction.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Idle Aiming.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Idle Crouching.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Reload.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Reloading.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Rifle Aiming Idle.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Rifle Idle (1).fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Rifle Idle.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Rifle Run.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Rifle Start Run.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Run Left.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Run Right.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Shoot Rifle.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Stand To Crouch.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Strafe Left.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Strafe Right.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Victory Idle (1).fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Victory Idle.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Victory.fbx | 0 | 0 | 0 | - | 1 | 0 |
| Assets/Cay/Source/Motions/Walking.fbx | 0 | 0 | 0 | - | 1 | 0 |

**MEASURED** Native Unity mesh documents use triangle indexCount divided by three. Submeshes are potential slots. Materials belong to renderers. Grip palms use one paint each.

**MEASURED** applies to every row below.

| Asset | Mesh | Triangles | Submeshes | RW |
| --- | --- | --- | --- | --- |
| Assets/Cay/Resources/GripLibrary.asset | Rook forearms | 9251 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Viper Tidewatch left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Viper Reef Runner right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Rook Sunbreaker left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Rook Reef Runner right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Viper Sunbreaker left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Viper Tidewatch right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Brick Tidewatch right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Scout Tidewatch right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Brick Reef Runner left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Brick Reef Runner right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Viper Reef Runner left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Viper forearms | 9329 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Brick forearms | 11111 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Rook Sunbreaker right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Brick Sunbreaker left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Brick Sunbreaker right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Scout forearms | 9262 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Rook Tidewatch right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Scout Reef Runner right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Rook Reef Runner left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Rook Tidewatch left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Scout Sunbreaker left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Scout Reef Runner left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Scout Sunbreaker right | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Scout Tidewatch left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Brick Tidewatch left | 3100 | 1 | 1 |
| Assets/Cay/Resources/GripLibrary.asset | Viper Sunbreaker right | 3100 | 1 | 1 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr spikes impact mesh.asset | cfxr spikes impact mesh | 106 | 1 | 1 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Meshes/cfxr ring mesh local space smoother.asset | cfxr ring mesh local space smoother | 50 | 1 | 1 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Meshes/cfxr ring mesh.asset | cfxr ring mesh | 26 | 1 | 1 |

**READ FROM FILES** Generated single-material meshes include three Island.Surface grids at 216 triangles each (36 segments x 6), Breakage.Solid rubble 24 and plank 32, SoftCover.Scatter hay 330 and sand 234, VictoryShot 320. ArenaSet combines selected cube fittings per group. **NOT CHECKED** Exact runtime combined meshes and dynamic UI or particle geometry.

## Appendix F. Texture imports

**READ FROM FILES** Path extension gives source encoding. Dimensions come from PNG, JPEG or TGA headers. Platform columns use the default unless Android override is enabled. Max is import cap, Fmt -1 Auto, Comp 0 uncompressed or 1 compressed. Flags use 1 for enabled. RW is Read/Write. Stream is mip streaming. Runtime-created targets and textures are outside this list.

**MEASURED** applies to every row below.

| Source | Pixels | Rule | Max | Fmt | Comp | Crunch | Mips | RW | Stream |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Assets/Cay/Resources/Operative0.png | 256x256 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Operative1.png | 256x256 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Operative2.png | 256x256 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Operative3.png | 256x256 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Bags.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Basin.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Brick.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Cladding.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Dune.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Fence.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Field.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Hay.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Home1.png | 1672x941 | Default | 2048 | -1 | 1 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Home2.png | 1672x941 | Default | 2048 | -1 | 1 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Home3.png | 1672x941 | Default | 2048 | -1 | 1 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Home4.png | 1672x941 | Default | 2048 | -1 | 1 | 0 | 0 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Jeep.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Meadow.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Planks.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Preview1.jpg | 800x450 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Preview2.jpg | 800x450 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Preview3.jpg | 800x450 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Preview4.jpg | 800x450 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Quay.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Ruptured.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Steel.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Street.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Tent.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Tractor.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Trail.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Walk.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Arenas/Wheat.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Impacts/WFX_T_GlowCircle A8.png | 64x64 | Default | 512 | -1 | 0 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Impacts/WFX_T_SmallDots A8.png | 128x128 | Default | 512 | -1 | 0 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Impacts/WFX_T_SmokeLoopAlpha.tga | 256x256 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Resources/Impacts/WFX_T_Sparks Metal A8.png | 128x128 | Default | 512 | -1 | 0 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Art/BackdropCay.png | 1672x941 | Default | 2048 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/BackdropShop.png | 1672x941 | Default | 2048 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge0.png | 360x354 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge1.png | 346x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge2.png | 360x350 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge3.png | 360x337 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge4.png | 348x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge5.png | 360x296 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge6.png | 275x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge7.png | 318x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Badge8.png | 360x327 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst0.png | 360x336 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst1.png | 360x334 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst2.png | 360x206 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst3.png | 360x277 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst4.png | 360x346 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst5.png | 360x267 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst6.png | 360x242 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst7.png | 307x309 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Burst8.png | 357x318 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear0.png | 360x303 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear1.png | 360x294 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear2.png | 360x304 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear3.png | 358x327 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear4.png | 336x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear5.png | 292x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear6.png | 360x288 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear7.png | 360x290 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Gear8.png | 299x328 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon0.png | 286x344 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon1.png | 357x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon2.png | 359x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon3.png | 336x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon4.png | 360x237 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon5.png | 324x332 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon6.png | 272x313 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon7.png | 360x325 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Icon8.png | 327x328 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate0.png | 360x319 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate1.png | 360x275 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate2.png | 273x360 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate3.png | 360x145 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate4.png | 360x149 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate5.png | 360x143 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate6.png | 360x134 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate7.png | 360x158 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Plate8.png | 321x314 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Scope.png | 1254x1254 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word0.png | 360x320 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word1.png | 360x305 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word2.png | 360x293 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word3.png | 360x296 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word4.png | 360x290 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word5.png | 360x247 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word6.png | 360x290 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word7.png | 360x306 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Art/Word8.png | 360x317 | Default | 1024 | -1 | 0 | 0 | 0 | 0 | 0 |
| Assets/Cay/Source/Cast/Elite female sniper.png | 2048x2048 | Default | 2048 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Cast/Enemy sniper.png | 2048x2048 | Default | 2048 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Cast/Heavy enemy.png | 2048x2048 | Default | 2048 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Cast/Main player sniper.png | 2048x2048 | Default | 2048 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Advanced sniper rifle.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Body armor.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Cash bundle.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Coastal rock.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/colormap.png | 512x512 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Damaged concrete block.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Explosive barrel.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/green bunch (1).jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/green bunch.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Intact concrete block.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Legendary sniper rifle.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Palm tree.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Protective helmet.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Reward chest0.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Reward chest15.jpg | 32x32 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Reward chest2.jpg | 1024x1024 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Sand.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Standard sniper rifle.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Stone.png | 1254x1254 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Wave.png | 1254x1254 | Default | 1024 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/Cay/Source/Props/Wooden supply crate.jpg | 2048x2048 | Default | 512 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr hit triangle 2.png | 128x256 | Default | 128 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr hit triangle diamond dissolve.png | 128x256 | Default | 128 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr hit triangle dissolve.png | 128x256 | Default | 128 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr hit triangle.png | 128x256 | Default | 128 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr smoke cloud x4 dissolve.png | 512x512 | Default | 128 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr smoke cloud x4.png | 512x512 | Default | 256 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr spikes impact.png | 512x512 | Default | 256 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr stretch sipkes blur x2.png | 512x512 | Default | 256 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr stretch sipkes dissolve smooth x2.png | 512x512 | Default | 256 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr stretch trait blur.png | 512x128 | Default | 64 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr stretch trait.png | 512x128 | Default | 64 | -1 | 1 | 0 | 1 | 0 | 0 |
| Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr stretch triangle fade.png | 512x256 | Default | 64 | -1 | 1 | 0 | 1 | 0 | 0 |


## Appendix G. WAV sources

**MEASURED** Source headers under Assets/Cay/Source/Sounds. Duration uses data bytes divided by byte rate. Shared import settings are in section 5.

**MEASURED** applies to every row below.

| Clip | Hz | Channels | Bits | Seconds | Bytes |
| --- | --- | --- | --- | --- | --- |
| bolt.wav | 24000 | 1 | 16 | 0.64 | 30764 |
| boom.wav | 24000 | 1 | 16 | 1.61 | 77324 |
| cannon.wav | 24000 | 1 | 16 | 1.93 | 92684 |
| click.wav | 24000 | 1 | 16 | 0.39 | 18764 |
| danger.wav | 24000 | 1 | 16 | 12.00 | 576044 |
| debris.wav | 24000 | 1 | 16 | 1.41 | 67724 |
| duel.wav | 24000 | 1 | 16 | 24.00 | 1152044 |
| lose.wav | 24000 | 1 | 16 | 4.00 | 192044 |
| menu.wav | 24000 | 1 | 16 | 24.00 | 1152044 |
| ping.wav | 24000 | 1 | 16 | 1.89 | 90764 |
| prize.wav | 24000 | 1 | 16 | 4.00 | 192044 |
| reload.wav | 24000 | 1 | 16 | 0.88 | 42284 |
| rifle.wav | 24000 | 1 | 16 | 1.51 | 72524 |
| rustle.wav | 24000 | 1 | 16 | 0.76 | 36524 |
| step.wav | 24000 | 1 | 16 | 0.34 | 16364 |
| tap.wav | 24000 | 1 | 16 | 0.44 | 21164 |
| win.wav | 24000 | 1 | 16 | 4.00 | 192044 |
| wood.wav | 24000 | 1 | 16 | 0.75 | 36044 |

