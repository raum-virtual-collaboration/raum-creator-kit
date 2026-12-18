# Changelog

All notable changes to the **RAUM Creator Kit** template repository will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and releases track the RAUM SDK API level alongside Semantic Versioning.

## [0.8.0-beta.1] - Unreleased

**SDK API Level:** 8 · **Unity Editor:** `6000.3.21f1`

### Added
- Initial Public Beta template repository structure with root `README.md`, `CHANGELOG.md`, and `THIRD_PARTY_NOTICES.md`.
- RAUM Creator Kit (API level 8) under `Assets/_RAUM/SDK/`:
  - Interactive Building Blocks (`Raum.Sdk.*`), 22 `Spawner_*` RAUM tool placeholders, and `AssetBundle` build pipeline (`BLX.Lib.*`).
  - Editor tools: `RAUM > Building Blocks` (including the **Check** / SDK Doctor tab), `RAUM > Voice Check`, `RAUM > Sound Check`, `RAUM > SDK Showroom > Build Showroom`, and `RAUM > SDK Demo > Build Demo Scene`.
  - Offline multi-page documentation site (`Assets/_RAUM/SDK/.docs/`) and complete Markdown reference (`Assets/_RAUM/SDK/README.md`).

### Changed
- Cleaned Unity project configuration (`Packages/`, `ProjectSettings/`, `Assets/`) for standalone external template usage.
- Hardened `.gitignore` to exclude local workspace artifacts (`Upload/`, `RAUM_MODE.md`, `RAUM_LEARNINGS.md`, `SETUP_CHECKLIST.md`, local upload manifests, and `Assets/_Customer*`) and removed orphan `.meta` tracking.
- Simplified `.gitattributes` to remove unused Git LFS rules while keeping clean Unity YAML and binary handling.
