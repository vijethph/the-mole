# The Mole — Post-Jam Improvement Plan

> **Status: DRAFT — awaiting review.** Nothing below will be implemented until you approve.
> Prepared: 2026-12-25 · Budget: 7 days · Project: Unity 2022.3.62f3 LTS, URP 14, 2D top-down.
>
> **How to read this document:** Sections 2–3 diagnose and fix the reported enemy-AI problem.
> Sections 4–7 propose quality upgrades (art, feel, content, release), each with **multiple
> options** and a recommendation. Section 8 turns your picks into a 7-day schedule. Section 11
> is the decision checklist — reply to those points and this becomes an actionable plan.

---

## 1. Goals, non-goals, success criteria

**Why:** The jam is over and the assignment is done. The goal now is to turn a 3rd-prize jam
game into a polished, portfolio-quality title — fixing the known enemy-AI problem along the
way — within one week of focused work.

**Goals**

1. Guards that move believably: purposeful patrol, intelligent alarm response, no wall-hugging
   or wandering.
2. A cohesive, professional art style replacing placeholder tiles/sprites.
3. UI/UX and game feel at retail quality (menus, HUD, feedback, audio).
4. A tuned difficulty curve across all 5 floors and a friction-free first 5 minutes.
5. A shippable build with updated store page, credits, and screenshots.

**Non-goals (out of scope for this week)**

- No new mechanics beyond what the spec defines (no inventory, no fog-of-war rewrite, no
  multiplayer, no save system between floors — spec says no cross-floor persistence).
- No engine/version upgrade (stay on 2022.3 LTS), no Input System migration (keep legacy
  input; it works and is out of the critical path).
- No monetization/backend/live-ops.

**Anti-goals (would make this a failure even if it technically works)**

- Guard movement that still jitters, gets stuck, or ignores walls after the "fix".
- An art style that is a mismatched mix of 3 different packs.
- A week that ends with beautiful screenshots but a build that crashes or has console errors.

---

## 2. Current-state audit (verified in code and scenes)

### 2.1 What already works — keep it

| System                                                           | Evidence                                                                                                                                  |
| ---------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| Dual-role switching (Thief/Mole)                                 | `PlayerManager.cs`, `Tab` flow, both scenes wired                                                                                         |
| Partition system, darkness, knockout                             | All 5 floors have 11 `PartitionController` zones and 4 `GuardAI`s each (verified via script GUIDs in scene YAML)                          |
| Trust & alarm managers                                           | `TrustManager` cost tiers, `AlarmManager` event, both spec-conformant                                                                     |
| Thief catch → knockout-escape window → floor restart / game over | `ThiefController.OnCaught()` → `GameManager.OnThiefCaught(pos)` → 2 s resolution → `EnterKnockoutWindow()` or game over. Flow is coherent |
| 5 hand-authored floors + GameComplete scene                      | `Assets/Scenes/Floor1–5.unity`, progression via `floorSceneOrder`                                                                         |
| Malfunction system, laser traps, safe/exit/door interactables    | Spec-conformant per audit                                                                                                                 |

The roadmap.md status table is stale (it says partitions/floors 2–5 are pending — they exist
now). I'll refresh it as part of this work.

### 2.2 Bugs & issues found (with evidence)

All in `Assets/Scripts/Guards/GuardAI.cs` unless noted.

