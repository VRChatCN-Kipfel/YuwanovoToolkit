<div align="center">
  <img src="docs/assets/banner.svg" alt="YuwanovoToolkit — Unity Editor VRChat avatar toolkit (texture optimization / live color tuning / performance stats / PhysBone stats)" width="100%">
</div>

# YuwanovoToolkit · Avatar Modding Toolkit

<p align="center">
  <a href="README.md">简体中文</a> · <b>English</b> · <a href="README_JP.md">日本語</a>
</p>

> **No Photoshop round-trips. No plugin sprawl. No formula memorizing.** See VRAM, compress textures, tune colors, check performance and inspect PhysBones — all in one Unity window. Make changes and watch the model update live.

**YuwanovoToolkit** is an **Editor-only, MIT-licensed, zero-runtime-dependency** Unity editor toolbox for **VRChat avatar editing, character creation, and texture/material creators**. It turns the four most common avatar-editing steps into four tabs: **Texture Optimizer → Texture Color Tuner → Performance Stats → PhysBone Stats**.

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-22c55e.svg" alt="License: MIT"></a>
  <img src="https://img.shields.io/badge/Unity-2022.3%20LTS%2B-111827.svg?logo=unity&logoColor=white" alt="Unity 2022.3 LTS+">
  <img src="https://img.shields.io/badge/Editor--only-yes-8b5cf6.svg" alt="Editor-only">
  <img src="https://img.shields.io/badge/runtime%20deps-0-ffb86b.svg" alt="No runtime dependencies">
  <img src="https://img.shields.io/badge/version-v1.0.0-7c5cff.svg" alt="Version v1.0.0">
  <a href="https://github.com/VRChatCN-Kipfel/YuwanovoToolkit"><img src="https://img.shields.io/badge/GitHub-VRChatCN--Kipfel%2FYuwanovoToolkit-181717.svg?logo=github&logoColor=white" alt="GitHub"></a>
</p>

> The detailed repository docs (`AGENTS.md`, `LICENSE_AUDIT.md`, etc.) are currently written in Chinese. This README covers the essentials in English; the Japanese version is [README_JP.md](README_JP.md). The in-editor UI is currently in Chinese too (menu paths are quoted as-is with English notes below).

