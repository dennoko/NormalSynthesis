# Normal Map Synthesis (Unity Editor Tool)

A Unity Editor extension for compositing two PNG normal maps into a new asset. The tool aligns the output resolution to the first texture, supports fractional tiling of the second texture, optional masking, multiple blend modes, and always normalizes vectors before export.

## Features

- Works entirely inside the Unity Editor via `Tools/Normal Map Synthesis`.
- Reads base/detail normal maps plus an optional mask texture.
- Applies fractional tiling to the detail texture while masks stay locked to base UVs.
- Six blend modes: Add, Replace, Vector Average, Prefer Steeper, Prefer Flatter, Weighted By Slope.
- Per-pixel mask weighting using the mask’s grayscale value.
- Adjustable strength (0–2×) for both base and detail normal maps before blending.
- Localized UI (Japanese + optional “Enable English Mode” toggle) with hover tooltips that explain every control, including the blend modes.
- Outputs a normalized PNG normal map, refreshes the Asset Database immediately, highlights the new asset in the Project window, and saves straight to a configurable folder with optional auto-numbered filenames to avoid overwriting.

## Installation

1. Copy the `Assets/Editor/NormalSynthesis` folder into your Unity project.
2. Ensure the project targets a Unity version compatible with the Editor API (2019.4+ recommended).

## Usage

1. Open Unity and navigate to `Tools > Normal Map Synthesis`.
2. Toggle **Enable English Mode** at the top if you prefer English labels, or leave it off for Japanese. Every control exposes a tooltip—hover the label to learn exactly what that option does.
3. Assign textures:
   - **Base (Target):** The normal map that defines the output resolution.
   - **Detail (Blend):** The secondary map that will be composited using the chosen blend mode.
   - **Mask (Optional):** Any texture whose grayscale value limits where blending occurs.
4. Configure options:
   - **Detail Tiling:** Fractional or integer tiling applied only to the detail normal before blending.
   - **Blend Mode:** Choose one of the six available strategies (see below).
   - **Base/Detail Strength:** Scale each normal’s deviation from `(0,0,1)` before they are combined (0 disables, 1 keeps original, >1 exaggerates).
   - **Output Folder/File:** Defaults to the base texture’s directory and filename; can be overridden manually without triggering a save dialog.
   - **Overwrite Existing:** When unchecked, the tool appends `_1`, `_2`, ... to avoid clobbering existing files with the same name.
5. Click **Synthesize & Save** and the PNG is written immediately to the configured folder (creating it if necessary), the Project window highlights the new asset (when inside `Assets/`), and the Asset Database refreshes.
## Localization

- All UI strings live in `Assets/Editor/NormalSynthesis/Localization/LocalizationStrings.xml`. Each `<String>` node stores Japanese and English text.
- The window defaults to Japanese. Enable **英語表示を有効化 / Enable English Mode** to switch the entire UI (including tooltips and blend-mode descriptions) to English.
- Edits to the XML file are picked up automatically the next time the window repaints, so you can tweak wording without re-importing scripts.
- Edits to the XML file are picked up automatically the next time the window repaints, so you can tweak wording without re-importing scripts.

## Blend Modes
| Mode | Description |
| --- | --- |
| Add | Adds the vectors and subtracts the neutral `(0,0,1)` contribution before normalizing for a strong overlay-style effect. |
| Replace | Ignores the base normal inside the masked region and keeps the detail normal instead. |
| Vector Average | Simple normalized average of the two normals. |
| Prefer Steeper | Chooses the normal with the larger slope magnitude (greater deviation from Z). |
| Prefer Flatter | Chooses the normal with the smaller slope magnitude. |
| Weighted By Slope | Weights both normals by their slope magnitudes so steeper normals influence the result more strongly. |

## Tips

- All textures must be imported as `Texture Type: Default` with **Read/Write Enabled**. The tool temporarily flips this flag if necessary and restores it afterwards.
- Masks are sampled without tiling; white areas apply full blending while black areas keep the original base normal.
- Base/Detail normals are auto-corrected for workflows where the red and blue channels are swapped on disk.
- Saving outside the project folder is supported, but the asset will not appear automatically in the Project view until moved inside `Assets/`.

## Validation

The synthesis math is implemented in `NormalBlendProcessor.cs` and can be unit-tested via the Unity Test Runner (EditMode tests) if desired. No automated tests are bundled because this repository only contains Editor scripts, but the code paths are deterministic and can be exercised with custom EditMode tests.
