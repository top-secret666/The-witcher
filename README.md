<h1 align="center">TRAILER</h1>
https://github.com/user-attachments/assets/1242311b-51a6-4562-8ce2-8c6ee8512ce0
<p align="center"><sub><i>The trailer may not match the current version of the game build.</i></sub></p>
<h1 align="center">THE WITCHER</h1>
<h3 align="center">Chapter 1 — Pixel Prototype</h3>

<p align="center">
  <strong>Visual novel · horror</strong><br>
  Java · Swing · pixel-art · MVP
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Java-17-orange?style=flat-square" alt="Java 17" />
  <img src="https://img.shields.io/badge/Platform-Windows-0078D6?style=flat-square" alt="Windows" />
  <img src="https://img.shields.io/badge/Status-Alpha_v1.1.0-8B0000?style=flat-square" alt="Alpha" />
</p>

<p align="center">
<img width="640" height="480" alt="geralt-drink" src="https://github.com/user-attachments/assets/be2aaf6a-840e-4a8c-ba27-4b0acbca3519" />
</p>

## Download & play

### [⬇ Download Windows (.ZIP) — v1.1.0](https://github.com/top-secret666/the-witcher/releases/download/v1.1.0/The-Witcher-v1.1.0-Windows.zip)

| Step | What to do |
|:---:|:------------|
| **1** | Download the ZIP using the link above |
| **2** | Extract the archive |
| **3** | Open the `The-Witcher` folder and run **`The Witcher.exe`** |

You do **not** need to install Java separately — the runtime is bundled.  
Keep these together: `The Witcher.exe`, `app/`, `runtime/`.

If the direct link fails, the file is on [**Releases**](https://github.com/top-secret666/the-witcher/releases).

---

## About
This is my first serious pet project: a pixel-art prototype built on **my own Java engine** (Swing, no third-party game frameworks).
The prototype was used to test the core loop: the shop, the contract, the Wolf boss fight and the choice at the end.
### What's next: Unity demo
The project has grown beyond the prototype. I'm now building a **demo in Unity (C#)** based on the same ideas:
- an **original dark-fantasy setting** (moving away from The Witcher universe);
- the Wolf, the Bear and the Viper return as minions of the main bosses;
- pixel pseudo-3D scenes, a visual-novel layer and short play sessions.
The Unity demo is in active development and is not public yet.
> The Witcher names, medallions and art in this prototype are temporary placeholders for a non-commercial student project. All rights to The Witcher belong to CD PROJEKT RED.

##  Testing
 xDefox -> [**Bug Report**](https://github.com/xDefox/Witcher_game_qa_report)

## Architecture

```
View (Swing)  →  Presenter  →  Chapter1Director  →  Domain  →  Model
```

| Layer | Role |
|:-----|:-----|
| **UI** | `dev/src/.../ui/` — frame, input, assets |
| **Presenter** | Connects the screen to chapter phases |
| **Director** | Phases and transitions |
| **Domain** | Combat, loop, shop, VN |

Canonical playthrough: [`docs/chapter1_journey_checklist.md`](docs/chapter1_journey_checklist.md)

---

## Repository layout

```
the-witcher/
├── README.md
├── docs/                 design + chapter canon (presentable only)
└── dev/                  source + packaging tools
    └── src/main/java/com/witcher/   game code (package com.witcher.*)
```

Game media, build overlay, and Windows binaries are **not** in git.  
Playable build: [**GitHub Releases**](https://github.com/top-secret666/the-witcher/releases).

---

## For developers

**Requires:** JDK 17, Windows. Game assets and `dev/tools/release-overlay/` stay on your machine (gitignored).

```powershell
powershell -ExecutionPolicy Bypass -File dev\tools\package-exe.ps1
python dev\tools\make_release_zip.py --version 1.1.0
```
---

## Docs

| File | Description |
|:-----|:---------|
| [`chapter1_journey_checklist.md`](docs/chapter1_journey_checklist.md) | Chapter 1 canon |
| [`glava1_scenariy_volk.md`](docs/glava1_scenariy_volk.md) | Wolf scenario |
| [`glava1_lor.md`](docs/glava1_lor.md) | Lore notes |
| [`design/`](docs/design/) | Loop design |

---

<p align="center">
  <sub>
      Pet project · Dana Stukalova · VGTU · 2024–2026<br>
      Java prototype (own engine) → Unity demo (in development)<br>
    <a href="https://github.com/top-secret666/the-witcher/releases">Releases</a>
    ·
    <a href="docs/chapter1_journey_checklist.md">Playthrough</a>
  </sub>
</p>

<p align="center">
<img width="640" height="640" alt="chilling-geralt-of-rivia" src="https://github.com/user-attachments/assets/8b9fc2b2-220b-4366-8ed9-731684feaeec" />
</p>
