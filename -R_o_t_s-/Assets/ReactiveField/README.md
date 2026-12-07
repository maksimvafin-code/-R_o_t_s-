# ROTS Reactive Tile Field — Visual Pass 2

This version refines the first prototype toward the reference clip: beveled metallic tiles, thin cyan/red emissive edge accents, dark crimson side-wall panels, a dark atmospheric procedural skybox, cool metallic key lighting, red/cyan depth lights, fog and subtle URP post-processing.

## Install

1. Close the running Play Mode in Unity.
2. Make a backup of your project (or at least `Assets/ReactiveField`).
3. Extract the archive into the Unity project root. Allow it to replace only the files under `Assets/ReactiveField`.
4. Open `SampleScene`, wait for compilation, then select `ROTS_ReactiveTileField` in the Hierarchy.
5. Press Play and launch a track. The environment is activated only while `GameCamera` is active, so the main menu's lighting/skybox is restored when you leave gameplay.

If the field object does not exist yet, choose **Tools → ROTS → Create Reactive Tile Field**.

## What changed

- Beveled metallic tile mesh instead of sharp default cubes.
- Thin cyan/red emissive edge rings on accent tiles, while most tile faces remain dark brushed metal.
- Dark red side panels and horizon strips to give the corridor the red lateral glow seen in the reference.
- Procedural dark blue/black skybox, distance fog, cool directional light and red/cyan point lights.
- URP Bloom, Vignette, Chromatic Aberration and restrained Color Adjustments.
- Environment effects are enabled only while `GameCamera` is active, and previous RenderSettings/camera state is restored on return to the menu.
- Existing `MainMenu`, `GameplayManager`, `NoteMover`, `HitZone`, notes and scoring scripts are not modified.

## Inspector tuning

- If the scene is too dark, raise `Environment Brightness` slightly or reduce `Fog Density`.
- If glow is too strong, lower `Bloom Intensity` or `Chromatic Aberration`.
- If the red side panels are too close/far from view, adjust `Side Wall Offset`.
- If music response is weak, increase `Bass Sensitivity`, `Mid Sensitivity` or `High Sensitivity`.

## Compatibility notes

- Project target: Unity 6 with URP (the connected project uses Unity 6000.6.7f1 and URP 17.6.0).
- The module uses GPU-instanced meshes (`Graphics.RenderMeshInstanced`) and the URP Volume system.
- This visual pass has not been run inside the user's Unity Editor. Please test it in Play Mode and share any Console errors or a screenshot so the values can be tuned to the actual in-game view.
