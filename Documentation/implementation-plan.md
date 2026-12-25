# The Mole — Post-Jam Upgrade Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the guard AI's broken steering movement with NavMesh-based pathfinding, upgrade detection to a suspicion meter, re-skin the game with Kenney CC0 assets, and ship a polished Windows build — per the approved `Documentation/improvement-plan.md`.

**Architecture:** Guards keep their existing state machine (`Patrol/Idle/Investigate/Returning/AlarmResponse/ChaseThief`) but move via `NavMeshAgent` on a NavMeshPlus-baked 2D surface instead of direct `Rigidbody2D` velocity. Detection gains a fill-decay suspicion layer before the existing catch flow (unchanged `ThiefController.OnCaught()` → knockout-window resolution). All art/UI/audio is replaced with Kenney CC0 packs inside the existing uGUI+TMP framework. No new gameplay systems beyond the spec.

**Tech Stack:** Unity 2022.3.62f3 LTS, URP 14, 2D physics, legacy Input Manager, uGUI + TextMeshPro, NavMeshPlus (`com.h8man.2d.navmeshplus`, MIT), Kenney CC0 asset packs. Verification runs through the live Unity MCP (`tools.unityMCP.*` via Code Mode `execute`).

**Spec:** `Documentation/improvement-plan.md` (approved decisions below) · `Documentation/gamespecification.md` (game rules) · `Documentation/roadmap.md` (jam history; status table is stale — partitions and Floors 2–5 exist).

**Approved decisions (from improvement-plan.md §11):** A1 NavMeshPlus (already installed in `Packages/manifest.json`) · D2 suspicion meter · B1 Kenney CC0 (UI Pack already imported at `Assets/UI/`) · Windows-only build · nothing off-limits · 7-day budget, one dev + agent tooling. Stream D (difficulty + tutorial) was left blank in the checklist — **treated as approved per the recommendation**; tell your human partner to veto if unwanted.

---

## Global Constraints

- Unity 2022.3.62f3 LTS + URP 14. No engine/package version changes beyond what's installed. **Legacy Input stays** — do not install or migrate to the Input System package.
- Do not change the public API of `GuardAI.RespondToAlarm(Vector2, float)`, `OrderInvestigate(Vector2)`, `StartChasingThief(Vector2)` — `AlarmManager`, `Mole`, `GameManager`, and scene wiring depend on them. Do not rename namespaces (`TheMole.*` pattern).
- Every script change: refresh + compile check (`tools.unityMCP.refresh_unity`, then `tools.unityMCP.read_console` → zero errors) **before** scene work. After compile, check `mcpforunity://editor/state` → `data.compilation.is_compiling` false.
- Every behavior change gets one Play-mode verification driven through MCP (`tools.unityMCP.manage_editor` play control, read state via `tools.unityMCP.execute_code`). **Never leave debug logging or test code in runtime scripts.**
- Asset licensing: CC0/MIT only. Never move imported asset folders on the filesystem — use `tools.unityMCP.manage_asset` (action `move`) so `.meta` GUIDs survive; new packs go under `Assets/Art/Kenney/`. Do not delete the old tileset/character assets until Task 12 QA passes.
- `execute_code` runs a **statement block, not a file**: no `using` directives (CS0210), fully-qualified type names (CS0246), write `UnityEngine.Object` not `Object` (CS0104).
- Legacy `Input` class reads are allowed in this project (existing convention); `Esc` for pause uses `Input.GetKeyDown(KeyCode.Escape)` like the rest of the code.
- Windows x64 is the only build target. Do not add platforms.
- One commit per task (message pattern below). Branch: create `feat/postjam-upgrade` in Task 0 and commit every task there.
- Unity instance for MCP calls: `the-mole@d89414b26238fc0d` (verify with `mcpforunity://instances` at start; pin with `set_active_instance` if multiple connect).

## Review Focus

Five failure modes the spec implies but individual tasks might not exercise. Each is pinned to its owning task's gate — run them, don't skip them.

