# AGENTS.md — RAUM Creator Kit Guide for AI Coding Agents

> Workspace rules and reference pointers for AI agents (Claude Code, Cursor, Antigravity, Codex) working in the **RAUM Creator Kit**. Workflows and quality rules for building content live in the companion RAUM Builder Skills.

## 1. Workspace Rules

- **Unity version:** `6000.3.21f1` (exact version recommended so AssetBundle serialization matches the RAUM app).
- **Content folder:** Place all user scenes, prefabs, materials, and assets under `Assets/MyContent/`. **Never** put deliverables under `Assets/_Customer/` (it is `.gitignore`d).
- **Do not edit `Assets/_RAUM/SDK/`** (Rule R2): SDK scripts compile into `Assembly-CSharp` without a custom `.asmdef`; modifying SDK files breaks future Creator Kit updates.
- **Check SDK currency first:** Before starting work or exporting AssetBundles, compare the `SDK stand:` line at the top of `Assets/_RAUM/SDK/README.md` (API level, build date, and revision) against the latest RAUM Creator Kit release.
- **Keep XR Multiview setup intact (Rule R12):** Never remove `com.unity.xr.openxr`, `com.unity.xr.management`, or `Assets/XR/` — they are required so Quest `STEREO_MULTIVIEW_ON` shader variants compile into AssetBundles (`SdkDoctor` flags missing setup as `xr-setup-missing` Error).
- **No custom runtime scripts or external APIs (`#what-the-sdk-does-not-do`):** Exported bundles run only SDK Building Blocks and Unity built-ins (`#only-sdk-components`, Rule R1) — no custom runtime scripts, no external HTTP/REST/API/webhook calls, and no runtime exporter for in-RAUM created content. Editor-only helper scripts belong under `Assets/MyContent/Editor/`.
- **Stub scripts are intentional:** Files under `Assets/_RAUM/SDK/_App/Scripts/SDK/*.cs` are `partial` interfaces with empty `...Impl()` bodies; runtime logic executes inside the RAUM app. Read `Assets/_RAUM/SDK/README.md` for runtime behavior and `SdkDoctor.cs` for check rules.
- **Platforms, upload, converter & support:** **Windows** (`StandaloneWindows64`) + **Android** (Meta Quest & Pico) are mandatory (Unity Personal); **macOS**, **iOS**, and **visionOS** (Unity Pro/Enterprise/Industry + `com.unity.xr.visionos` + Apple XR loader) are optional. Upload and support: see the RAUM Help Center (`https://beta.raum.app/academy/help`; upload: `https://beta.raum.app/academy/help#hc-07-asset-management-upload-download-3d-media-assets`). Model conversion: `https://converter.raum.app`.

## 2. Navigating `Assets/_RAUM/SDK/README.md` (~7.4k Lines)

Never read the entire README into context. Jump directly by stable `<a id="...">` anchors (never by section numbers):

- **Discovery & scope:** `#what-you-can-build` · `#display-scenes` · `#what-works-where` · `#what-the-sdk-does-not-do` · `#rules`
- **Tools & placeholders:** `#tool-selection-panel` · `#tool-selection-panel-position` · `#placeholders`
- **Checks & auditing:** `#scene-audit` · `#check-findings` · `#building-and-delivering`
- **Scripting & reference:** `#building-by-script` · `#component-reference` (per-component: `#<kebab-name>` and `#ref-<kebab-name>`)

## 3. Runtime Truth & Batch CLI Verification

**Unity Play Mode does not run RAUM runtime behavior.** SDK components serialize configuration and `UnityEvent` wiring that execute inside the RAUM app. Validate offline via `RAUM > Building Blocks` (**Check** / SDK Doctor), `RAUM > Scene Audit`, `RAUM > Voice Check`, and `RAUM > Sound Check`, then verify multiplayer, late joining, and saving inside RAUM.

- **SDK Doctor (Check):** exit `0` = no errors, `1` = errors, `2` = check failed (optional `-checkAllow <file>` to gate warnings):
  ```bash
  Unity -batchmode -projectPath <project> -executeMethod Raum.Sdk.Editor.SdkCheck.RunBatch -raumCheckScene Assets/MyContent/MyScene.unity -raumCheckOutput check.txt
  ```
- **Scene Audit (`raum-scene-audit/1`):** exit `0` = complete, `1` = partial, `2` = failed (output must stay outside `Assets/`):
  ```bash
  Unity -batchmode -projectPath <project> -executeMethod Raum.Sdk.Editor.SdkAudit.RunBatch -raumAuditScene Assets/MyContent/MyScene.unity -raumAuditOutput Logs/scene_audit.json
  ```
- **AssetBundle Build (run once per target: `StandaloneWindows64` and `Android`):**
  ```bash
  Unity -batchmode -projectPath <project> -buildTarget Android -executeMethod _BLX.Lib.AssetBundle.Scripts.AssetBundleBuildSettings.BuildBundleAssets -bundleSettings <name-or-path>
  ```
  - On `AssetBundleDefinition`: set `includeInBuild = true` and assign `sceneAsset` or `folderAsset` by **GUID** (`AssetDatabase.AssetPathToGUID(...)`), never by path.
  - On `AssetBundleBuildSettings`: enable `buildWindows` and `buildAndroid`, and keep `addPlatformToFilename = true` and `useAssetBundleExtension = true` (`<bundle>_<platform>.assetbundle`).

## 4. Platform Facts

- **URP limits (`Medium_PipelineAsset.asset` vs `Very High_PipelineAsset.asset`):** Quest (`Medium`) disables HDR (`m_SupportsHDR: 0`), soft shadows (`m_SoftShadowsSupported: 0`), additional-light shadows (`m_AdditionalLightShadowsSupported: 0`), light cookies (`m_SupportsLightCookies: 0`), and Depth Texture (`m_RequireDepthTexture: 0` — no `_CameraDepthTexture` on Quest, so Scene Depth effects like water edges, soft particles, and depth fade do not work on Quest). Windows (`Very High_PipelineAsset.asset`) and visionOS (`Medium_PipelineAsset_Vision.asset`) enable `m_RequireDepthTexture: 1` (Depth Texture available on Windows & visionOS). Opaque Texture (`m_RequireOpaqueTexture: 0`) is unavailable on all tiers.

How to build, design and check content (workflow, quality rules, gotchas) is not part of this kit: see the companion RAUM Builder Skills (`https://github.com/raum-virtual-collaboration/raum-builder-skills`).
