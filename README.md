# 3D-AngryBirds

A 3D slingshot physics game built in Unity: aim the launcher, fling the bird, and knock out every enemy hiding in the houses.

It started as a team final project (Team 9) for a university course in December 2023. The launcher arm is driven by a hand-written scene-node hierarchy with its own transform matrices and shader, rather than Unity's built-in transform parenting.

## Playing

- **Power**, **Y rotation** and **Z rotation** sliders aim the shot; the dashed line previews the flight path.
- **Launch** fires the bird.
- **Reload** puts the bird back on the launcher; **Reset** restarts the level.
- Hold **Left Alt** and drag with the left mouse button to orbit the camera, the right button to pan, or scroll to zoom.
- The counter shows the enemies left. Clear them all to win.

## Opening the project

1. Install **Unity 6000.6.12f1** (Unity Hub will offer it when you add the project).
2. Open the repository folder in Unity and load `Assets/FinalProject.unity`.
3. Press Play.

`Assets/Testing Scene.unity` uses the "Stylized Grass Texture" pack by LowlyPoly from the Unity Asset Store, which is not included in this repository. Import it from the Asset Store if you want that scene's ground texture; the game itself does not need it.

## Building the web version

With the [Unity CLI](https://unity.com) installed:

```bash
unity build . --profile WebGL --output Build/web   # build
unity build run .                                  # play it locally in a browser
tools/deploy-web.sh                                # build and publish to GitHub Pages
```

## Project layout

| Path | What it holds |
|---|---|
| `Assets/FinalProject.unity` | The game scene |
| `Assets/Source/Model` | Gameplay: launcher arm, bird, enemies, scene nodes |
| `Assets/Source/UI Support` | Camera control, buttons, enemy counter |
| `Assets/Source/Prefab Support` | Reusable slider and transform UI widgets |
| `Assets/Resources` | Prefabs: enemy, houses, slingshot |
| `Assets/Materials`, `Assets/Textures` | Materials, custom shaders, textures |

## History

The project was developed in Unity Version Control and later moved to git; every original changeset is preserved as a commit. The tag `v1.0-unity2022` marks the game as it was finished in Unity 2022.3, before the upgrade to Unity 6. The `uvcs/*` branches keep work from the original repository that was never merged into the final version.
