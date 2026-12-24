# Character grips

Open [the paired captures](index.html) locally to compare hands across the four characters and three rifles. The baseline uses the original Performer and RifleGrip scripts from the project before this change. The review cameras exist only in the editor.

## Asset repair

The main character has one shared index chain per hand. The other three characters have a thumb and a shared index chain. The original Humanoid mapping therefore cannot articulate four separate fingers around the rifle. The FBXs and their unarmed poses are preserved.

The armed meshes stop at the wrist. Each grip has a fitted five-digit surface, an independently weighted wrist blend, baked finger occlusion and a trigger blend shape. The shader samples each character's original painted skin. The fingers hold an authored grasp during the clips. They do not use a five-chain Humanoid finger rig. The two-bone arm solver runs after animation and uses per-rifle targets in metres.

## Rebuild the baked meshes

1. Run **Cay → Export grip surfaces** in Unity to write the three rifle triangle sets under `Temp`.
2. From the project root run `blender -b --factory-startup -P ProductionTools/grip.py` with Blender 4.5.
3. Run **Cay → Bake grip meshes**. The resulting library ships with the game. No Blender installation is required at runtime.

## Reproduce the checks

With the production scene open and Play Mode stopped, run **Cay → Grip review**. The review drives the actual Animator in fixed steps, runs the solver, checks wrist transforms relative to the rifle and saves views in `Temp/GripAfter`. It exercises 16 armed states and their crossfades for all twelve loadouts. The [log](test.txt) includes the world-space wrist positions at the captured frames.

Run **Cay → Play verification** separately for normal frame timing, Crew, battle and equipment checks. Its live cast pass returns from unarmed Victory Idle into Reloading. Inspect the four characters in [aim](Aim.png) and [reload](Reload.png).

Static contact checks sample vertices against the imported triangle surfaces. They cannot rule out every intersection between triangles or during intermediate animation frames.