1. **Partition triggers stop firing when guards move via NavMeshAgent.** Guards' `Rigidbody2D` becomes Kinematic and the agent drives the transform; if `Physics2D.autoSyncTransforms` is off, `PartitionController.OnTriggerEnter2D` never fires → `GuardCount` wrong → knockout mechanic silently breaks. *Pinned test: Task 1 Step 7 (GuardCount changes as a guard patrols) and re-run after Task 3.*
2. **NavMesh bake comes out empty or wall tiles are walkable** (NavMeshPlus known issue on 2022.3: must create a NavMeshAgent before first bake). *Pinned test: Task 1 Steps 5–6 (path routes around walls, not through).*
3. **Doors block guard paths** — closed `Door` physics colliders carve nothing, agents grind against doorways; locked doors are hard blockers. *Pinned test: Task 1 Step 6 (PathComplete across every doorway a patrol uses; `Door.OpenForGuard` policy).*
4. **Alarm/suspicion state survives floor restart** (scene reload leaves singletons' stale state; AlarmIndicator stays red; a half-filled meter re-catches instantly). *Pinned test: Task 3 Step 6 and Task 5 Step 7 (restart cycle resets everything).*
5. **Art import breaks existing scene references** (filesystem moves reimport with new GUIDs → every sprite reference in 5 floors dies). *Pinned rule: Global Constraints asset rule; pinned test: Task 7 Step 4 (all floors load with zero missing-reference errors).*

---

## File Structure

New/modified files, by folder (follows the existing `Assets/Scripts/<Area>/` pattern):

```
Assets/Scripts/Guards/GuardAI.cs            (modified — agent-driven movement, suspicion)
Assets/Scripts/Guards/SuspicionMeter.cs    (new — pure fill/decay logic, unit-tested)
Assets/Scripts/Guards/GuardAI.cs.meta       (auto)
Assets/Scripts/Miscellaneous/FovMeshRenderer.cs   (new — raycast vision mesh, guards + cameras)
Assets/Scripts/Interactables/Door.cs       (modified — OpenForGuard)
Assets/Scripts/Managers/AlarmManager.cs     (modified — nearest-first, auto-reset)
Assets/Scripts/UI/PauseMenu.cs              (new)
Assets/Scripts/UI/FloorIntroCard.cs         (new)
Assets/Scripts/UI/TutorialHints.cs          (new, Floor 1 only)
Assets/Scripts/UI/TrustDisplay.cs           (modified — bar + color shift)
Assets/Scripts/UI/AlarmIndicator.cs         (modified — banner + countdown)
Assets/Scripts/UI/SettingsManager.cs         (modified — mixer sliders)
Assets/Scripts/UI/MainMenuUIManager.cs      (modified — restyle wiring)
Assets/Scripts/Miscellaneous/AlarmFeedback.cs     (new — vignette pulse + camera shake)
Assets/Scripts/Miscellaneous/FootstepAudio.cs     (new — thief + guards)
Assets/Scripts/Managers/AudioManager.cs     (modified — AudioMixer groups)
Assets/Editor/SuspicionMeterTests.cs        (new — EditMode tests)
Assets/Art/Kenney/                          (new — all Kenney packs, one folder each)
Assets/Audio/Music/..., Assets/Audio/sounds/ (extended with Kenney SFX)
Documentation/CREDITS.md                    (new)
Documentation/roadmap.md                    (modified — status table refresh)
```

Scenes touched: `Floor1–5.unity` (NavMesh object, guard count changes, art), `MenuBuilding.unity`, `MoleScene.unity`, `GameComplete.unity` (UI restyle). Prefabs touched: `Guard.prefab`, `Thief.prefab`/`ThiefRoot.prefab`, `Door.prefab`, `CameraRoom.prefab`.

---

## Task 0: Restore point, branch, inventory (~1 h)

**Files:** none in Assets. Branch + docs.

- [ ] **Step 1: Commit the dirty tree and branch.**
  Run: `git status --short` — expect modified `Packages/manifest.json`, `packages-lock.json`, `the-mole.sln`, untracked `Assets/UI/`, placeholder `.meta`s. Commit all on the current branch (`fix/remaining-issues-2`) as `chore: unity mcp package + kenney ui pack + navmeshplus install`, then `git checkout -b feat/postjam-upgrade`.
- [ ] **Step 2: Confirm NavMeshPlus resolved.** `tools.unityMCP.manage_packages` (query) → `com.h8man.2d.navmeshplus` present and resolved (it's already in `manifest.json`); `read_console` → no errors.
- [ ] **Step 3: Confirm the Kenney UI Pack.** `Assets/UI` contains `tilemap_packed.png`, `License.txt`, `Tiles/tile_*.png` (16 px, 1 px spacing — from `Assets/UI/tilemap/tilemap.txt`). Read `License.txt` — must say CC0. Slice it: import settings Multiple sprites, grid 16×16, spacing 1, via the sprite-editor skill or `manage_texture`/import settings. Leave the folder at `Assets/UI` (references may already exist).
- [ ] **Step 4: Refresh the stale roadmap status table** in `Documentation/roadmap.md` (partitions exist — 11 per floor; Floors 2–5 exist with 4 guards each; Sections 3/5/7/8 wiring is done per this plan's audit). Commit: `docs: refresh roadmap status to current state`.

## Task 1: NavMesh on Floor 1 — guard movement via NavMeshAgent (pilot) (~half day)

**Skills:** Read `using-unity` reference `initialize-ai-navigation/references/navigation-system.md` (workflow + validation rules; it targets the 3D package — NavMeshPlus is its 2D fork, same validation semantics). Read the NavMeshPlus HOW-TO gotchas embedded below; do not re-fetch.

**NavMeshPlus known issues that WILL bite on Unity 2022.3 (from the official wiki, 2026-03):**
- Create a dummy GameObject with `NavMeshAgent` **before** the first Bake, or the surface bakes empty / gizmos don't render.
- In `Start()`: `agent.updateRotation = false; agent.updateUpAxis = false;` or agents rotate off-screen.
- Pre-Unity 6 Y-axis bug: `NavMeshAgent` sticks when moving straight up (x = 0). Apply drift in every destination call:
  `static readonly float AgentDrift = 0.0001f;` → if `Mathf.Abs(transform.position.x - target.x) < AgentDrift)` use `target + new Vector3(AgentDrift, 0, 0)`.
- `NavMeshCollectSources2d` → `Use Geometry: Physics Colliders` (our walls are `Collider2D`/Tilemap colliders, not meshes).
- The bake needs explicit world bounds: one bounds `GameObject` with a `NavigationModifier` (or "override by grid" squares), else the surface hugs only marked sources.

**Files:**
- Modify: `Assets/Scripts/Guards/GuardAI.cs`, `Assets/Prefabs/Guard.prefab`, `Assets/Scenes/Floor1.unity`

**Interfaces:**
- Produces: `GuardAI` private `UnityEngine.AI.NavMeshAgent _agent`; private `void DriveTo(Vector2 destination, float speed)` (applies drift, sets `agent.speed`); private `bool HasArrived(float threshold)` (`!agent.pathPending && agent.remainingDistance <= threshold`); `FaceByVelocity()` now reads `_agent.velocity`. Deletes `ApplyWallAvoidance` and all `_rb.velocity` writes. `Rigidbody2D` becomes Kinematic (agent drives the transform; collider stays for partition/detection triggers).

- [ ] **Step 1: Modify `GuardAI`.** Replace movement in `Patrol()`, `Investigate()`, `AlarmResponseBehavior()`, `ChaseThiefBehavior()` with `DriveTo(...)`; delete `ApplyWallAvoidance` and the velocity-threshold stuck logic (arrival is now `HasArrived`). `Awake()`: `_agent = GetComponent<UnityEngine.AI.NavMeshAgent>(); _agent.updateRotation = false; _agent.updateUpAxis = false;` Keep detection (`CheckForThief`) and FOV coloring untouched this task.
- [ ] **Step 2: Update `Guard.prefab`.** Via `manage_prefabs` (open stage) or `manage_components`: add `NavMeshAgent` (speed 3, angularSpeed 360, acceleration 8, stoppingDistance 0.2, radius 0.4, avoidancePriority 50); set `Rigidbody2D.bodyType = Kinematic`. Validate prefab.
- [ ] **Step 3: Set up the surface in Floor1.** `manage_scene` load `Assets/Scenes/Floor1.unity`; create root `GameObject` "NavMesh" with `NavMeshSurface` + `NavMeshCollectSources2d` (Use Geometry: Physics Colliders); add `NavigationModifier` (Walkable, no override) to the floor's ground tilemap object(s) and (Override Area: Not Walkable) to the walls tilemap/collider objects; add the world-bounds modifier object covering the floor. Click **Rotate Surface to XY**.
- [ ] **Step 4: Dummy agent + bake.** Create "NavMeshProbe" with `NavMeshAgent` in the scene → Bake the surface → confirm blue NavMesh gizmo covers walkable floor and carves walls (`scene_view_frame` + `find_gameobjects` sanity). Delete the probe after bake.
- [ ] **Step 5: Path gate — guards route around walls.** `execute_code`: for each of the 4 guards, `agent.CalculatePath(target, ...)` to every one of its waypoints, the Safe, the Exit, and all 11 partition centers → every path `NavMeshPathStatus.PathComplete`. A straight-line-through-walls path is NOT acceptable — sanity-check one long route by asserting the path corner count > 2 (it must detour).
- [ ] **Step 6: Door policy.** If any guard→waypoint path is `PathPartial`, the blocker is a door: modify `Door.cs` → add `public void OpenForGuard()` (same body as `Interact` minus the thief parameter, `isLocked` still refuses) and in `Door.OnTriggerEnter2D` auto-call it for `CompareTag("Guard")`. Doorways stay walkable in the bake. Locked doors: add `NavigationModifier` (Not Walkable) so paths route around them. Re-run Step 5 until all `PathComplete`.
- [ ] **Step 7: Play-mode gate (partition triggers + patrol).** Enter Play mode via `manage_editor`; `execute_code`: teleport-free — let guards patrol 30 s, sample `PartitionController.GuardCount` for partitions on the patrol route — it must change as guards enter/leave (Review Focus #1: if it never changes, enable `Physics2D.autoSyncTransforms` in Project Settings and re-test). Also assert every guard's `remainingDistance` decreases toward successive waypoints. Exit Play mode. `read_console` → zero errors.
- [ ] **Step 8: Commit.** `git add -A && git commit -m "feat(ai): guards navigate via NavMeshPlus on Floor1"`.

## Task 2: NavMesh rollout to Floors 2–5 (~quarter day)

**Files:** Modify `Assets/Scenes/Floor2.unity` … `Floor5.unity`.

- [ ] **Step 1:** Per floor: load scene → create the same "NavMesh" object (copy the configured one from Floor1 via duplicate/move or re-add components) → confirm ground/walls modifiers → dummy agent → bake → delete probe → save. Scripted repetition via `batch_execute` is encouraged.
- [ ] **Step 2:** Path gate per floor: repeat Task 1 Step 5 for all guards × (waypoints ∪ safe ∪ exit ∪ partition centers) → all `PathComplete`. Fix blockers found (same door policy as Task 1 Step 6).
- [ ] **Step 3:** One Play-mode sweep of all five floors (load floor → play 15 s → next) with `read_console` clean after each.
- [ ] **Step 4: Commit.** `feat(ai): navmesh baked on floors 2-5`.

## Task 3: Alarm response, nearest-first, sweep, auto-reset (~half day)

**Files:**
- Modify: `Assets/Scripts/Guards/GuardAI.cs`, `Assets/Scripts/Managers/AlarmManager.cs`

**Interfaces:**
- `AlarmManager` produces: `public IReadOnlyList<Vector2> ActiveAlarmPositions` (alarms raised in the last 5 s); `public void NotifyGuardSearchComplete(GuardAI guard)` — when all guards that were dispatched have notified (plus a 15 s watchdog coroutine), set state `Idle` and invoke `OnAlarmChanged`.
- `GuardAI` consumes: on `RespondToAlarm(pos, dur)` → target = nearest entry in `ActiveAlarmPositions` (spec: nearest-first); arrival no longer ends the search — the search duration is spent sweeping 2–3 sample points within 3.5 units of the alarm (random angles, validated with `NavMesh.SamplePosition`), then `Returning`. On finishing, call `AlarmManager.Instance.NotifyGuardSearchComplete(this)`.

- [ ] **Step 1: `AlarmManager` changes** per Interfaces. `RaiseAlarm` appends to `ActiveAlarmPositions` (trim > 5 s old) before dispatching guards. Add reset of the list in `ResetAlarm` and on auto-reset. Bug B3 dies here.
- [ ] **Step 2: `GuardAI.AlarmResponseBehavior` rewrite** per Interfaces. Remove the velocity-threshold timer entirely (bug B2): "stuck" is now impossible by construction, but keep a watchdog — if `agent.pathStatus == PathInvalid` re-path via `NavMesh.SamplePosition`; if still invalid after 2 tries, treat as arrived.
- [ ] **Step 3:** `Investigate()` (mole order) switches to `DriveTo` arrival + `HasArrived` (should already be true post-Task 1 — verify, and that `OrderInvestigate` still routes across rooms).
- [ ] **Step 4: Separation.** Guards get per-instance `avoidancePriority` (assign 10, 20, 30, 40 on the four instances per floor via `manage_components`) and `NavMeshAgent.radius 0.4`. Gate: during an alarm, sample all guard positions once per second for 10 s via `execute_code` — minimum pairwise distance must exceed 0.6 at least 90 % of samples (no pile-up, bug B4).
- [ ] **Step 5: Alarm play-mode gate.** Per floor: trigger a laser (teleport the Thief onto a `LaserTrap` via `execute_code` or call `AlarmManager.RaiseAlarm(trapPos)` directly) → every guard arrives within ~2 s of path-distance, sweeps, returns to patrol; `AlarmManager.CurrentState` returns to `Idle` after the last guard completes (assert via `execute_code` poll).
- [ ] **Step 6: Restart-cycle gate (Review Focus #4).** While alarm is `Active`, force a floor restart (`GameManager.OnThiefCaught()`) → after reload assert: `AlarmManager.CurrentState == Idle`, `ActiveAlarmPositions` empty, guards patrolling. `read_console` zero errors.
- [ ] **Step 7: Commit.** `feat(ai): alarm nearest-first sweep + auto reset (fixes B2,B3,B4)`.

## Task 4: Chase tracking + detection hygiene (~2 h)

**Files:** Modify `Assets/Scripts/Guards/GuardAI.cs`.

- [ ] **Step 1: `ChaseThiefBehavior` re-target.** While the thief is in the vision cone with LOS (reuse `CheckForThief`'s raycast as a `bool CanSeeThief(out Vector2 lkp)` helper), re-path to the thief's live position every 0.25 s; when sight is lost, drive to the last-known position then hand back to `AlarmResponse`-style sweep (reuse Task 3's sweep helper). Bug B5 dead.
- [ ] **Step 2: NonAlloc.** Replace `Physics2D.OverlapCircleAll` with a reused `Collider2D[8]` buffer + `OverlapCircleNonAlloc` (bug B8).
- [ ] **Step 3: Play gate.** Enter the 2 s catch window (let a guard see the Thief): assert via `execute_code` that the chasing guard's destination tracks the Thief's transform within 0.5 s, and that on moving the Thief out of sight the guard continues to the LKP. Thief-caught → knockout-window → restart flow still resolves (no console errors).
- [ ] **Step 4: Commit.** `feat(ai): chase tracking + nonalloc detection (fixes B5,B8)`.

## Task 5: D2 suspicion meter (~half day, TDD)

**Files:**
- Create: `Assets/Scripts/Guards/SuspicionMeter.cs`, `Assets/Editor/SuspicionMeterTests.cs`
- Modify: `Assets/Scripts/Guards/GuardAI.cs`

**Interfaces:**
- `SuspicionMeter` (namespace `TheMole.Guards`, no MonoBehaviour — plain class): `public SuspicionMeter(float fillTime, float decayRate)`; `public float Value { get; }` (0..1); `public void Tick(float deltaTime, bool thiefVisible)`; `public bool IsFull => Value >= 1f`; `public bool CrossedInvestigateThreshold { get; }` (edge-triggered, true once per crossing at `Value >= InvestigateThreshold`); `public const float InvestigateThreshold = 0.5f`; `public void Reset()`.
- `GuardAI` consumes: `[SerializeField] float suspicionFillTime = 1.2f; [SerializeField] float suspicionDecayRate = 0.5f;` `FixedUpdate`: `Tick(Time.fixedDeltaTime, CanSeeThief(out Vector2 lkp))`; at `IsFull` → existing `OnThiefDetected(thief)` (unchanged catch flow); on `CrossedInvestigateThreshold` → `OrderInvestigate(lkp)` once per fill (guards now genuinely react to glimpses). FOV cone color lerps yellow→orange by `Value`, red at full (replaces the current 3-state `SetFovColour` calls; keep the method, drive it with `Color.Lerp`).

- [ ] **Step 1: Write failing EditMode tests** in `SuspicionMeterTests.cs` (namespace `TheMole.Editor`, `UnityEngine.TestTools`): `Tick_WithVisibleThief_FillsAtFillTime` (fillTime 1.2 → 60 ticks of 0.02 with visible=true → `Value ≈ 1`), `Tick_WithoutThief_Decays` (fill to 0.5 then invisible ticks → `Value` decreases by `decayRate*dt`), `IsFull_TriggersCatchExactlyOnce`, `CrossedInvestigateThreshold_FiresOncePerCrossing` (crosses at 0.5, resets, crosses again), `Reset_ReturnsToZero`.
- [ ] **Step 2: Run tests → fail.** `tools.unityMCP.run_tests` mode `EditMode`, `test_names: ["TheMole.Editor.SuspicionMeterTests"]` → `get_test_job` → expect FAIL (type not defined).
- [ ] **Step 3: Implement `SuspicionMeter`** (accumulator with clamp, edge flag for the threshold).
- [ ] **Step 4: Run tests → pass.** Same command → all PASS, zero failures.
- [ ] **Step 5: Wire into `GuardAI`** per Interfaces. Remove the instant-catch path from `CheckForThief` (detection now only fills the meter; catch happens at `IsFull`).
- [ ] **Step 6: Play gate.** Stand the Thief in a guard's cone without moving: caught after ≈ `suspicionFillTime`; step out at ~60 % fill: meter decays, guard investigates the LKP, no catch; FOV cone tint visibly follows the fill. Both-roles flow unchanged; `read_console` clean.
- [ ] **Step 7: Restart-cycle gate (Review Focus #4).** Catch the thief mid-fill → floor restarts → assert every guard's meter is 0 (fresh components) and alarm state is Idle.
- [ ] **Step 8: Commit.** `feat(ai): D2 suspicion meter with editmode tests`.

## Task 6: Raycast FOV vision meshes (~half day)

**Files:**
- Create: `Assets/Scripts/Miscellaneous/FovMeshRenderer.cs`
- Modify: `Assets/Prefabs/Guard.prefab` (child `FOVCone`: swap `SpriteRenderer` for `MeshFilter`+`MeshRenderer`), `Assets/Scripts/Miscellaneous/CameraInRoom.cs`, `Assets/Prefabs/CameraRoom.prefab`

**Interfaces:**
- `FovMeshRenderer` (namespace `TheMole.Miscellaneous`): `[SerializeField] float range; [SerializeField] float angle; [SerializeField] int segments = 24; [SerializeField] LayerMask walls;` `public void BuildFor(Vector2 origin, Vector2 facing)` — reuses one `Mesh`, casts `segments` rays across the cone clipped by `walls`, writes triangle fan vertices; `public void SetColour(Color c)`; `public bool IsVisible` gates rendering (disabled when camera disabled / guard knocked out). Rebuild at ≤ 20 Hz (accumulate time), not every frame.
- `GuardAI` calls `BuildFor(transform.position, transform.up)` each rebuild and `SetColour` with the suspicion lerp; `CameraInRoom` calls the same with its own sweep angle (its detection logic is unchanged — this is visual honesty, bug B7).

- [ ] **Step 1: Create the component** per Interfaces (vertex buffer reused; zero per-frame allocation).
- [ ] **Step 2: Guard prefab** — `FOVCone` child gets `MeshFilter`+`MeshRenderer` (assign a default material using URP `Universal Render Pipeline/2D/Sprite-Lit-Default` or `Sprites/Default`), `FovMeshRenderer`; `GuardAI` FOV child lookup stays by name. Update `CameraRoom.prefab` the same way for its cone child; `CameraInRoom.cs` wiring.
- [ ] **Step 3: Play gate.** In a floor with a long wall: assert (a) guard `FOVCone` mesh vertex count reflects wall clipping (cast positions chosen near a corner — via `execute_code` read the mesh), (b) cameras' cones clip at walls, (c) a guard facing a wall shows a short stub cone, not a through-wall triangle. Have the human partner eyeball one screenshot if handy; `read_console` clean.
- [ ] **Step 4: Commit.** `feat(vision): raycast fov meshes for guards and cameras (fixes B7)`.

## Task 7: Kenney art acquisition + Floor 1 re-skin (approval gate) (~1 day)

**Skills:** `craft-game-floors` references: read `references/art-direction.md` first (art bible before touching materials), then `references/scene-lighting.md` only where 2D guidance exists (name the 2D gap per the skill). Use `manage-sprite-atlas` if sprite counts explode.

**Files:** Create `Assets/Art/Kenney/<Pack>/…`, `Documentation/CREDITS.md`. Modify Floor 1 tilemaps/prefabs.

- [ ] **Step 1: Acquire the packs** (all CC0, from kenney.nl — verify each download contains a License.txt): `RPG Urban Pack` (interior/city tiles — <https://kenney.nl/assets/rpg-urban-pack>), `Topdown Shooter` (top-down characters — search kenney.nl if the slug differs), `RPG Audio` + `UI Audio` + `Impact Sounds` (audio). Import into `Assets/Art/Kenney/<Pack Name>/`. The `UI Pack` is already at `Assets/UI`.
- [ ] **Step 2: Coverage check BEFORE any swap.** List the tile roles the floors actually use (read Floor 1's tilemap palette: ground, wall, door, desk/props) and the prop prefabs (`Door`, `Safe`, `Exit`, `LaserTrap`, `CameraRoom`). If Kenney's interior coverage can't match a role acceptably, **keep the existing "TIlesThief 1" interior tiles for floors** and use Kenney for characters, props, UI, and audio instead — one style rule, no mixing within a role. Record the decision in CREDITS.md and tell your human partner which path was taken.
- [ ] **Step 3: Art bible.** Write the 3-line bible (style statement + fixed palette from the chosen tiles) at the top of CREDITS.md; every later visual choice cites it.
- [ ] **Step 4: Reference-safety gate (Review Focus #5).** After import, load each of the 5 floors + MoleScene once via `manage_scene` → `read_console` → zero "missing sprite/reference" errors. Only then touch scene content.
- [ ] **Step 5: Re-skin Floor 1.** Remap tilemap palette to new tiles (tile asset swap via `manage_asset`), replace prop sprites on prefabs (`Door`, `Safe`, `Exit`, `LaserTrap`, `CameraRoom`), set guard/thief/mole sprites (characters come to life in Task 8 — static sprites acceptable here), align URP 2D lights with the new palette. Save.
- [ ] **Step 6: Approval gate — stop and show your human partner** screenshots of Floor 1 (MenuBuilding scene view + Floor1 gameplay capture via `execute_code` `ScreenCapture.CaptureScreenshot` into `Temp/` and share paths). **Do not convert Floors 2–5 until approved.**
- [ ] **Step 7: Commit (Floor 1 only).** `feat(art): floor1 re-skinned with kenney pack`.

## Task 8: Floors 2–5 conversion + characters + animation (~half day + approval)

**Files:** Modify Floors 2–5 scenes, `Thief.prefab`/`ThiefRoot.prefab`, `Guard.prefab`.

- [ ] **Step 1: Convert Floors 2–5** with the approved mapping (scripted tile remap via `batch_execute`; same prop prefab swaps — prefab changes propagate automatically; only tilemaps need per-floor work). Reference-safety gate after each floor (Task 7 Step 4).
- [ ] **Step 2: Character animation.** From the chosen character pack: 4-direction walk sprites for Thief and Guard. If the pack has no walk cycle, acceptable fallback: 4-direction static + 2-frame idle bob flipbook. Implement as `Animator` with a `Speed` float parameter (via `manage_animation`) or a minimal `SpriteFlipbook` script; drive from `_agent.velocity`/input magnitude. Knocked-out guard gets a "zzz" sprite state (replaces `guard.enabled = false` visuals only — keep the disable).
- [ ] **Step 3: Play gate.** All five floors: walk a full patrol route with the Thief; assert animators transition (read `Animator.GetFloat("Speed")` via `execute_code`), guards animate while pathing, no console errors.
- [ ] **Step 4: Commit.** `feat(art): floors 2-5 + animated characters`.

## Task 9: UI shell — menus, pause, settings, HUD, tutorial (~1 day)

**Skills:** `craft-game-floors` → `references/game-shell.md`, `references/game-audio.md` (mixer handshake), and the `create-ui` skill (uGUI — the project's existing framework). Import TMP Essentials if any new TMP text errors appear (failure table in game-shell.md).

**Files:**
- Create: `Assets/Scripts/UI/PauseMenu.cs`, `FloorIntroCard.cs`, `TutorialHints.cs`
- Modify: `MainMenuUIManager.cs`, `TrustDisplay.cs`, `AlarmIndicator.cs`, `SettingsManager.cs`, `AudioManager.cs`, `MenuBuilding.unity`, `Floor1–5.unity` (HUD + intro card), `GameComplete.unity`

**Interfaces:**
- `AudioManager` produces: an `AudioMixer` asset (`Assets/Audio/GameMixer.mixer`) with groups `Music`/`SFX`, exposed params `MusicVol`/`SFXVol` (standard handshake); all music sources → Music, all SFX → SFX; alarm trigger ducks Music to −8 dB for the search duration (snapshot or `SetFloat` lerp).
- `PauseMenu`: `Esc` toggles; `Time.timeScale = 0/1`; buttons Resume / Restart Floor / Main Menu / Quit; disables gameplay `GraphicRaycaster`s except its own (reuse the pattern in `GameManager.DisableSceneGraphicRaycastersExcept`).
- `FloorIntroCard`: `[SerializeField] string floorTitle, floorFlavor` — full-screen panel fading out over 2.5 s on floor load (does not block input after fade).
- `TrustDisplay`: bar `Image.fillAmount = CurrentTrust / 100`, color lerps green→amber→red with loss (label kept as tooltip only).
- `AlarmIndicator`: banner state (Active shows pulsing red + "search" countdown read from AlarmManager) — keep the `OnAlarmChanged` subscription.
- `TutorialHints` (Floor 1 only): one-line contextual hints (WASD, Shift sprint, Tab switch, E interact, Space knockout-when-dark) each shown once until used, then fades; stored in `PlayerPrefs` per floor session only (no persistence).

- [ ] **Step 1: Mixer handshake.** Create the mixer, groups, exposed params; rewire `AudioManager` sources (use the `route-audio-to-mixer-groups` skill workflow); settings sliders (Master via group attenuation, Music, SFX) in `SettingsManager` panel using Kenney UI Pack slider sprites.
- [ ] **Step 2: Menus.** Restyle `MenuBuilding.unity` main menu with Kenney UI Pack 9-slice panels + a captured gameplay screenshot as backdrop; add PauseMenu (all five floors + MoleScene); GameComplete restyle.
- [ ] **Step 3: HUD + intro cards + tutorial hints** per Interfaces.
- [ ] **Step 4: Play gate.** Full menu → floor 1 → pause/resume → settings sliders change live mixer values (assert via `execute_code` reading the mixer float) → intro card shows/fades → hints appear once → trust bar reflects a mole action (call `TrustManager.ApplyMoleActionCost(true)` via eval, watch fillAmount). `read_console` zero errors.
- [ ] **Step 5: Commit.** `feat(ui): shell, hud, pause, settings, tutorial`.

## Task 10: Juice & audio pass (~half day)

**Skills:** `craft-game-floors` → `references/game-feel.md`, `references/vfx.md` (2D sections), `references/game-audio.md`.

**Files:**
- Create: `Assets/Scripts/Miscellaneous/AlarmFeedback.cs`, `FootstepAudio.cs`
- Modify: `Assets/Scripts/Managers/GameManager.cs` (safe-open event), scenes for particle/VFX wiring

- [ ] **Step 1: Alarm moment.** `AlarmFeedback` subscribes to `AlarmManager.OnAlarmChanged`: red vignette pulse (UI overlay image alpha curve), 0.2 s camera shake (coroutine on the active `Camera` — Cinemachine impulse if cheap, else transform noise), music duck from Task 9, light flicker on the alarm room's partition light.
- [ ] **Step 2: Moments.** Safe-open → heist sting + sparkle particles + `GameManager` event highlights the Exit (glow sprite + HUD nudge "Get out"); knockout → puff + zzz; suspicion full → "!" pop above the guard (small world-space TMP or sprite, tied to `IsFull`).
- [ ] **Step 3: Footsteps.** `FootstepAudio` on Thief + Guard: loops a Kenney step clip, rate ∝ speed, guard steps audible slightly outside the vision cone (stealth information).
- [ ] **Step 4: Play gate.** Trigger alarm, safe, knockout, sprint/walk — each moment produces its feedback (assert via `execute_code`: particle system `isPlaying`, audio source `isPlaying`, vignette alpha curve); `read_console` clean.
- [ ] **Step 5: Commit.** `feat(feel): alarm, safe, knockout feedback + footsteps`.

## Task 11: Stream D — difficulty curve, tuning, mole polish (~1 day)

**Files:** Modify `Floor1–5.unity` (guard instances, camera fields, malfunction flags, suspicion tuning), `MoleScene.unity` polish.

- [ ] **Step 1: Guard counts per spec** (L1:2 → L5:6 — add/duplicate `Guard.prefab` instances with patrol waypoint arrays covering their rooms; Floor 1 loses 2, Floor 2 loses 1, Floor 4 gains 1, Floor 5 gains 2 vs today's 4-everywhere). Assign unique `avoidancePriority` per instance. Re-run the Task 1 Step 5 path gate per floor after edits.
- [ ] **Step 2: Rising pressure.** Per floor: camera sweep speed × (1 + 0.15·(n−1)), malfunctioning-device count L1:1 → L5:5, `suspicionFillTime` L1:1.6 s → L5:1.0 s (existing inspector fields — no new systems).
- [ ] **Step 3: Playtest & tune.** Full run of each floor both roles; target 3–6 min per floor, each completable but tense; note and fix any spot where D2 removed pressure (add camera/laser, move waypoint).
- [ ] **Step 4: Mole-side polish.** Room-switch transition smoothing, action-panel button disabled state while a duration is active, camera-feed framing check.
- [ ] **Step 5: Gate.** All five floors beaten in one session, zero console errors, tuning notes closed (record final values in a table appended to CREDITS.md).
- [ ] **Step 6: Commit.** `feat(content): difficulty curve + tuning per spec`.

## Task 12: Release — scorecard, QA, build, docs (~1 day)

**Skills:** `craft-game-floors` → `references/visual-scorecard.md` (the done gate).

- [ ] **Step 1: Visual scorecard.** Score all six axes; fix anything < 3 before proceeding.
- [ ] **Step 2: CREDITS.md + README + itch copy.** Every pack's license block verbatim (Kenney CC0, NavMeshPlus MIT, existing audio credits); README screenshots replaced with new captures (same table format); `Documentation/itchiosubmission.md` feature list updated.
- [ ] **Step 3: Windows build.** `manage_build` action `build`, target `windows64`, scenes = MenuBuilding, Floor1–5, MoleScene, GameComplete (confirm with `manage_scene` action `get_build_settings` first). Verify artifact exists and launches; play 10 min of the exe.
- [ ] **Step 4: Full playthrough QA on the build** (not the editor): all five floors, both roles, one deliberate thief-catch and one trust-collapse game over, one knockout escape — all resolve correctly; zero console errors in the editor across the session.
- [ ] **Step 5: Release hygiene.** Delete now-unused placeholder art only after QA passes (Task 7 rule); `read_console` final zero; tag `v1.1-postjam`; final commit `chore(release): v1.1-postjam`.

---

## Schedule & cut order

| Day | Tasks | Gate |
|---|---|---|
| 0 | Task 0 | Clean branch, packages verified |
| 1 | Tasks 1 + 2 | PathComplete everywhere, partitions still fire |
| 2 | Tasks 3 + 4 | Alarm sweep verified on every floor |
| 3 | Tasks 5 + 6 | Suspicion tests green, cone honest |
| 4 | Tasks 7 + 8 | **Human approval gate after Floor 1** |
| 5 | Task 9 | Shell + HUD + mixer verified |
| 6 | Task 10 + 11 | Scorecard ≥ 3/6 axes, floors tuned |
| 7 | Task 12 | Build artifact plays clean |

If time runs short, cut in this order (never cut Tasks 1–6 or 12): Task 10 moments (keep alarm feedback only) → Floor 5 prop richness → tutorial hints → mole polish. Never ship without the Task 12 build proof.

## Blockers / prerequisites for the human partner

1. **Kenney pack downloads in Task 7 need internet access** (kenney.nl direct downloads, no account). Everything else works offline.
2. **Task 7 Step 6 is a human approval gate** — the partner must look at Floor 1 screenshots before Floors 2–5 convert.
3. Stream D (Task 11) was left blank in the decision checklist — included per recommendation; veto now if unwanted.
4. No API keys, no purchases, no package installs beyond what's already in the manifest are required.