| #   | Issue                                                                                                                                                                                                                           | Evidence                                           | Impact                                                                                                                                                                       |
| --- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| B1  | **Movement is blind local steering, not pathfinding.** Guards set `_rb.velocity` toward a target and apply a 5-raycast "wall avoidance" nudge (`ApplyWallAvoidance`, lines 258–298). No knowledge of floor layout.              | Lines 109–112, 192–194, 248–250                    | **The reported bug.** Concave geometry (corners, doorways) makes steering forces fight each other → jitter, spinning, running "in random directions", unaware of boundaries. |
| B2  | **Alarm stuck-timer bug:** while sprinting to the alarm, if a guard's velocity dips below `minimumFacingSpeed` (e.g., pinned by its own steering), the search timer counts down and the guard gives up _without ever arriving_. | `AlarmResponseBehavior`, lines 197–205             | Guards abandon alarms they couldn't reach.                                                                                                                                   |
| B3  | **Alarm state never resets itself.** `AlarmManager.RaiseAlarm` sets `Active`; nothing sets it back to `Idle` after guards finish searching (only floor restart does).                                                           | `AlarmManager.cs` lines 39–47                      | Alarm UI indicator stays red for the rest of the floor.                                                                                                                      |
| B4  | **All guards pile onto the same point.** No inter-guard separation, no spread search; 4 guards converge on one tile and shove each other (all use Dynamic `Rigidbody2D`).                                                       | `AlarmResponseBehavior` + physics                  | Looks broken; hides the alarm tile.                                                                                                                                          |
| B5  | **Chase uses a frozen snapshot.** `ChaseThief` heads to the thief's position at catch time and never re-targets, even if the thief walks away in plain sight.                                                                   | Lines 242–256                                      | Guards look dumb during the 2 s catch window.                                                                                                                                |
| B6  | **Detection is an instant teleport-catch.** One frame inside the cone → caught; no reaction time, no "!" moment, no tension ramp.                                                                                               | `CheckForThief` → `OnThiefDetected`, lines 314–347 | Feels unfair and cheap rather than tense (design issue, see §3.3).                                                                                                           |
| B7  | **FOV cone is a static triangle sprite** — shines through walls; a cone pointing at a wall the player can't see misleads both roles.                                                                                            | `FOVCone` child sprite                             | Visual honesty of the core stealth read.                                                                                                                                     |
| B8  | Per-guard `Physics2D.OverlapCircleAll` every `FixedUpdate` — GC allocations ×4 guards ×50 fps.                                                                                                                                  | Lines 317–318                                      | Minor perf/hygiene; use `NonAlloc` buffer.                                                                                                                                   |
| B9  | **No difficulty progression.** Every floor has exactly 4 guards; spec calls for L1:2 → L5:6 plus rising camera speed/malfunction counts.                                                                                        | Scene audit (GUID counts)                          | Floors feel samey.                                                                                                                                                           |
| B10 | **Uncommitted working tree.** `Packages/manifest.json`, `packages-lock.json` modified (the Unity MCP package), plus stray placeholder `.meta` files.                                                                            | `git status` on `fix/remaining-issues-2`           | Need a clean restore point before any changes (Day 0 task).                                                                                                                  |

### 2.3 Asset & UI inventory (current)

- **Tiles:** "TIlesThief 1" commercial-looking interior tileset (100+ tiles, already sliced) and
  "Backyard - Free" (outdoor pack, appears unused in floors). One `Ground and Walls.prefab`.
- **Characters:** `MC_Draft.png` / `Th_Draft.png` drafts; guards are simple sprites; the Mole is
  a camera image (`CameraMole.png`). No walk animation on any character.
- **UI:** uGUI + TextMeshPro; menu/game-over backgrounds are placeholder PNGs; HUD is plain
  text labels (`TrustDisplay`, `AlarmIndicator` tint an image).
- **Audio:** one stealth track + a handful of wav SFX (`alarm.wav`, button clicks, camera
  switch). No mixer groups/ducking; `AudioManager` is string-lookup based.
- **What this means:** the bones are fine but everything reads as "jam placeholder". This is
  the biggest perceived-quality gap after guard movement.

---

## 3. Stream A — Guard AI & navigation (the reported issue)

### 3.1 Root cause

`GuardAI` steers with direct velocity + raycast nudges. That can follow a straight corridor but
cannot route around a room to reach an alarm on the far side of the building — it has no map.
Every observed symptom (random directions, wall hugging, no boundary awareness, guards not
reaching alarms) follows from that one decision. The fix is to give guards **global
pathfinding** and keep the existing state machine on top of it.

### 3.2 Pathfinding library — options

