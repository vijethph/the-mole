# Credits — The Mole (post-jam v1.1)

## Code & tools

- **NavMeshPlus** (2D NavMesh for Unity) — MIT License
  <https://github.com/h8man/NavMeshPlus> — used for guard pathfinding on all floors
  (`com.h8man.2d.navmeshplus`).
- **Unity MCP / MCPForUnity** (`com.coplaydev.unity-mcp`) — development tooling only, not
  shipped in the game build.
- Game code by the team (see README), Unity 2022.3 LTS + URP + Cinemachine + TextMeshPro.

## Art

- Interior tileset ("TIlesThief 1", `Assets/Art/TIles/`) — shipped with the jam build.
- **Kenney — UI Pack** (`Assets/Art/Kenney/UIPack/`) — CC0 — buttons, sliders, alarm LED
  (trimmed to the 9 sprites the game uses).
- **Kenney — RPG Urban Pack** — CC0 — animated thief/guard character sprites
  (`Assets/Art/Kenney/RPGUrban/Characters/`).
- Character drafts and menu art by the team (`Assets/Art/`).

## Audio

- Music: "Perfect for Stealth / Sniper Missions" — desifreemusic (`Assets/Audio/Music/`).
- **Kenney — RPG Audio** (`Assets/Audio/Kenney/`) — CC0 — footsteps, door open/close,
  safe latch & coins (trimmed to the 10 clips the game uses).
- SFX in `Assets/Audio/sounds/` as shipped with the jam build.

## Post-jam upgrade notes (v1.1)

- Guard AI: NavMesh pathfinding, suspicion-meter detection (D2), alarm sweep + auto-reset,
  chase tracking, raycast FOV vision meshes.
- Shell: pause menu, settings, floor intro cards, Floor 1 tutorial hints, alarm feedback.
- Tuning: per-floor suspicion fill time, camera sweep speed, malfunctioning camera counts.

## Post-jam upgrade notes (v1.2)

- Tab character switching implemented natively (previously only the Change button worked;
  the stale-managers bug that broke switching after floor restarts is fixed).
- All menus/HUD restyled with the Kenney UI Pack (CC0); the mole-view room buttons are
  now compact visible buttons instead of overlapping invisible full-screen zones.
- Thief and guards use animated 4-direction Kenney RPG Urban characters (guards: dark
  suit; thief: blue-tinted operative).
- README screenshots re-captured from live gameplay.

## Post-jam upgrade notes (v1.3)

- Room (camera) buttons, main menu, settings, floor-complete and game-over buttons
  restyled at the PREFAB level (instance overrides were silently reverting scene edits —
  the durable fix styles the prefab assets themselves).
- Thief and guards ~2x larger on screen.
- Kenney RPG Audio wired in: footsteps (thief + guards, speed-scaled, spatial), door
  open/close, safe latch + coins on opening.
- Pause menu: bigger buttons and labels.
