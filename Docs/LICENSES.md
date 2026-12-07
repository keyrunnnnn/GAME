# HillDrive — Asset & Audio Licensing Registry

**Project:** HillDrive (`com.digitastic.hilldrive`)  
**Updated:** 2026-12-02

## 1. Vehicle Trademarks & Fictionalization Policy
- Prior to public Google Play release, all real-world vehicle brand names and model trademarks (`Thar`, `Bolero`, `Scorpio`, `Fortuner`, `Hilux`, `Jimny`, `Gypsy`, `Defender`, `Wrangler`, `G63`, `Raptor`, `Safari`, `Duster`, `Alto`, `Isuzu`) **must** be replaced with original fictional display names and de-badged textures, OR backed by written OEM licensing agreements.
- Internal prefab/script identifiers remain unchanged for asset stability; player-facing strings in `VehicleCatalog` and `CarSpecSO.displayName` are the single point of display-name control.

## 2. Third-Party 3D Models & Audio Audit Checklist
| Asset / Folder | Source / Attribution | Licence Type | Commercial Use Cleared? | Action Required Before Store Launch |
|---|---|---|---|---|
| `Assets/_Project/Models/Vehicles/*` | Mixed third-party / Sketchfab / custom | Unverified | **No** | Verify each model's CC-BY / Standard / Royalty-Free licence or replace with licensed/original meshes; remove manufacturer badges/plates |
| `Assets/_Project/Audio/*` | Mixed engine / ambient / UI SFX | Unverified | **No** | Archive receipts / CC0 / Royalty-Free certificates in `Docs/Licenses/` |
| `Assets/TextMesh Pro/*` | Unity TMP (`LiberationSans SDF`) | SIL OFL / Apache 2.0 | **Yes** | Keep attribution if required |
| `Assets/_Project/Textures/Environment/*` | Project-generated PBR textures | Original | **Yes** | None |
