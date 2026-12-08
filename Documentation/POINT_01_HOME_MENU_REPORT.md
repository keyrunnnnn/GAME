# POINT 01 — HOME MENU UI REDESIGN REPORT

- **Branch:** `feature/point-01-home-menu-redesign`
- **Scene Modified:** `Assets/_Project/Scenes/MainMenu.unity`

## 1. Root Cause
- `CustomizeBtn` was parented directly to `MainMenuCanvas` (`pos=(0, -83)`) instead of `FloatingMenuPanel`.
- `FloatingMenuPanel` had no `VerticalLayoutGroup` and used overlapping manual `anchoredPosition` values (`SettingsBtn` at `y=3`, `StartExpeditionBtn` at `y=-130`, `QuitBtn` at `y=-169`, `SelectRouteBtn` at `y=-245`).

## 2. Changes Applied
- Anchored `FloatingMenuPanel` cleanly on the right side (`anchorMin=(1, 0.5)`, `anchorMax=(1, 0.5)`, `pivot=(1, 0.5)`, `anchoredPosition=(-48, 0)`, `sizeDelta=(450, 520)`).
- Added `VerticalLayoutGroup` (`spacing=16`, `padding=(20, 20, 24, 24)`, `childAlignment=MiddleCenter`, `childControlWidth=true`, `childControlHeight=false`).
- Re-parented `CustomizeBtn` into `FloatingMenuPanel` and ordered siblings:
  1. `StartExpeditionBtn` (`410x96`)
  2. `SelectRouteBtn` (`410x78`)
  3. `CustomizeBtn` (`410x78`)
  4. `SettingsBtn` (`410x78`)
  5. `QuitBtn` (`410x72`)
- Verified `QualityBtn` is already inside `SetPanel` (`active=False` until Settings opens).

## 3. Verification & Limitations
- **Canvas Scaler:** `ScaleWithScreenSize`, `1920x1080`, `matchWidthOrHeight=0.5`.
- **Interactive Clicking / Multi-Aspect Visuals:** `NOT TESTED` in live PlayMode/device in this pass; verified via `LayoutRebuilder.ForceRebuildLayoutImmediate` in `MainMenu.unity`.
