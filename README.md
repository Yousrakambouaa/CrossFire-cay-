# Crossfire Cay

A single-player sniper duel for portrait and landscape built with Unity 6.3 LTS and URP. Take as many shots as your rifle and the clock allow, then dodge return fire, break cover and collect cash across six coastal contracts.

<p>
  <img src="Verification/Frames/Home.png" alt="Crossfire Cay main menu" width="29%">
  <img src="Verification/Frames/Scope.png" alt="Aiming at an opponent in Palm Point" width="29%">
  <img src="Verification/Frames/Defense.png" alt="Taking cover during an enemy attack" width="29%">
</p>

## Run in Unity

1. Clone this repository and open its root in Unity Hub with **6000.3.24f1**. Keep Git on your PATH for the Git-based package in the manifest.
2. Allow the first asset import and package restore to finish.
3. Open [Crossfire Cay.unity](Assets/Cay/Crossfire%20Cay.unity), select a portrait or landscape Game view and press **Play**.

Use **Settings → Orientation** to cycle through Auto, Portrait and Landscape. You can change it from the pause menu during a duel.

Tap or click to scope, drag to aim and tap **Fire** repeatedly. During defense, slide sideways or use **A** and **D**. The [game guide](CROSSFIRE-CAY.md) covers progression, equipment and project structure.

## Build and test

Install Android Build Support with the SDK, NDK and OpenJDK through Unity Hub. Switch the build target to Android and choose **Cay → Android development build**. Unity writes the ARM64 development APK to `Builds/CrossfireCay.apk`. Build outputs stay local.

Choose **Cay → Play verification** with the production scene open and Play Mode stopped. See the [verification report](Verification/Results.md) for the test scope, screenshots and known limitations.

Run **Cay → Rotation review** to exercise both layouts, safe areas and live resizing. See the [orientation checks](Verification/Orientation/README.md).

## Assets

The project includes the prepared game assets, the Cartoon FX Remaster dependencies used by the game, [Kenney Pirate Kit attribution](ProductionTools/Kenney-License.txt) and the [Roboto license](Assets/StreamingAssets/Roboto-LICENSE.txt). Third-party assets retain their respective licenses.