| Option                                        | What                                                                                                                                                                                                   | License / cost                            | Fit for this project                                                                                                                                                                                                                                                   | Effort                    |
| --------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ----------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------- |
| **A1. NavMeshPlus (h8man)** ⭐ recommended    | Unity's official NavMesh engine adapted to 2D: `NavMeshSurface` bakes from **Tilemap/Sprite/Collider2D**, agents use `NavMeshAgent` on the XY plane. 2.4k★, MIT, installs via Package Manager git URL. | MIT, free                                 | Excellent. Levels are tilemap-based — the surface bakes from the geometry already there. Same API/skill set as Unity's supported navigation; the `initialize-ai-navigation` skill's workflow (bake → agents → validation via `CalculatePath`) applies almost directly. | ~1 day incl. all 5 floors |
| **A2. A\* Pathfinding Project (Free 4.2.17)** | Aron Granberg's industry-standard pathfinding. Grid graph + 2D physics support + path smoothing are in the **free** tier; funnel modifier / RVO local avoidance / tags are Pro ($100).                 | Free tier; Unity 2019.3+ (incl. 2022 LTS) | Very good. Grid graph auto-scans colliders; `Seeker` + AIPath scripts drive movement. Free-tier limits don't hurt at this scale (≤6 guards, 5 small floors). Slightly heavier dependency; free branch last updated Nov 2021.                                           | ~1–1.5 days               |
| **A3. Custom grid A\***                       | Hand-written A\*/BFS over the tilemap grid (~200–300 lines + editor debug view).                                                                                                                       | Own code, no dependency                   | Good but reinvents the wheel. Full control, zero install risk, but testing burden is on us and the week is short.                                                                                                                                                      | ~1.5–2 days               |
| A4. Keep steering, patch it                   | Better obstacle avoidance + stuck recovery + waypoint-graph following.                                                                                                                                 | —                                         | **Not recommended.** It is the root cause; more raycasts won't fix concave geometry.                                                                                                                                                                                   | (rejected)                |

**Recommendation: A1 (NavMeshPlus).** Rationale: bakes from the tilemap colliders that already
exist in all 5 floors, MIT + free, is the de-facto standard for 2D NavMesh in Unity, keeps us on
Unity's navigation API (transferable knowledge), and its composite-collider support matches the
project's tilemap walls. A2 is the fallback if baking misbehaves on any floor.

