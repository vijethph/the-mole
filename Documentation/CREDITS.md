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
- Character drafts and menu art by the team (`Assets/Art/`).

## Third-party packs in the repository (not referenced by the shipped build)

- **Kenney — RPG Urban Pack** (`Assets/UI/`) — CC0 1.0 (see `Assets/UI/License.txt`).
  Included in the repo for future art passes; the shipped floors use the interior tileset above.

## Audio

- Music: "Perfect for Stealth / Sniper Missions" — desifreemusic (`Assets/Audio/Music/`).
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
