# 3D-AngryBirds

Unity 3D slingshot physics game. Unity **6000.6.12f1**, Built-in Render Pipeline, legacy Input Manager (`UnityEngine.Input`), uGUI + TextMesh Pro for UI.

## Layout

- `Assets/FinalProject.unity` is the game scene and the only scene in the build list. `ClassExample`, `CamNodeSolution`, `Testing Scene` and `Scenes/SampleScene` are leftovers from development.
- `Assets/Source/Model`: `ArmControl` (launcher, launch physics, trajectory preview), `BirdBehavior`, `EnemyBehaviour`, `SceneNode` / `NodePrimitive` (custom transform hierarchy that feeds matrices to `Materials/NodeShader.shader`), `HammerHeadControl`.
- `Assets/Source/UI Support`: `CameraManipulation`, `EnemyCountSupport`, `RetryButtonSupport`, `resetButtomSupport`, `MainController`.
- `Assets/Resources`: enemy, house and slingshot prefabs.
- `Assets/TextMesh Pro`: imported TMP essentials and examples, not game code.

## Working with Unity

Use the `unity` CLI (and the `unity-cli` / `unity-pipeline` skills) rather than hand-editing `.unity`, `.prefab`, `.asset` or `.meta` files. The project has `com.unity.pipeline` installed, so an open Editor can be driven from the terminal.

```bash
unity open .                                       # open the Editor
unity status --until-ready                         # wait until it can be driven
unity recompile                                    # compile check against the open Editor
unity run .                                        # headless import + compile check (Editor must be closed)
unity build . --profile WebGL --output Build/web   # web build
unity build run .                                  # serve the last web build locally
tools/deploy-web.sh                                # build + publish to GitHub Pages (gh-pages branch)
```

- Every new asset or script needs its `.meta` file committed with it. One `MonoBehaviour` per `.cs` file, named after the class.
- Add or remove packages through the Editor or the `unity-package-management` skill, not by editing `Packages/manifest.json`.
- Builds and imports can rewrite TextMesh Pro font atlases (`Assets/TextMesh Pro/**/* SDF.asset`). Those diffs are noise; discard them with `git checkout -- "Assets/TextMesh Pro"`.
- Lighting is baked, not automatic. Unity 6 removed "Auto Generate", so after changing a light, the skybox or the environment settings, re-bake (`unity command lighting bake -- --confirm true`, then `unity command scene save`) and commit `Assets/FinalProject/`. A build without valid baked data renders Standard-shader objects flat white.
- The Directional Light's X rotation is 60.5°, not the original 60°, on purpose: at exactly (60°, 30°) the Unity 6000.6.12f1 sky bake writes a NaN ambient probe and the scene loses its ambient light. After any bake, check `RenderSettings.ambientProbe` has no NaN.
- Check visual changes in a web build (`unity build run .`), not only in the Editor. During the Unity 6 upgrade the white objects and missing TextMesh Pro labels looked fine in the Editor and only showed in the player.
- The Built-in Render Pipeline is deprecated in this Unity version and removed in Unity 6.7. Moving to 6.7+ means migrating to URP first, including the two hand-written shaders in `Assets/Materials`.

## Git

- `main` is the working branch. `v1.0-unity2022` tags the original game before the Unity 6 upgrade. `uvcs/*` branches are archives of the original Unity Version Control branches; don't build on them.
- `Assets/Materials/LowlyPoly/` and `Assets/Textures/Vol_42_1_Base_Color.png` are an Asset Store pack. They are gitignored on purpose and must not be committed; only `Testing Scene` uses them.
- `.plastic/` is leftover Unity Version Control workspace metadata, also ignored. While it exists, opening the Editor flips `ProjectSettings/VersionControlSettings.asset` to "Unity Version Control"; don't commit that change (`git checkout -- ProjectSettings/VersionControlSettings.asset`).
