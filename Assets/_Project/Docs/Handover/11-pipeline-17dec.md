# HillDrive Handover Update — 17 Dec 2026 Pipeline Run

## Final 4 maps
1. JoshimathBugyalRoute — 3,655 m, gain 178 m, 2 hairpins, road 7.1 m avg / 6.1 m tight.
2. MapA_Route (Pithoragarh-Tanakpur) — spline 6,838 m, NH-9, 9-13 m ribbon overlay.
3. HaldwaniNainitalSummit — 5,708 m, gain 345 m, 9 hairpins.
4. DevRudraSangam — 2,790 m, gain 162 m.
Menu: MainMenu final 4 cards only (Joshimath, Tanakpur, Summit, Sangam), each Drive button LoadMapScene explicit. Build scenes = MainMenu + 4 maps.

## Pipeline (reusable, VM ~/workspace/hilldrive-mcp/pipeline/)
- audit_scene.cs: floating/collider/duplicate/terrain-above-road script check first.
- sweep_shots.py: edit-mode camera sweep, 120 shots/map, contact sheets 25/batch.
- drive_route.py: autopilot drive, stuck note + checkpoint teleport, in-game capture.
- contact_sheets.py: half-res labelled sheets.
Rules: backup before big change (Assets/_Project/Scenes/Backup-pipeline/), problems list first, batch fix via code, one verify drive, one map verified before next.

## Fixes this run
- Joshimath: 172 screenshots; floating sign grounded, boom arm raised, 27 barricade blocks off lane, terrace darkened, 5 duplicate snowpeaks off, JOSHIMATH SUMMIT arch. Drive 97.2%, traffic 17+, respawn 0 till 84%.
- MapA: respawn loop at 10.7% fixed with continuous 9-13 m road ribbon collider, 137 guardrails, fog 450-2200, TANAKPUR arch. Verify 22.2%, steep sections still stall car.
- Summit: 120 screenshots; drive 72.4% respawn 0 traffic 25; NAINITAL SUMMIT arch. Floating panels audit 85 (mostly cliff-side, grounding by spline unsafe).
- Sangam: 120 screenshots; drive 96.3% respawn 0 traffic 17; 143 trees/parapet moved off road, DEV-RUDRA SANGAM arch.
- Result: SummitModal present in all 4 maps. Audio: 21 clips in project, ambience objects in scenes, no AudioManager instance in map scenes. Cars: 13 vehicle prefabs in Resources/Vehicles.

## Known remaining
- MapA terrain spikes/holes, floating trees/houses, steep gradient stalls.
- Summit black bench walls, snow patches on road, 1,932 colliders.
- Sangam blue waterfall slabs, 95 duplicates, finish cliff.
- Joshimath snow summit empty, box houses, traffic close.
- Play scene restart behaviour in Editor (cause unproven).
- Hero car texture vs solid pick pending; triangle budget over (hero ~27.8K vs 12-20K target).

## Release checklist
1. Play-verify every menu card (Tanakpur lesson) before APK.
2. APK to phone via USB/Drive (WhatsApp size limit).
3. GitHub push verified with commit hash.
4. Phone test last, by Nevil.
