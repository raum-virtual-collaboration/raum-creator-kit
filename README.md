# RAUM Creator Kit (Public Beta)

> **Status:** Public Beta · **SDK API Level:** 8 · **Unity Version:** `6000.3.21f1`

Build your own interactive VR and desktop content for **RAUM** — full **Locations** (scenes), **Location Add-ons**, **Spawnable Objects** (media-library models and symbols), and **Display Scenes** — using RAUM's no-code Building Blocks (buttons, doors, slides, grabbable objects, snap zones, timers, scores, value formulas, voting, bots, voice/audio zones, and RAUM tool placeholders). Export AssetBundles from Unity and load them directly in RAUM multiplayer sessions.

---

## Prerequisites

- **Unity Editor `6000.3.21f1`** (exact version recommended so AssetBundle serialization matches the RAUM app).
- **Mandatory Unity Hub modules** *(standard targets work out of the box with **Unity Personal** — no Pro license required)*:
  - **Android Build Support** (including Android SDK & NDK Tools / IL2CPP) — covers both **Meta Quest** and **Pico** standalone VR headsets.
  - **Windows Build Support (IL2CPP)** — for Windows desktop clients (`StandaloneWindows64`).
- **Optional Unity Hub modules** *(only if those devices join your session)*: **macOS Build Support (`StandaloneOSX`)**, **iOS Build Support (`iOS`)**, or **visionOS Build Support (`VisionOS`, requires Unity Pro/Enterprise/Industry)**.
- *(Optional)* Git — **no Git LFS required**.
- **Model conversion:** Import **FBX** or **GLB/glTF** directly (via bundled `glTFast`), or convert source 3D models to RAUM-ready formats at **[`https://converter.raum.app`](https://converter.raum.app)**.

---

## Getting Started

1. **Create your project** using either method:
   - Click **"Use this template"** on GitHub to create your own repository, then clone it; or
   - Clone directly:
     ```bash
     git clone --depth 1 <repository-url>
     ```
   - Or download and extract the latest `.zip` from **GitHub Releases**.
2. **Open the folder in Unity Hub** using **Unity `6000.3.21f1`**.
3. **Keep your content separate from the SDK:** Place your own scenes, prefabs, and assets in a dedicated folder under `Assets/` (for example `Assets/MyContent/`). Do not modify files inside `Assets/_RAUM/SDK/`, so future SDK updates remain clean.
4. **TextMeshPro resources (first time using text signs):** When adding TMP-backed components (`TimerDisplay`, `ValueDisplay`, `RoomLabel`, `RecordTable`), import Unity's **TMP Essential Resources** if prompted (`Window > TextMeshPro > Import TMP Essential Resources`).

### Keeping Your SDK Up to Date

- Always check whether the SDK in your project is up to date before starting a new build or exporting AssetBundles — especially during the Public Beta, when new components, checks, and fixes ship regularly.
- Compare the **`SDK stand:`** line at the top of `Assets/_RAUM/SDK/README.md` (API level, build date, and revision) against the latest release of this repository.
- Because your own content stays under `Assets/MyContent/` and `Assets/_RAUM/SDK/` remains untouched, you can safely update `Assets/_RAUM/SDK/` (or pull upstream updates) whenever a newer Creator Kit release is available.

---

## First-Open Workflow

Fresh clones intentionally ship without pre-baked demo scenes so the repository stays lean (~7 MiB).

1. **Explore components & validate with SDK Doctor:**
   - Open **`RAUM > Building Blocks`** to browse available components and placeholders.
   - Use the **Check** tab (**SDK Doctor**) in `RAUM > Building Blocks` (or batch CLI `Raum.Sdk.Editor.SdkCheck.RunBatch`) to inspect your scene or prefab and catch wiring, collider, or setup issues before exporting.
2. **Check audio, voice & scene metrics:**
   - Open **`RAUM > Voice Check`** and **`RAUM > Sound Check`** to visualize voice zones and audio sources.
   - Run **`RAUM > Scene Audit`** (or batch CLI `Raum.Sdk.Editor.SdkAudit.RunBatch`) to write `Logs/scene_audit.json` (triangles, renderers, materials, UVs, rooms, and RAUM tool counts) without modifying your scene.

> **Important:** Entering Unity **Play Mode** in this Creator Kit project does **not** run RAUM runtime behaviour. SDK components serialize settings and UnityEvents that execute inside the RAUM app. Validate setup using the **Check** tab in `RAUM > Building Blocks`, then test your exported AssetBundles inside RAUM.

> **Hard Limits at a Glance:** Exported content supports **no custom runtime C# scripts**, **no external HTTP / REST / API / webhook calls**, and **no runtime exporter for content created inside RAUM**. See [`#what-the-sdk-does-not-do`](Assets/_RAUM/SDK/README.md#what-the-sdk-does-not-do) before planning custom logic or data workflows.

---

## Documentation

- **Offline multi-page documentation site:** Open `Assets/_RAUM/SDK/.docs/index.html` in your web browser *(Unity hides dot-folders such as `.docs/` in the Project window — open it from your OS file explorer)*, or open [`Assets/_RAUM/SDK/README.html`](Assets/_RAUM/SDK/README.html) / `Assets/_RAUM/SDK/.docs/README-onepage.html`.
- **Complete Markdown reference (human & AI-agent friendly):** [`Assets/_RAUM/SDK/README.md`](Assets/_RAUM/SDK/README.md) — covers every component, stable section anchors, multiplayer/saving rules, Check codes, and Appendix B for editor scripting.

---

## Building & Uploading AssetBundles

1. **Create an AssetBundle Definition:**
   - Right-click in the Project window: **`Create > ScriptableObjects > Assetbundle Definition`**.
   - Assign your Location scene (or your Spawnable Object / Add-on folder), give the bundle a lowercase name, and tick **`Include In Build`** *(defaults to `false`)*.
2. **Create Build Settings:**
   - Right-click: **`Create > ScriptableObjects > Assetbundle Build Settings`**.
   - Reference your definition(s) and select your target platforms (standard: **Windows (`StandaloneWindows64`)** and **Android** — 2 bundles; all 5 platforms — 5 bundles).
3. **Validate before building:**
   - Run the **Check** tab in **`RAUM > Building Blocks`** (SDK Doctor) and resolve all errors.
4. **Build:**
   - Trigger the build from your `Assetbundle Build Settings` asset. Bundles are written to `AssetBundles/` with an embedded SDK API level stamp (Location scene builds embed an inactive root GameObject `raum_sdk_stamp:8`; prefab/folder builds embed `raum_sdk_stamp.json`).
5. **Upload to RAUM:**
   - Upload: see the [RAUM Help Center](https://beta.raum.app/academy/help#hc-07-asset-management-upload-download-3d-media-assets).
   - Upload the `.assetbundle` file for each target platform *(the `.manifest` files and `build-report.txt` are for local verification only)*.
   - For full build, batch-mode CLI, and compatibility details, see [`Assets/_RAUM/SDK/README.md`](Assets/_RAUM/SDK/README.md) (`#building-and-delivering`).

### Target Platform Matrix

| Platform | Build Setting | Status | Unity License & Setup |
|---|---|---|---|
| **Windows Desktop** | `Build Windows` (`StandaloneWindows64`) | **Mandatory (standard)** | Works out of the box with **Unity Personal** |
| **Android (Meta Quest & Pico)** | `Build Android` (`Android`) | **Mandatory (standard)** | Works out of the box with **Unity Personal** *(single Android bundle serves both Meta Quest and Pico)* |
| **macOS** | `Build OSX` (`StandaloneOSX`) | Optional | **Unity Personal** + macOS Build Support module |
| **iOS** | `Build IOS` (`iOS`) | Optional | **Unity Personal** + iOS Build Support module |
| **Apple visionOS** | `Build Vision OS` (`VisionOS`) | Optional | **Unity Pro / Enterprise / Industry** + visionOS Build Support (`6000.3.21f1`) + install **`com.unity.xr.visionos`** via UPM & enable the Apple XR loader in **Project Settings > XR Plug-in Management** for visionOS so stereo shader variants compile |

*Standard builds output **2** `.assetbundle` files (Windows + Android); enabling all 5 platforms outputs **5** bundles. Apple visionOS is intentionally not pre-installed in this template so Unity Personal users are not blocked by a license wall.*

---

## Companion AI Builder Skill

Using an AI coding assistant (such as Claude Code) to build RAUM locations or interactive objects?

The companion **RAUM Builder Skills** repository ([github.com/raum-virtual-collaboration/raum-builder-skills](https://github.com/raum-virtual-collaboration/raum-builder-skills)) packages guided authoring workflows, quality checklists, and automated validation scripts aligned with the RAUM Creator Kit.

For standalone AI agents (Claude Code, Cursor, Antigravity, Codex), see [`AGENTS.md`](AGENTS.md) for workspace guardrails, `#anchor` navigation, and batch CLI commands.

---

## Project Layout

```text
Assets/
  XR/           # OpenXR + XR Management settings for stereo multiview shader variants (do not remove, Rule R12)
  _RAUM/
    SDK/        # RAUM Creator Kit scripts, Spawner_* prefabs, Editor tools, README & .docs/
    URP/        # Universal Render Pipeline assets aligned with the RAUM app
Packages/       # Unity Package Manager manifest and lockfile
ProjectSettings/# Preconfigured Unity settings matching the RAUM app
```

---

## Beta Feedback & Support

This is a **Public Beta** release. For support and bug reports, see the [RAUM Help Center](https://beta.raum.app/academy/help) (or open a GitHub Issue once public — never post private or customer data in public issues). Please include:

- The **SDK stand** line from the top of `Assets/_RAUM/SDK/README.md` (e.g. `API level 8`)
- Your Unity Editor version (`6000.3.21f1`)
- Any finding codes reported by **`RAUM > Building Blocks > Check`**

---

## License & Third-Party Notices

- **License:** *Pending final selection — license terms will be published in `LICENSE` prior to public release.*
- **Third-Party Notices:** Attributions and licenses for bundled documentation assets (MarkedJS, Poppins font) are provided in [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md).
