# MEGATRONUS â€” Toolchain Install Checklist

Target machine: ASUS ROG (RTX 3070 Ti Laptop). Chapter 1 uses **Unity 6 LTS + URP** only.

## Status (verified / in progress)

| Tool | Status | Notes |
| --- | --- | --- |
| Git | **Installed** | `git version 2.55.0.windows.3` |
| NVIDIA GPU | **Present** | GeForce RTX 3070 Ti Laptop GPU |
| NVIDIA driver | Present | `516.40` â€” **update recommended** via NVIDIA App |
| Unity Hub | **Installed** | winget `Unity.UnityHub` 3.21.2 succeeded |
| Unity 6 LTS (6000.0) | **You must install in Hub** | Installs â†’ Install Editor â†’ 6000.0 LTS + Windows Build Support + VS module |
| Visual Studio 2022 Community | **Not installed** | `winget install --id Microsoft.VisualStudio.2022.Community -e` then enable **Game development with Unity** |
| CYPHER project scaffold | **Ready** | `C:\Users\KRYPTON\MEGA_PROJ\CYPHER` â€” Add from disk in Hub after Editor exists |

## 1. Unity Hub

Done via:

```powershell
winget install --id Unity.UnityHub -e --accept-package-agreements --accept-source-agreements
```

Open Hub â†’ sign in (Personal license is fine).

## 2. Unity Editor 6000.0 LTS

Hub â†’ **Installs** â†’ **Install Editor** â†’ latest **6000.0 LTS**.

Modules:

- Microsoft Visual Studio Community 2022 (or install VS separately)
- Windows Build Support
- Documentation (optional)

## 3. Visual Studio (if not bundled)

```powershell
winget install --id Microsoft.VisualStudio.2022.Community -e --accept-package-agreements --accept-source-agreements
```

VS Installer â†’ Modify â†’ workload **Game development with Unity**.

## 4. Open CYPHER

1. Hub â†’ **Projects** â†’ **Add** â†’ `C:\Users\KRYPTON\MEGA_PROJ\CYPHER`
2. Open with Unity 6 LTS (first import takes several minutes)
3. If package versions warn, let Hub/Editor upgrade URP to match your exact Editor patch
4. Read `CYPHER/Assets/_Project/Settings/VOLUME_SETUP.md` (optional â€” auto-created by setup)
5. Read `CYPHER/Assets/_Project/Docs/CH1_BUILD_ORDER.md`
6. **In Unity:** menu **CYPHER â†’ Setup All Chapter 1 Scenes** â†’ Play (see `CYPHER/NEXT_STEPS.md`)

## 5. Do NOT install for Chapter 1

HDRP, Mapbox/OSM, Netcode, ray tracing packs.

## 6. NVIDIA driver update (recommended)

Update from 516.40 for modern URP stability.

## Verify

- [ ] Hub shows Unity 6 LTS
- [ ] CYPHER opens without fatal package errors
- [ ] Scripts show in Project window under `Assets/_Project/Scripts`
- [ ] Double-click a `.cs` â†’ VS IntelliSense
- [ ] Play Mode with bootstrap logs `[MEGATRONUS] Bootstrap ready`