**Guard prefab changes (either library):** guard keeps its `Rigidbody2D` (kinematic or
`isKinematic`/simulated for collision contacts per Unity's mixing-components rules), loses
`ApplyWallAvoidance` entirely; `Patrol()`, `Investigate()`, `AlarmResponse`, `Chase` all become
"set destination, look at velocity". FOV cone and detection stay.

### 3.3 Detection model — options (design choice, changes game feel)

| Option                                      | Behavior                                                                                                                                                                                                                                     | Feel                                                 | Effort                                 |
| ------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------- | -------------------------------------- |
| D1. Keep instant catch + grace              | Cone flashes, 0.3 s grace window, then caught. Same rules as the jam build.                                                                                                                                                                  | Snappy, harsh, Hotline-Miami-lite                    | ~2 h                                   |
| **D2. Suspicion fill meter** ⭐ recommended | Cone turns orange and fills while the thief is exposed; full → caught. Partial fill decays; ≥50 % makes that guard investigate the last-known position (ties beautifully into the existing Investigate state and the mole's diversion role). | Tense, readable, "fair"; a top-stealth-game standard | ~0.5 day                               |
| D3. Full alert hierarchy                    | Patrol → Suspicious → Search → Chase with inter-guard alert propagation, hearing (sprint noise), coordinated floor sweeps.                                                                                                                   | Deep, systemic                                       | 2+ days — stretch goal only, cut first |

**Recommendation: D2.** It reuses `Investigate`, gives players counterplay (duck out of a filling
cone), and every floor gets more interesting for free. If the schedule slips, D1 is the
pre-agreed fallback.

### 3.4 Behavior upgrades (all options include these)

1. **Alarm response done right:** guards path to the alarm _nearest-first_ (spec), arrive, then
   **sweep nearby partitions** (2–3 sample points around the source) for the search duration
   instead of standing still; return to patrol via their nearest waypoint. Fixes B2, B4, and
   the "guards stare at a wall" symptom.
2. **Chase tracking:** while the thief is visible, re-target every 0.25 s; on loss of sight,
   continue to last-known position, then sweep (fixes B5; makes the 2 s catch window look
   intelligent).
3. **Inter-guard separation:** local avoidance (A1 gives this via `NavMeshAgent` avoidance;
   A2 free doesn't → add a simple separation force).
4. **AlarmManager auto-reset:** state returns to `Idle` when the last guard finishes searching
   (fixes B3).
5. **FOV cone as a real vision mesh:** raycast polygon clipped by walls (fixes B7) — guards
   and security cameras both get it. This is also the single biggest _visual_ honesty upgrade
   for a stealth game.
6. **Hygiene:** `OverlapCircleNonAlloc` (B8), remove debug `Debug.Log` spam in release paths.

### 3.5 Verification gates for Stream A

Baseline first (Day 0): short capture of current guard behavior per floor. After the change:

- Editor validation via MCP `script eval`: every guard can `CalculatePath` to every waypoint,
  the safe, the exit, and every partition center on every floor → `PathComplete`.
- One Play-mode session per floor reading guard state/positions through `script eval` (no
  added logging left in scripts): trigger a laser → all guards arrive at source ≤ 2 s of
  path distance, sweep, return; trigger mole investigate → guard arrives at target; knockout
  in darkness still works end-to-end.
- Zero console errors (`read_console`) after each step.

---

## 4. Stream B — Art & asset direction

The game already commits to a style seed: 16 px interior tiles, top-down office heist. Pick
**one** cohesive direction. Mixing packs is the anti-goal here.

| Option                                       | Contents                                                                                                                                                             | License / cost                                                                                                                    | Pros                                                                                       | Cons                                                                                                      |
| -------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------ | --------------------------------------------------------------------------------------------------------- |
| **B1. Kenney CC0**                           | `RPG Urban Pack` (city/interior tiles), `Topdown Shooter` (top-down characters incl. suited "agent" reads), UI packs, 3 audio packs — all CC0, no attribution needed | **Free, zero risk**                                                                                                               | One-stop, safe for a public release, includes UI + SFX                                     | Style is flat/cartoony; "urban" interiors are street-level, less office-heist; characters lack walk anims |
| **B2. LimeZu "Modern" packs** ⭐ recommended | `Modern Interiors` (16×16) + `Modern Office (Revamped)` — the reference modern top-down office look; animated characters (walk/idle), doors, desks, safes, computers | **Paid, ~$14 total** (Interiors ~$10 + Office ~$4). ⚠️ the _free_ version is **private-use only** — not usable for a public build | Best thematic match on the market for this game; characters animate; huge tile coverage    | Small cost; 16×16 pixel style at 1× may look small — pair with PixelPerfectCamera (skill available)       |
| **B3. AI-generated pack**                    | Generate tiles/characters/key art via the Unity MCP `generate_image` tool (fal.ai/OpenRouter, bring-your-own key)                                                    | Free-ish + API credits                                                                                                            | Unique style; great for **key art** (menu background, floor intro cards, itch page banner) | Inconsistent across a whole tileset; no walk cycles; iteration risk in a 1-week budget                    |
| B4. Blender-custom sprites                   | Model thief/guard/props in Blender (via your Blender MCP), render orthographic top-down sprite sheets incl. walk cycles                                              | Free + lots of time                                                                                                               | Fully unique, animatable, cohesive                                                         | The most expensive option (~2 days alone). Stretch/premium only                                           |

**Recommendation: B2 for the tileset/characters (if spending ~$14 is OK), B3 for key art only,
Kenney CC0 as the fully-free fallback.** If you'd rather spend $0, B1 is a genuinely good
outcome — Kenney's quality is high and the license is bulletproof; the office look suffers a
little. B4 only if Stream A finishes early.

**Scope of the asset pass (any option):** replace floor tiles + wall/door/prop sprites on all 5
floors; thief/guard/mole character sprites with walk cycles; safe, laser, security-camera,
exit, HUD icons; menu/game-over/complete backgrounds (key art); a `CREDITS.md` with the exact
license block for every pack (required for itch). The tile swap will be scripted via the Unity
MCP (tile asset remap per floor) rather than hand-painted, with one floor fully approved before
the other four are converted.

---

## 5. Stream C — Game feel, UI/UX & audio

Guided by the `craft-game-floors` floors (art bible → feel pass → audio → shell → scorecard),
scoped to this game:

**UI/UX (uGUI + TMP, matching the existing framework — per the `create-ui` skill):**

- Main menu with key art, Play / Settings / Credits / Quit.
- Pause menu (Esc) — currently missing entirely; a paused game with a resume/restart/quit.
- Settings: master/music/SFX sliders into an AudioMixer (with the standard
  `MusicVol`/`SFXVol` exposed params), fullscreen toggle.
- Floor intro card ("Floor 2 — Accounts Department" + 1 line of flavor) on each floor load.
- HUD polish: trust meter as a **bar** with color shift toward red (not "Trust: 95" text),
  alarm banner with countdown-to-search-end, styled interaction prompts, knockout hint when
  conditions are dark+1 guard.
- Floor 1 = silent tutorial: contextual one-line hints (move, sprint, Tab, E, alarm) that
  fade after first use; no tutorial scene.

**Juice / VFX:**

- Suspicion cone fill (D2) with a soft "!" pop on full detection; guard alert barks.
- Alarm moment: red vignette pulse, light flicker, siren layer over music (music ducks via
  mixer), 0.2 s camera shake.
- Safe open: heist sting + sparkle; exit door highlight after safe opens ("get out" beat).
- Knockout: puff + guard zzz sprite; partition dark-fade smoothed.
- Footstep audio for thief/guards (guards audible before visible = stealth information).
- Raycast FOV meshes (from §3.4) double as the cameras'/guards' look upgrade.

**Audio:**

- Route everything through an AudioMixer (Music/SFX groups) with ducking on alarm (the
  `route-audio-to-mixer-groups` skill workflow).
- Source options: Kenney audio packs (CC0) as the base; optionally 1–2 generated stingers
  via MCP `generate_audio` (alarm sting, safe-open) if you want a custom signature sound.

**Effort:** ~1.5 days. Each item is small; the list is long — the schedule pairs it with
content tuning so neither starves.

---

## 6. Stream D — Content & difficulty

- **Difficulty curve per spec:** guards L1:2 → L5:6; camera count/sweep speed and malfunction
  counts rise per floor (all data-driven via existing inspector fields — no new systems).
- **Level tuning pass:** play each floor after the AI + art changes; guard patrol routes and
  laser/camera placement re-checked against new detection model (D2 makes some floors easier;
  add cameras/guards where tension drops).
- **Mole-side polish:** camera-feed UI framing, room-switch transitions smoothed, action panel
  button states (disabled while cooldown/duration active).
- ~1 day, inseparable from Stream A changes (detection retuning).

---

## 7. Stream E — Release readiness

- Full 5-floor playthrough QA (both roles), zero console errors.
- Fresh screenshots + a 20–30 s gameplay GIF/trailer for the itch page; update README images.
- Updated `itchiosubmission.md` copy to reflect new features; publish new build.
- Platforms: **Windows x64 build is the must**; **WebGL is a stretch goal** (broader audience
  for itch discovery; must pass a perf check with the render-texture camera feeds — the spec's
  own perf note). Decide in the checklist.
- Tag `v1.1-postjam`, clean git history, `CREDITS.md` shipped.

---

## 8. Proposed 7-day schedule

Assumes one developer + agent tooling (Unity MCP live now, Blender MCP available). If your
teammate joins, Streams B and C parallelize cleanly.

| Day                 | Focus                                                                                                                                                                     | Deliverable gate                                                                    |
| ------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------- |
| **0** (~2 h, today) | Approvals + prep: commit the dirty working tree (B10), refresh roadmap status table, install navigation package, capture baseline clip of guard behavior                  | Clean restore point; baseline footage                                               |
| **1**               | **Stream A core:** NavMeshPlus surface bake on all floors, guard movement on paths (patrol + investigate), delete steering code                                           | Gate §3.5: `PathComplete` everywhere, patrol looks right on all 5 floors            |
| **2**               | **Stream A behavior:** alarm nearest-first + sweep, chase tracking, separation, AlarmManager auto-reset, NonAlloc                                                         | Trigger laser on each floor: guards converge, sweep, return — verified in Play mode |
| **3**               | **Detection:** D2 suspicion meter (or D1 fallback), raycast FOV meshes for guards + cameras, alert feedback                                                               | Thief caught/knockout flow green end-to-end; cone no longer shines through walls    |
| **4**               | **Stream B art:** chosen pack imported, Floor 1 fully re-skinned and approved, then MCP-scripted conversion of floors 2–5; characters with walk cycles; key art for menus | One screenshot of each floor in the new style you'd be happy to post                |
| **5**               | **Stream C:** menus, pause, settings + mixer, HUD, floor intro cards, tutorial hints, juice + audio pass                                                                  | `craft-game-floors` scorecard run — all 6 axes ≥ 3/5                                |
| **6**               | **Stream D:** difficulty curve, per-floor tuning playtest, mole UI polish, buffer for any slipped Stream A item                                                           | Full playthrough recorded, tuning notes closed                                      |
| **7**               | **Stream E:** QA pass, screenshots/trailer, README + credits + itch update, Windows build (+WebGL if stretch approved), tag release                                       | Build artifact exists and runs clean                                                |

**Cut order if time runs short** (never cut Days 1–3 or 7): WebGL → Blender custom sprites →
D3-style extras → Floor-5 prop richness (keep tile consistency) → trailer (screenshots suffice).

---

## 9. Verification approach (how we'll know it's actually fixed)

1. **Every code change lands with a play check**, not just a green compile — driven through
   the live Unity MCP: enter Play mode once, read guard/thief state via `script eval`, never
   leaving debug logging behind.
2. **Pathfinding proven per floor:** every guard × (waypoints ∪ alarm points ∪ partition
   centers) returns `PathComplete`; agents' `remainingDistance` decreases.
3. **Console zero-errors** after each day (`read_console`).
4. **Visual done-gate:** the `craft-game-floors` visual scorecard (six axes, ≥3 each) before
   the release day.
5. **Full playthrough** on the final build artifact, not the editor.

---

## 10. Risks, blockers & notes

**No hard blockers.** Things you should know before approving:

1. **Working tree is dirty** (package manifest changes + stray `.meta`s). Must be committed
   first so we always have a rollback point (Day 0).
2. **LimeZu free ≠ usable:** the free Modern Interiors version is explicitly private-use only
   — a public build needs the paid packs (~$14 total). Decision point.
3. **AI image/audio generation needs API keys** (fal.ai / OpenRouter, via the Unity MCP tools,
   bring-your-own-key) and may consume credits — only required for options B3/C2 stingers.
4. **A\* Free (4.2.17, Nov 2021)** is the older branch — compatible with 2022 LTS per its docs,
   but NavMeshPlus is the actively-used standard; that's why A1 is recommended.
5. **Biggest schedule risk:** the Day-4 art conversion across 5 floors. Mitigation: one-floor
   approval gate + scripted tile remap; worst case floors 3–5 get the new tiles with lighter
   prop dressing.
6. All proposed packages are compatible with Unity 2022.3 LTS / URP 14. No version upgrades
   planned. Legacy Input stays (out of scope).

---

## 11. Decision checklist — please reply to these

1. **Navigation library:** A1 NavMeshPlus (recommended) / A2 A* Free / A3 custom grid A*. - user decision: A1 NavMeshPlus (I have installed it).
2. **Detection model:** D1 instant + grace (jam-faithful) / **D2 suspicion meter (recommended)**
   / D3 full hierarchy (stretch only). - user decision: D2 suspicion meter
3. **Art direction:** B2 LimeZu paid ~$14 (recommended, best office-heist look) / B1 Kenney CC0
   ($0) / B3 AI-generated / B4 Blender custom (stretch). If B2: OK to spend? If B3: confirm API
   key availability. - user decision: B1 Kenney CC0 (I've downloaded it into Assets/UI folder which can be moved to suitable place)
4. **Difficulty & tutorial work (Stream D):** in scope? (recommended yes — it's cheap and
   makes the 5 floors feel authored). - user decision:
5. **Platforms:** Windows only / Windows + WebGL (stretch).- user decision: Windows only.
6. **Anything off-limits?** e.g. keep instant-catch feel, keep existing tileset, don't touch
   the mole scene, etc. - user decision: No.
7. **Confirm the schedule assumption:** 7 days, one dev + agent tooling (or is your teammate
   joining for any of it?). - user decision: Confirmed.

Once you've picked, I'll expand each selected stream into a detailed implementation plan
(exact files, per-task test gates, commit points) for a final quick sign-off before execution.

---

## Appendix — references

- NavMeshPlus (h8man): <https://github.com/h8man/NavMeshPlus> — MIT, 2.4k★, wiki + HOW-TO.
- A\* Pathfinding Project: free download + free-vs-pro comparison — <https://arongranberg.com/astar/download>, <https://arongranberg.com/astar/freevspro>.
- LimeZu Modern Interiors (free version is private-use only): <https://limezu.itch.io/moderninteriors> · Modern Office: <https://limezu.itch.io/modernoffice>.
- Kenney (all CC0): <https://kenney.nl/assets> — RPG Urban Pack, Topdown Shooter, UI packs, audio packs.
- Unity AI Navigation (the 3D package NavMeshPlus forks): <https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/InstallAINav.html>.
- Unity MCP tooling available in this session: live Editor (`the-mole@d89414b26238fc0d`, idle, connected), scene/asset/script management, `generate_image`/`generate_audio` (BYO key), Blender bridge.
- Project docs: `Documentation/gamespecification.md` (spec), `Documentation/roadmap.md` (jam roadmap; status table to be refreshed), `Documentation/itchiosubmission.md`.
