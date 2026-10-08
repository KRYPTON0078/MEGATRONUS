# MEGATRONUS â€” Day / Night Volume Authoring (after first Unity open)

Packages already requested in `Packages/manifest.json`:
- URP (`com.unity.render-pipelines.universal`)
- Input System
- Cinemachine
- AI Navigation
- UGUI (TextMeshPro via Unity 6 UGUI)

## Create Volume profiles (Editor)

1. `Assets/_Project/Settings` â†’ Right-click â†’ **Create â†’ Volume Profile**
   - Name: `DayVolume`
   - Name: `NightVolume`
2. Add a **Global Volume** to `RC_Hub` (and campus scenes).
   - Assign `DayVolume` / `NightVolume` to two Volume components OR one Volume you swap.
3. Wire them on `DayNightController` (sun Light + volumes).

### DayVolume overrides
- Tonemapping: ACES
- White Balance: slightly warm
- Bloom: low
- Vignette: soft
- Fog / Volume Fog: light sea haze if using URP fog volume

### NightVolume overrides (cyber-mystic)
- Tonemapping: ACES
- Color Adjustments: contrast up, teal/magenta push
- Bloom: high on emissives
- Chromatic Aberration: subtle
- Film Grain: fine
- Vignette: medium
- Lift/Gamma/Gain: deep blue-black shadows, cyan highlights for EssÃªncia

### Quality tiers
Project Settings â†’ Quality â†’ create **Low / Medium / Ultra**. Ultra = default on the ROG laptop.
URP Asset (Ultra): HDR on, Soft shadows, SSAO, SSR if available, Forward+.

### Input System
Edit â†’ Project Settings â†’ Player â†’ **Active Input Handling = Both** (until actions asset is authored).

### First Play test
1. Open `RC_Hub` (create scene in Editor if YAML placeholders fail to load).
2. Add empty `Systems` object + `CypherBootstrap` + `ResidentialCollegeHub` + `DayNightController`.
3. Create UI buttons â†’ `SelectDayMode` / `SelectNightMode` / `BankEssence`.
4. Press Play â€” Console should log period changes; fog/sun should swap.
