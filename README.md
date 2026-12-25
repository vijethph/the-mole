<div align="center">
  <h1>The Mole</h1>
  <p><strong>Break in, control both sides of the heist, and outrun trust before it hits zero.</strong></p>
</div>

## About The Project

**The Mole** is a top-down stealth heist game where you play as two roles at once:

- **Thief** - moves through each floor one room at a time, opens the safe, and escapes.
- **Mole** - works from the admin side to manipulate cameras, lights, guards, and alarms.

Your goal is simple: open the safe, reach the exit, and get out before the alarm becomes real.

Each floor is a hand-made level built around one safe, one exit, and a lot of bad decisions waiting to happen. Some systems malfunction. Some alarms are real. Some are not. Every mistake burns trust.

Built for the **2026 UCD NetSoc Game Jam** by a team of two students. The game won **3rd prize** in the jam, and any third-party assets used in the build are credited.

## Screenshots

|                                  Homepage                                   |                                  Mole Gameplay                                   |
| :-------------------------------------------------------------------------: | :------------------------------------------------------------------------------: |
| <img src="Assets/Art/Placeholders/image1.png" alt="Homepage" width="720" /> | <img src="Assets/Art/Placeholders/image4.png" alt="Mole Gameplay" width="720" /> |

|                                  Thief Gameplay 1                                   |                                  Thief Gameplay 2                                   |
| :---------------------------------------------------------------------------------: | :---------------------------------------------------------------------------------: |
| <img src="Assets/Art/Placeholders/image2.png" alt="Thief Gameplay 1" width="720" /> | <img src="Assets/Art/Placeholders/image3.png" alt="Thief Gameplay 2" width="720" /> |

## Features

- Dual control over the thief and the mole (`Tab` switches instantly)
- Top-down stealth gameplay with NavMesh-driven guard patrols and suspicion-meter detection
- Camera scouting and guard diversion
- Partition-based visibility and room navigation
- Deterministic malfunctions and a global trust system
- Hand-authored floors with one safe and one exit each
- Kenney CC0 UI and character art (see Credits)

## Built With

- Unity 2022.3.62f3 LTS
- Universal Render Pipeline
- Cinemachine
- TextMeshPro

## Getting Started

### Prerequisites

- Unity Hub
- Unity Editor `2022.3.62f3`
- Git

### Installation

1. Clone the repository.
2. Open the project in Unity Hub with Unity `2022.3.62f3`.
3. Wait for package import and script compilation to finish.
4. Open a scene and press Play.

## Controls

- `WASD` or arrow keys - move the thief
- `Left Shift` - sprint
- `E` - interact
- `Space` - knockout when valid
- `Tab` - switch between thief and mole

## Credits

- **NavMeshPlus** (h8man) — MIT — guard pathfinding. <https://github.com/h8man/NavMeshPlus>
- **Kenney UI Pack** — CC0 — all menu/HUD buttons, sliders, alarm LED, trust bar. <https://kenney.nl/assets/ui-pack>
- **Kenney RPG Urban Pack** — CC0 — animated thief/guard character sprites. <https://kenney.nl/assets/rpg-urban-pack>
- Music: "Perfect for Stealth / Sniper Missions" — desifreemusic; SFX as shipped with the jam build.
- Everything else by the team (see README).

## Contact

- Game built by [Afonso Ormonde](https://github.com/AfonsoOrmonde) and [Vijeth](https://github.com/vijethph)
- UCD NetSoc Game Jam: <https://itch.io/jam/2026-netsoc-gamejam>
- Results: <https://itch.io/jam/2026-netsoc-gamejam/results>
- Repository: <https://github.com/vijethph/the-mole>