**Docs (Chinese)**: [AGENTS.md](AGENTS.md) · [CHANGELOG.md](CHANGELOG.md) · [LICENSE_AUDIT.md](LICENSE_AUDIT.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [PUBLISHING_CHECKLIST.md](PUBLISHING_CHECKLIST.md) · [Asset rights (EN note)](docs/assets/README.md)

---

## ✨ Why give it a try

While editing a VRChat avatar, you may bounce between several windows in a single day:

> Textures too big → compression tool → color tuning → Photoshop → export → back to Unity → check the VRChat panel numbers → dig through PhysBones…

**YuwanovoToolkit brings those round-trips into the Unity Editor**:

| What annoys you | What the toolkit gives you |
|---|---|
| Not sure why VRAM is high or which texture takes the most space | Textures are listed and ranked by VRAM / uncompressed share; one-click compression of uncompressed textures (DXT1/DXT5 + Crunch), **with automatic backup before changes and one-click restore** |
| Tired of the PS ↔ Unity loop when changing colors | Tune colors inside Unity with **live scene preview**, then bake to a new PNG and repoint material references in one click; **the original texture is untouched** |
| Colors don't match Photoshop, or a tiny drag overshoots into clipping / color blocking | Lightness, Levels, Color Balance and Selective Color align with Photoshop **behavior**; in advanced mode each parameter has selectable algorithms |
| Not sure whether you exceed VRChat performance limits — or what rank each metric should be | Performance stats follow 30 Avatar Performance panel metrics with **per-metric official PC ranks** (Excellent / Good / Medium / Poor / VeryPoor; green / yellow / red); animators / PhysBones / meshes / materials at a glance |
| How many bones do hair / clothing PhysBones affect? | Grouped by part + sorting + full bone tree; the Scene view draws bone chains, influence radius and collider boxes; click to locate |
| Don't want to install a pile of plugins and dependencies for a small feature | **One Editor window, four tabs, zero third-party runtime dependencies**; all source is under `Editor/`, MIT, readable and modifiable |

---

## 🚀 Core capabilities

### 🧵 Texture Optimizer

| Capability | What you get |
|---|---|
| **Texture overview** | Scans and deduplicates all textures in material slots of every Renderer under the model; shows size, format, VRAM (per import format + mip chain), uncompressed footprint and share; group by object and sort by name |
| **Per-texture / batch tuning** | Change resolution (Max Size), compression, Crunch and quality per texture or after selecting all; compare the post-change VRAM / savings before applying |
| **One-click compression** | Only handles textures that can still be compressed: uncompressed → DXT1/DXT5 + Crunch; compressed without Crunch → add Crunch only; **resolution and mip settings are not touched**; sizes not divisible by 4, too small or read-only inside Packages are skipped automatically |
| **Backup / restore** | Before changing, `.meta` is backed up to `Library/Yuwanovo/Backups/<time>/` (with `manifest.json`); supports **Undo last change** and restore image (back to uncompressed) |
| **Locate** | Each texture offers **Locate texture** or **Locate object** to jump to the texture or to the scene object using it; an exclude list leaves unwanted textures out of grouped totals |
| **Isolate view** | Added **Isolate view** next to each texture row in Optimize mode: temporarily shows only the top-level grouping containing that texture's objects in the Scene view (one level below the model root, such as a clothes folder; one level below the scene root in whole-scene scan mode), selects/frames it and opens/focuses the Inspector for it; inactive groupings or target objects are temporarily enabled and restored when isolation exits. Only Scene-view visibility and these temporary active states change — no material/texture/import settings are modified; isolation exits automatically when leaving Optimize mode, switching models or closing the window |

> Single-channel textures such as **R8 / A8 / R16** are already optimal formats and are never misclassified as compressible; package / VRAM estimates stay honest.

### 🎨 Texture Color Tuner (Photoshop-style, without Photoshop)

| Capability | What you get |
|---|---|
| **Live preview** | Select a texture → drag sliders → the scene model updates instantly (materials temporarily point to a preview RT; **original texture files untouched**); the left panel also shows a framed square detail preview |
| **Overall adjustments** | Hue / Saturation / Lightness / Contrast; in **Advanced editing mode** each parameter offers three algorithms (Hue: Standard/Matrix/Soft; Saturation: Standard/Natural/Weighted; Lightness: Standard(PS)/Proportional/Linear; Contrast: Standard/Soft/Curve) |
| **Extra parameters** | Vibrance, Grayscale (-100 adds color / 0 unchanged / +100 fully gray), Opacity (-100 fully transparent / 0 unchanged / +100 fully opaque; also written into output Alpha) |
| **Tone curve** | A draggable curve (1024-point LUT / 16-bit precision); left = shadows, right = highlights; pull the middle up to brighten midtones |
| **Colorize** | Same as Photoshop: desaturate first, then use Hue / Saturation to pick the color, keeping the original lightness; enabling it gives a sensible default saturation instead of flat gray |
| **Relative color conversion** | Pick **Base color → Target color**; HSL-weighted distance affects only similar colors (optional tolerance / only near colors); original lightness is preserved — ideal for "turn only the red hair blue, leave the skin alone" |
| **Levels** | RGB + Red/Green/Blue channels; Input Black / Gamma / Input White / Output Black / Output White; ranges match Photoshop (Input Black ≤ 253, Input White ≥ 2) |
| **Color Balance** | Shadows / Midtones / Highlights × Cyan–Red / Magenta–Green / Yellow–Blue (9 sliders) + Preserve Luminosity; the three tones fold into one set of Levels parameters (not simple addition) |
| **Selective Color** | 9 ranges (Reds/Yellows/Greens/Cyans/Blues/Magentas/Whites/Neutrals/Blacks) × 4 inks (Cyan/Magenta/Yellow/Black, 36 parameters); Relative / Absolute modes; strength and ranges tuned against Photoshop behavior |
| **Remember parameters** | Each texture's adjustments are remembered automatically (switching away and back / reopening restores them); can be toggled |
| **Bake application** | Generates a new PNG and repoints every material slot referencing the texture (**original unchanged**); optional save **beside the original texture** or to `Assets/Yuwanovo_Tuned/`; optional backup of the **original** to `Assets/Yuwanovo_Backup/` before baking; timestamped so nothing is overwritten |
| **Crash recovery** | During preview, "which material slot used which temporary RT" is recorded in `EditorPrefs`; after domain reload / editor restart, materials are restored to the original texture automatically — no missing textures (black hole / camera icon) |

> Color algorithms target **behavioral parity**: lightness (multiplicative darkening / interpolation toward white for brightening), Levels, Color Balance (three-tone fold), Selective Color (9-range CMYK) and Relative Color Conversion (HSL distance) were all tuned over repeated manual comparisons with Photoshop. **This is not an Adobe implementation**; small differences from the latest Photoshop are possible — trust what you see on the live model.

### 📊 Performance Stats

| Capability | What you get |
|---|---|
| **5 big cards** | PhysBone component count, VRAM usage, total texture size, parameter usage (bits), estimated upload size — each with a progress bar, current/limit values and a metric note |
| **30 detailed metrics** | The **More parameters (VRChat panel 30 items)** foldout: meshes, material slots, PhysBone transforms/colliders/collision checks, contacts, constraints/constraint depth, animators, bones, lights, particle systems/particle total/mesh particle polys/particle trails/particle collision, trail renderers, line renderers, cloth/cloth vertices, physics colliders, rigidbodies, audio sources, raycasts, Forwarded Parameters, Face Tracking Operations |
| **Per-metric official ranks** | All 30 rows show a rating: metrics with an official level use the VRChat official PC rank (Excellent / Good / Medium / Poor / VeryPoor) with colors matching the official icons (green / yellow / red). With the SDK installed, the official `GetPerformanceRatingForCategory` is read directly; without the SDK, official thresholds are applied to local estimates. Metrics without an official level keep the previous logic and are labeled "No official rating" |
| **Official stats first** | If the project includes the VRChat SDK (`VRCSDKBase`), the official `AvatarPerformance` statistics and per-metric ratings are read via reflection to replace local estimates; without the SDK, local estimates are used and clearly marked **for reference** |

### 🦴 PhysBone Stats

| Capability | What you get |
|---|---|
| **Part → PhysBone → bone tree** | Lists every `VRCPhysBone` grouped by object; shows affected bone count, collider count and radius; expandable full bone tree |
| **Sorting / views** | Name-first / PhysBone-first / Bone-first / Collider-first; Compact / Full list toggle |
| **Scene visualization** | Draws each PhysBone's bone chain, influence radius and collider boxes in the Scene view; **Select** / **Locate** jumps to the object; **Locate all bones (use with care)** selects all bones at once |

---

## 🧭 Quick start in 3 steps

**Environment**: Unity **2022.3 LTS** or newer (verified on 2022.3.22f1); Windows x64; Built-in render pipeline + Linear; VRChat SDK (Avatars 3.0) optional.
**No third-party runtime dependencies**; no need to install Burst / Collections / Mathematics or other packages.

**Install (choose one)**

1. **Release package** (after release): download `YuwanovoToolkit_vX.Y.Z.unitypackage` from [GitHub Releases](https://github.com/VRChatCN-Kipfel/YuwanovoToolkit/releases), then in Unity use `Assets → Import Package → Custom Package…`.
2. **From source (available now)**:
   ```bash
   git clone https://github.com/VRChatCN-Kipfel/YuwanovoToolkit.git
   ```
   Copy the whole **`Editor/`** folder (including `.meta`) into your Unity project at `Assets/Editor/Yuwanovo/`, then return to Unity and wait for compilation to finish.

**Open**

- Menu: **`yuwanovo → 打开主窗口`** (top-left dropdown `模型工具` switches the four tabs).
- Drag a model (hierarchy object / prefab) **into the top drop zone**, or select it and click `用当前选中的物体` / `扫描整个场景`.
- The four tabs share the current model: load it in one tab and the others sync automatically.

```
yuwanovo → Model tools
┌──────────── Textures + live preview (left) ─────────────┬──────── Parameters (right, scrollable) ─────────┐
│ Textures (N)   ▼ Part name (count)                      │ Sliders / foldout adjustments / Apply             │
│   [thumb] texture name   (hover for full name)          │ Levels · Color Balance · Selective Color …        │
│   ┌──────────────────┐                                  │ Tone curve   ☑ Colorize                           │
│   │ Preview (framed) │                                  │ Save beside original   ☐ Back up original          │
│   └──────────────────┘                                  │ [Apply to this texture]  [Stop preview]           │
└─────────────────────────────────────────────────────────┴───────────────────────────────────────────────────┘
```

**Recommended flow**

1. **Texture Optimizer**: scan the model → see the biggest VRAM items and which textures are uncompressed → One-click compress (auto-backup) → check how much you saved.
2. **Texture Color Tuner**: select the texture to edit → tune with live preview → when happy, click **Apply to this texture**.
3. **Performance Stats**: check whether you exceed VRChat panel limits and fix over-limit items with the matching tool.
4. **PhysBone Stats**: verify PhysBone counts, bone chains and colliders; click to locate the parts that need attention.

---

## 🛡️ Data safety (the modder's bottom line)

The worst fear with an avatar tool is "one click and my assets are gone". This toolkit's promises:

- **Preview never edits the original texture**: live preview merely points material slots at a RenderTexture. Original texture files and `.meta` stay untouched until you click **Apply to this texture**.
- **Baking writes a new file**: `OriginalName_tuned_HHmmss.png`, saved **beside the original** (default) or in `Assets/Yuwanovo_Tuned/`; the timestamp avoids overwriting earlier results.
- **Optional backup of the original**: checking **Back up original to Yuwanovo_Backup before baking** copies the **original texture** (skipping `_tuned_` results) to `Assets/Yuwanovo_Backup/`; backed up only once, never overwritten.
- **Four layers of preview restoration**: restore before refresh → Stop preview → restore on window close / before domain reload (`beforeAssemblyReload`) → auto-repair material references from `EditorPrefs` on editor start; every material change records `Undo.RecordObject`, so Unity Undo works.
- **Texture optimization is restorable**: before modifying `TextureImporter`, `.meta` is backed up to `Library/Yuwanovo/Backups/<time>/` (with `manifest.json`); **Undo last change** and restore image are supported.
- **No network / no external processes / no registry**: settings are stored only in `<Project>/UserSettings/Yuwanovo.TextureOptimizer.json` (per user, per project, never committed).
- **No silent deletion**: every overwrite or batch operation has a confirmation dialog and backups/Undo.

---

## 🧪 Quality, verification & "no hype, no hiding"

- **Verified environment**: Unity **2022.3.22f1** (Windows x64), Built-in render pipeline, Linear color space; Editor-only assembly (`includePlatforms: ["Editor"]`).
- **Color behavior checks** (manual comparison with Photoshop over the development rounds):
  - **Lightness**: `0` to `-100` goes light color → dark color → pure black; `0` to `+100` interpolates the original color toward white, reaching pure white only at `+100` (no sudden overexposure on a small drag);
  - **Levels**: input black/white, gamma and output black/white implemented and verified against Photoshop's ranges;
  - **Color Balance**: three tones folded into Levels parameters; both Preserve Luminosity on/off behaviors;
  - **Selective Color**: Relative/Absolute modes, 9 ranges × Cyan/Magenta/Yellow/Black, strength/range tuned against Photoshop behavior;
  - **Relative color conversion**: switched to HSL-weighted distance (saturation/hue dominant, lightness low weight), fixing range selection and large color-block issues;
  - **Grayscale / Opacity**: symmetric range (-100 ~ +100, 0 neutral);
  - **Tone curve**: 1024-point 16-bit LUT to avoid quantization bands on steep curves.
- **Texture optimizer**: `R8` / `A8` / `R16` single-channel formats are not misclassified as compressible; single-channel vs. uncompressed statistics are separated; the compress → restore loop has been verified in a real project.
- **Performance rating parity (2026-12-22)**: the 30-metric official PC thresholds were compared item by item with VRChat SDK 3.10.1 / 3.10.7 StatsLevels resources and `GetPerformanceRatingForCategory`; 235 (3.10.1) / 262 (3.10.7) threshold-boundary checks, **0 mismatches**; the 5 main metric cards (`BigRow`) and their thresholds were not modified.
- **Known limitations (honest edition)**:
  - Color tuning is **behavioral parity** with Photoshop, not an Adobe implementation; small differences may appear across Photoshop versions / color profiles;
  - Tested on Built-in + Linear; **URP / HDRP unverified**; platforms other than Windows unverified;
  - Performance stats are in-editor readings and may differ slightly from the post-upload VRChat panel — **the uploaded panel is authoritative**; the 30 ratings use VRChat official **PC (Windows)** thresholds and do not cover Quest/mobile; with an older SDK lacking Raycasts / Forwarded Parameters / Face Tracking Operations fields, official thresholds are applied to local values; without the SDK, ratings apply official thresholds to local estimates;
  - Color tuning acts on the whole color texture; local masks / adjustment layer stacking are not supported in this version;
  - Texture optimization only changes import settings (resolution/compression/Crunch); it does not decode/edit texture content or touch mesh geometry;
  - This repository has no automated Unity test suite; verification is compile + manual/probe regression (recorded in `CHANGELOG.md`);
  - One-click compression only processes compressible textures and skips sizes not divisible by 4, tiny textures, read-only Packages assets and single-channel formats.

---

## 🏗️ Technical overview

- **Editor-only C#** (Unity 2022.3 LTS / C# 9 / .NET Standard 2.1, IMGUI); namespace `Yuwanovo`; assembly `Yuwanovo.Editor` (Editor platform only).
- **`Editor/`: 9 source files, ~6.7k lines** — 7 C# files (window, texture optimizer, texture color tuner, performance stats, PhysBone stats, session, settings) + 1 asmdef + 1 shader, with `.meta`.
- **Color tuning rendering**: `Hidden/Yuwanovo/TextureTuner` shader (HSL math in sRGB; gamut mapping reduces saturation instead of clipping channels; lightness, grayscale, opacity, levels, color balance, selective color, colorize and relative color conversion all live in the shader); preview and bake share the same shader; baking uses an sRGB RenderTexture so PNG colors are correct.
- **Live preview**: original texture → temporary RT (Blit with parameters) → temporarily written into material slots; texture list + left square preview + scene model update together; restored automatically on stop/crash.
- **Texture optimizer**: edits `maxTextureSize` / `textureCompression` / `crunchedCompression` / `compressionQuality` through `TextureImporter` and calls `SaveAndReimport()`; `.meta` backup + `manifest.json` enable restore.
- **VRChat SDK interaction**: entirely via **reflection** (no compile-time dependency): when the SDK exists, reads `VRC.SDKBase.Validation.Performance.AvatarPerformance/AvatarPerformanceStats`; PhysBone components are recognized by type name (`VRCPhysBone` / `VRCPhysBoneCollider` etc.). Local stats work fine without the SDK.
- **Performance ratings**: when the SDK is available, the official `AvatarPerformanceStats.GetPerformanceRatingForCategory` is used (PC/Windows thresholds); for categories missing in older SDK versions, and when no SDK is installed, a threshold table matching the official docs / SDK StatsLevels resources is used; the "Uncompressed size" estimate (解压大小) has no official rank and keeps its previous display labeled "No official rating".
- **Data locations**: settings → `<Project>/UserSettings/Yuwanovo.TextureOptimizer.json`; optimizer backups → `Library/Yuwanovo/Backups/`; tuning output → beside the original texture (default) or `Assets/Yuwanovo_Tuned/`, optional backup in `Assets/Yuwanovo_Backup/`.
- **Zero third-party runtime dependencies**: only Unity Editor API + .NET Standard `System.*`; no bundled DLLs, no external processes, no network.

---

## 🧭 Who it's for

- **VRChat modders, new and veteran**: want one window for texture compression, color tuning, performance checks and PhysBone inspection without a pile of plugins.
- **Texture / material / clothing creators**: adjust colors directly in Unity with live model feedback instead of bouncing to Photoshop.
- **Tool developers / contributors**: MIT source, clear single-file responsibilities (one module per tab) — readable, hackable, extensible.
- **People who read the rules**: the repository has a detailed [AGENTS.md](AGENTS.md) — verify remote/structure/rules every round; tags and Releases require the repository owner's confirmation.

---

## 🤝 Contributing & repository rules

- Issues and PRs are welcome! Before submitting, read **[AGENTS.md](AGENTS.md)**: **every round, verify git changes and remote state (issues/PRs, behind/ahead, tags/Releases) plus project structure and development rules**, then follow the process.
- **Commits / pushes may be done as needed**; **creating, moving or deleting tags, or creating/updating Releases, requires explicit confirmation from the repository owner**.
- Do not introduce GPL/AGPL or unauthorized code/assets; third-party algorithm/spec references must update [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and [LICENSE_AUDIT.md](LICENSE_AUDIT.md).
- Do not bring real models/textures/PSDs/screenshots, local paths/usernames/credentials/contact information into the repository.
- This project is one of the MIT open-source tools maintained by the [VRChatCN-Kipfel](https://github.com/VRChatCN-Kipfel) community.

---

## ⚖️ License & credits

- **Project**: **MIT License** ([LICENSE](LICENSE)); use, modification, distribution and commercial use are welcome — keep the copyright and license notice.
- **Third-party references** (public specs / algorithm behavior / product behavior only; **no source copied, not bundled, no runtime dependency**):
  - FFmpeg `libavfilter/vf_selectivecolor` (LGPL-2.1-or-later) — Selective Color algorithm behavior; independently reimplemented in HLSL;
  - W3C CSS Color Module Level 5 — gamut-mapping idea;
  - Adobe Photoshop — color behavior reference (no Adobe code/assets);
  - VRChat SDK — optional runtime reflection (not bundled);
  - Unity Editor API.
  Full notes and compliance audit: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md), [NOTICE](NOTICE) and [LICENSE_AUDIT.md](LICENSE_AUDIT.md).
- **Documentation assets**: the README top banner `docs/assets/banner.svg` is an original hand-drawn SVG by this project (pure vector gradients / text / geometric shapes; no external images / fonts / links, no third-party assets / trademark logos); source, rights and SHA-256 are in [docs/assets/README.md](docs/assets/README.md).
- **Trademarks**: `VRChat` (VRChat Inc.), `Unity` (Unity Technologies), `Adobe` / `Photoshop` (Adobe Inc.) are trademarks of their respective owners; this is an independent community open-source tool, **not affiliated with, sponsored or endorsed by** them. Software is provided "AS IS"; back up your project before editing.
- **Repository docs**: [AGENTS.md](AGENTS.md) · [CHANGELOG.md](CHANGELOG.md) · [LICENSE_AUDIT.md](LICENSE_AUDIT.md) · [PUBLISHING_CHECKLIST.md](PUBLISHING_CHECKLIST.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [NOTICE](NOTICE) · [LICENSE](LICENSE) · [docs/assets/README.md](docs/assets/README.md).

<p align="center">
  <a href="README.md">简体中文</a> · <b>English</b> · <a href="README_JP.md">日本語</a>
</p>

<div align="center">

**Keep the busywork of avatar modding inside the editor 🐾**

`MIT · Unity 2022.3 LTS+ · Editor-only · Zero runtime deps · Made with care`

</div>
