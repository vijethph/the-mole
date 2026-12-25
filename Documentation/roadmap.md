# Development Roadmap for "The Mole" Stealth Game (Unity)

> **Post-jam upgrade (2026-12-25, branch `feat/postjam-upgrade`):** Guard AI moved to
> NavMeshPlus pathfinding with suspicion-meter detection, alarm nearest-first sweep +
> auto-reset, and raycast FOV meshes (`Assets/Scripts/Guards/`, `FovMeshRenderer.cs`).
> Pause menu, floor intro cards, tutorial hints (Floor 1), and per-floor tuning added.
> See `Documentation/implementation-plan.md` (tasks + rulings) and
> `.superpowers/sdd/implementation-plan/progress.md` (ledger). The status table below
> describes the jam-era plan; several "pending" items (partitions, Floors 2–5) were in
> fact completed during the jam and are superseded by this note.

## Overview

This document translates the provided "The Mole" game specification into a practical, step‑by‑step development roadmap for a 7‑day jam‑style implementation in Unity 2022.3.62f3. The tasks are organized along the requested axes: thief movement and actions, camera scheme, rooms and prefabs, traps and trust factor, mole actions, guards and AI, level design, and audio.[^1]

The roadmap assumes a 2‑person team with basic to intermediate Unity experience, using a top‑down 2D project with simple sprites and NavMesh‑based AI (or simple waypoint movement) for guards.[^2][^3][^4]

---

## Implementation Status

> Last updated: March 2026 — reflects merged PRs `a708512` (feat/thief-actions), `5a86a7d` (Mole cameras/room prefab), `51b501d` (feat/guard-actions), `4ed87bb` (cameras + character switching), plus `feat/thief-actions-2` spec-correction work and current `feat/level-design` code audit.

| Section                       | Status     | Notes                                                                                                                                                                                                                |
| ----------------------------- | ---------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Global Technical Setup        | ✅ Done    | Project, layers, tags, folders all configured                                                                                                                                                                        |
| 1. Thief Movement and Actions | ✅ Done    | All 1.1–1.12 steps implemented. KnockoutController complete (Space + partition check via `PartitionController`).                                                                                                     |
| 2. Security Cameras           | ✅ Done    | `CameraInRoom.cs` — sweep rotation, Thief detection (mole-vision only, no alarm), `DisableForDuration()` + malfunction check all implemented.                                                                        |
| 3. Rooms – Prefab and Setup   | ⚠️ Partial | `Room.prefab` + Cinemachine admin view done; `PartitionController` script complete; partition sub-objects in `Floor1.unity` scene still need manual setup.                                                           |
| 4. Traps and Trust Factor     | ⚠️ Partial | Core systems are spec-correct (`AlarmManager`, `TrustManager`, `LaserTrap`). UI indicators exist in code (`AlarmIndicator`, `TrustDisplay`) but still require confirmed scene wiring/polish.                         |
| 5. Mole Actions               | ⚠️ Partial | `Mole.cs` action methods + zero-parameter wrappers, `MoleActionPanel.cs`, `RoomsManager.GetCurrentRoom()`, and `Room` target fields are implemented; end-to-end scene button wiring/target assignment still pending. |
| 6. Guards and Their Actions   | ✅ Done    | `GuardAI.cs` — 5-state AI (Patrol/Idle/Investigate/Return/AlarmResponse), `RespondToAlarm()`, catch-does-not-raise-alarm — all spec-correct.                                                                         |
| 7. Level Design               | ⚠️ Partial | Multi-room Floor1 test guide added (Section 7.5); partition sub-object scene layout still pending; Floors 2–5 not started.                                                                                           |
| 8. Audio                      | ⚠️ Partial | `AudioManager.cs` and `Sound.cs` exist, but event-driven gameplay wiring, mixer/levels, and full SFX integration remain pending.                                                                                     |

---

## Global Technical Setup (Day 0–Early Day 1) ✅ COMPLETE

### Project creation and core settings

- Create a new Unity 2D URP or standard 2D project in version 2022.3.62f3.[^1]
- Set target platform to PC, configure default resolution and input axes (WASD + mouse, or arrow keys). Unity’s standard `Input.GetAxisRaw("Horizontal")` and `"Vertical"` mapping is sufficient for 2D top‑down movement.[^5][^2]
- Configure layers and tags:
  - Layers: `Walls`, `Player`, `Guard`, `CameraFOV`, `Interactable`, `Trap`, `LightZone`.
  - Tags: `Thief`, `Mole`, `Guard`, `Safe`, `Exit`, `Camera`, `Laser`, `LightSwitch`.

### Core folders and naming

- Create folders: `Scripts`, `Scenes`, `Prefabs`, `Art`, `Audio`, `ScriptableObjects`, `UI`, `Levels`.
- Decide on a simple pixel tileset for rooms and characters; import placeholder sprites early (or draw simple colored rectangles) for rapid iteration.[^1]

### Scene and camera basics

- Create a base scene template called `BaseFloor` with:
  - An orthographic camera positioned for full‑floor view.
  - Global lighting (2D Renderer or simple directional light) and a basic tileset floor.
- Configure orthographic size so a full floor layout fits the screen at target resolution.

---

## 1. Thief Movement and Actions ✅ COMPLETE

> **Status:** All steps 1.1–1.12 have been implemented and merged (commit `a708512`, finalized on `feat/thief-actions-2`). `KnockoutController` is now **fully complete** — it uses `PartitionController` (renamed from `RoomController`, see Section 3).

---

### 1.1 Scene and project scaffolding (do this once) ✅ DONE

#### Step 1 ✅ — Open the base scene

1. In the **Project** window, navigate to `Assets/Scenes/`.
2. Double-click `SampleScene` to open it (rename it to `Floor1` via right-click → Rename later).
3. In **Edit → Project Settings → Physics 2D**, confirm **Gravity Y = 0** (or you will set `gravityScale = 0` per-object — both are fine).

#### Step 2 ✅ — Configure Layers and Tags

1. Open **Edit → Project Settings → Tags and Layers**.
2. Under **Tags**, add: `Thief`, `Guard`, `Safe`, `Exit`, `Camera`, `Laser`, `LightSwitch`.
3. Under **Layers** (User Layer 6 onwards), add: `Walls`, `Player`, `Guard`, `CameraFOV`, `Interactable`, `Trap`, `LightZone`.
4. Click **Save** — these names are referenced by all scripts below.

#### Step 3 ✅ — Create the folder structure

In the **Project** window, right-click `Assets` → **Create → Folder** to make:

```
Assets/
├── Scripts/
│   ├── Player/
│   ├── Managers/
│   ├── Interactables/
│   └── Interfaces/
├── Prefabs/
├── Art/
├── Audio/
├── ScriptableObjects/
└── UI/
```

#### Step 4 ✅ — Set up the main camera

1. Select **Main Camera** in the Hierarchy.
2. In the Inspector, set **Projection = Orthographic** and **Size = 10** (adjust later to fit floor layout).
3. Set **Position = (0, 0, -10)** so it looks down the Z axis onto the 2D floor.
4. Set the camera background to a solid dark color (e.g., `#1A1A2E`) for contrast.

---

### 1.2 Thief GameObject setup (Inspector work) ✅ DONE

#### Step 5 ✅ — Create the Thief GameObject

1. In the Hierarchy, right-click → **2D Object → Sprites → Square** → rename the new GameObject `Thief`.
   - This creates a GameObject with a `SpriteRenderer` already assigned to a white square sprite.
   - _(The submenu offers: Square, Triangle, Circle, Capsule, Isometric Diamond, Hexagon Flat-Top, Hexagon Pointed-Top. Use **Square** as the Thief body — it maps naturally to a `CapsuleCollider2D` and is easy to distinguish from circular enemies.)_
2. In the Inspector, set its **Tag** to `Thief` and its **Layer** to `Player`.
3. The `SpriteRenderer` already has the white square sprite assigned. You can tint it a distinct color (e.g., blue) by setting **SpriteRenderer → Color** in the Inspector for easy identification during playtesting.

#### Step 6 ✅ — Add and configure Rigidbody2D

1. With `Thief` selected, click **Add Component → Physics 2D → Rigidbody 2D**.
2. Set the following in the Inspector:
   - **Body Type**: `Dynamic`
   - **Gravity Scale**: `0` ← critical for top-down; prevents the thief from falling
   - **Constraints → Freeze Rotation Z**: ✅ checked ← prevents physics from rotating the sprite
   - **Collision Detection**: `Continuous` ← prevents tunnelling through thin walls
3. Leave **Linear Drag** at `0` — the script zeroes velocity directly when no input is given.

#### Step 7 ✅ — Add a Collider

1. Click **Add Component → Physics 2D → Capsule Collider 2D**.
2. Set **Direction = Vertical** and resize the capsule to fit the sprite (roughly `0.8 × 1` units).
3. _(Optional)_ Create a **Physics Material 2D** (right-click in Project → **Create → 2D → Physics Material 2D**), set `Friction = 0` and `Bounciness = 0`, then assign it to the collider's **Material** field — prevents sticking to walls.

---

### 1.3 ThiefController script ✅ DONE

#### Step 8 ✅ — Create the script

1. In the **Project** window, right-click `Assets/Scripts/Player/` → **Create → C# Script** → name it `ThiefController`.
2. Double-click to open in your IDE, then replace the entire contents with:

```csharp
// ThiefController.cs
// Handles top-down movement (walk + sprint) and enables/disables player input.
// Attach to the Thief GameObject alongside a Rigidbody2D.

using UnityEngine;

namespace TheMole.Player
{
    public class ThiefController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float sprintMultiplier = 1.5f;

        private Rigidbody2D _rb;
        private Vector2 _inputDirection;

        /// <summary>True when the Thief has non-zero input this frame.</summary>
        public bool IsMoving => _inputDirection != Vector2.zero;

        private void Start()
        {
            _rb = GetComponent<Rigidbody2D>();
        }

        private void Update()
        {
            // Read raw input every frame (Update) so no keypress is ever missed.
            // GetAxisRaw gives exactly -1, 0, or +1 — no smoothing — for crisp top-down feel.
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            _inputDirection = new Vector2(h, v).normalized; // normalized prevents faster diagonal movement
        }

        private void FixedUpdate()
        {
            // Apply velocity in FixedUpdate for consistent, frame-rate-independent physics.
            float speed = Input.GetKey(KeyCode.LeftShift) ? moveSpeed * sprintMultiplier : moveSpeed;
            _rb.velocity = _inputDirection * speed;
        }

        /// <summary>
        /// Stops all movement and freezes input.
        /// Called by PlayerControlManager when switching to the Mole.
        /// </summary>
        public void SetInputEnabled(bool enabled)
        {
            if (!enabled)
            {
                _inputDirection = Vector2.zero;
                _rb.velocity = Vector2.zero;
            }

            this.enabled = enabled;
        }
    }
}
```

#### Step 9 ✅ — Attach the script

1. Drag `ThiefController.cs` from the Project window onto the `Thief` GameObject in the Hierarchy.
2. In the Inspector, set **Move Speed = 5** and **Sprint Multiplier = 1.5** (tune during playtest).

#### ✅ Test checkpoint 1.3

- Press **Play (Ctrl+P)**.
- Move the Thief with **WASD** — it should glide in all 8 directions at equal speed.
- Hold **Left Shift** — movement should visibly speed up by ~1.5×.
- Create a temporary obstacle: right-click Hierarchy → **2D Object → Sprites → Square**, rename it `TestWall`, then in the Inspector click **Add Component → Physics 2D → Box Collider 2D** (leave Is Trigger unchecked). Walk into it — the Thief must stop without sliding or tunnelling.
- Press **Play** again to stop.

---

### 1.4 IInteractable interface ✅ DONE

#### Step 10 ✅ — Create the interface file

1. Right-click `Assets/Scripts/Interfaces/` → **Create → C# Script** → name it `IInteractable`.
2. Replace its full contents with:

```csharp
// IInteractable.cs
// Contract implemented by any world object the Thief can interact with
// (doors, safe, switches, etc.).

using TheMole.Player;

namespace TheMole.Interfaces
{
    public interface IInteractable
    {
        /// <summary>Called when the Thief presses the interact key while in range.</summary>
        void Interact(ThiefController thief);

        /// <summary>Returns the hint text shown on the HUD (e.g., "Open Door", "Crack Safe").</summary>
        string GetInteractionPrompt();
    }
}
```

---

### 1.5 InteractionController script ✅ DONE

#### Step 11 ✅ — Create the script

1. Create `Assets/Scripts/Player/InteractionController.cs`:

```csharp
// InteractionController.cs
// Each frame, scans nearby Collider2Ds on the Interactable layer for an IInteractable.
// On E key press, forwards the call to the closest one found.

using TheMole.Interfaces;
using UnityEngine;

namespace TheMole.Player
{
    public class InteractionController : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private float interactionRadius = 1.5f;
        [SerializeField] private LayerMask interactableLayer;

        [Header("UI")]
        [SerializeField] private UnityEngine.UI.Text promptLabel; // replace with TMP_Text if using TextMeshPro

        private IInteractable _currentTarget;
        private ThiefController _thief;

        private void Start()
        {
            _thief = GetComponent<ThiefController>();
        }

        private void Update()
        {
            ScanForInteractables();
            UpdatePromptLabel();

            if (Input.GetKeyDown(KeyCode.E) && _currentTarget is not null)
            {
                _currentTarget.Interact(_thief);
            }
        }

        private void ScanForInteractables()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(
                transform.position, interactionRadius, interactableLayer);

            _currentTarget = null;
            float closestDist = float.MaxValue;

            foreach (Collider2D hit in hits)
            {
                IInteractable interactable = hit.GetComponent<IInteractable>();
                if (interactable is null) continue;

                float dist = Vector2.Distance(transform.position, hit.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    _currentTarget = interactable;
                }
            }
        }

        private void UpdatePromptLabel()
        {
            if (promptLabel is null) return;
            promptLabel.text = _currentTarget is not null ? _currentTarget.GetInteractionPrompt() : string.Empty;
        }

        /// <summary>Returns the prompt string for external HUD consumers.</summary>
        public string GetCurrentPrompt() =>
            _currentTarget is not null ? _currentTarget.GetInteractionPrompt() : string.Empty;

        private void OnDrawGizmosSelected()
        {
            // Visualizes the interaction radius in the Scene view — Editor only
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
```

#### Step 12 ✅ — Configure InteractionController in Unity

1. Drag `InteractionController.cs` onto the `Thief` GameObject.
2. In the Inspector:
   - **Interaction Radius**: `1.5`
   - **Interactable Layer**: click the mask dropdown → select `Interactable` (the layer from Step 2)
   - **Prompt Label**: leave empty for now; wire up in Step 26 when you add UI.

---

### 1.6 Door interactable ✅ DONE

#### Step 13 ✅ — Create the Door prefab

1. In the Hierarchy, right-click → **2D Object → Sprites → Square** → rename it `Door`.
   - Use **Square** — a flat rectangle scaled to look like a door panel is the clearest visual.
2. In the Inspector, scale the Transform to make it look like a door (e.g., `X=0.3, Y=1.5`).
3. Set its **Layer** to `Interactable`.
4. Click **Add Component → Physics 2D → Box Collider 2D** — this is the _physics blocker_ (leave **Is Trigger = ❌ unchecked**).
5. Click **Add Component → Physics 2D → Box Collider 2D** a second time, then check **Is Trigger = ✅** and resize it slightly larger than the first (e.g., set **Size** to `0.7 × 2.0`) — this is the _interaction detection zone_ that `InteractionController` detects with `OverlapCircleAll`.
   - _(Unity allows multiple colliders of the same type on one GameObject. The trigger one is detected by `OverlapCircleAll`; the non-trigger one physically blocks movement.)_

#### Step 14 ✅ — Create the Door script

1. Create `Assets/Scripts/Interactables/Door.cs`:

```csharp
// Door.cs
// Toggles open/closed state when the Thief interacts with it.
// The physics collider is disabled when open so the Thief can pass through.
// Locked doors do not respond to interaction; unlocking is a future mole action.

using TheMole.Interfaces;
using TheMole.Player;
using UnityEngine;

namespace TheMole.Interactables
{
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool isLocked;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Sprite closedSprite;

        private BoxCollider2D _physicsCollider;   // blocks movement when door is closed
        private SpriteRenderer _spriteRenderer;
        private bool _isOpen;

        private void Awake()
        {
            // Pick the first non-trigger BoxCollider2D as the physics blocker
            foreach (BoxCollider2D col in GetComponents<BoxCollider2D>())
            {
                if (!col.isTrigger)
                {
                    _physicsCollider = col;
                    break;
                }
            }
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <inheritdoc/>
        public void Interact(ThiefController thief)
        {
            if (isLocked) return;

            _isOpen = !_isOpen;
            _physicsCollider.enabled = !_isOpen;  // disable collision when open

            if (_spriteRenderer is not null)
                _spriteRenderer.sprite = _isOpen ? openSprite : closedSprite;
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt() =>
            isLocked ? "Locked" : (_isOpen ? "Close Door" : "Open Door");
    }
}
```

#### Step 15 ✅ — Wire up the Door in Unity

1. Drag `Door.cs` onto the `Door` GameObject.
2. In the Inspector:
   - **Is Locked**: leave unchecked for now.
   - **Open Sprite / Closed Sprite**: assign two placeholder sprites (a transparent square for open, filled rectangle for closed). Can stay empty initially.
3. Drag the `Door` GameObject into `Assets/Prefabs/` to save it as a **Door prefab**.

#### ✅ Test checkpoint 1.6

- Place the Door prefab near the Thief start position.
- Press **Play** → walk to the door → press **E** → the door opens and the Thief passes through.
- Walk away, press **E** again → door closes and blocks movement.

---

### 1.7 GameManager stub (minimum for Thief systems) ✅ DONE

#### Step 16 ✅ — Create the GameManager script

1. Create `Assets/Scripts/Managers/GameManager.cs`:

```csharp
// GameManager.cs
// Central coordinator for win/lose/restart flows.
// Singleton — one instance per floor scene. Other systems hook into this via Instance.
// Safe, Exit, guards, cameras, and TrustManager all call methods here.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheMole.Managers
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        private bool _safeOpened;

        private void Awake()
        {
            if (Instance is null)
                Instance = this;
            else
                Destroy(gameObject);
        }

        /// <summary>Called by Safe when the Thief successfully opens it.</summary>
        public void OnSafeOpened()
        {
            _safeOpened = true;
            Debug.Log("[GameManager] Safe opened! Find the exit.");
            // TODO: play safe-open SFX, show HUD indicator
        }

        /// <summary>Called by the Exit trigger when the Thief reaches it.</summary>
        public void OnExitReached()
        {
            if (!_safeOpened)
            {
                Debug.Log("[GameManager] Cannot exit — safe not yet opened.");
                return;
            }

            Debug.Log("[GameManager] Floor complete!");
            // TODO: load next floor scene or show level-complete screen
        }

        /// <summary>Called when a guard or camera detects the Thief.</summary>
        public void OnThiefCaught()
        {
            Debug.Log("[GameManager] Thief caught! Restarting floor.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Called when Trust reaches zero — instant game over.</summary>
        public void TriggerMoleRaid()
        {
            Debug.Log("[GameManager] Mole caught — GAME OVER.");
            // TODO: show game-over screen
            SceneManager.LoadScene(0);
        }

        /// <summary>Called when a mole command targets a malfunctioning device.</summary>
        public void OnMalfunctionDetected(string deviceType)
        {
            Debug.Log($"[GameManager] Equipment malfunction: {deviceType}");
            // TODO: show ambiguous "Equipment malfunction" HUD toast
        }
    }
}
```

#### Step 17 ✅ — Add GameManager to the scene

1. In the Hierarchy, right-click → **Create Empty** → rename it `GameManager`.
2. Drag `GameManager.cs` onto it.
3. Keep this object in every floor scene — duplicate it when creating Floor 2–5.

---

### 1.8 Safe interactable ✅ DONE

#### Step 18 ✅ — Create the Safe GameObject

1. In the Hierarchy, right-click → **2D Object → Sprites → Square** → rename it `Safe`.
   - Use **Square** — tint it gold via **SpriteRenderer → Color** (e.g., `RGBA: 255, 200, 0, 255`) to distinguish it from walls.
2. Set **Tag** = `Safe`, **Layer** = `Interactable`.
3. Click **Add Component → Physics 2D → Box Collider 2D**, then check **Is Trigger = ✅** — this acts as the interaction detection zone. The safe must not physically block the Thief, so no non-trigger collider is needed here.

#### Step 19 ✅ — Create the Safe script

1. Create `Assets/Scripts/Interactables/Safe.cs`:

```csharp
// Safe.cs
// Single-use interaction — once opened, further interaction is ignored.
// Opening the safe is the per-floor win precondition; the Thief must then reach the Exit.

using TheMole.Interfaces;
using TheMole.Managers;
using TheMole.Player;
using UnityEngine;

namespace TheMole.Interactables
{
    public class Safe : MonoBehaviour, IInteractable
    {
        [SerializeField] private Sprite openSprite;

        private bool _isOpened;
        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <inheritdoc/>
        public void Interact(ThiefController thief)
        {
            if (_isOpened) return;

            _isOpened = true;

            if (_spriteRenderer is not null && openSprite is not null)
                _spriteRenderer.sprite = openSprite;

            GameManager.Instance.OnSafeOpened();
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt() => _isOpened ? string.Empty : "Crack Safe";
    }
}
```

2. Drag `Safe.cs` onto the `Safe` GameObject.
3. Drag `Safe` into `Assets/Prefabs/` to save the prefab.

---

### 1.9 Exit trigger ✅ DONE

#### Step 20 ✅ — Create the Exit GameObject

1. In the Hierarchy, right-click → **2D Object → Sprites → Square** → rename it `Exit`.
   - Tint it bright green via **SpriteRenderer → Color** (e.g., `RGBA: 0, 220, 0, 255`) so it's visually distinct from walls and the safe.
2. Set **Tag** = `Exit`.
3. Click **Add Component → Physics 2D → Box Collider 2D**, then check **Is Trigger = ✅** — the `ExitTrigger` script uses `OnTriggerEnter2D` to detect when the Thief walks onto this zone.

#### Step 21 ✅ — Create the ExitTrigger script

1. Create `Assets/Scripts/Interactables/ExitTrigger.cs`:

```csharp
// ExitTrigger.cs
// Fires OnExitReached on GameManager when the Thief walks onto the exit zone.
// GameManager will reject the exit if the safe has not been opened yet.

using TheMole.Managers;
using UnityEngine;

namespace TheMole.Interactables
{
    public class ExitTrigger : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Thief"))
                GameManager.Instance.OnExitReached();
        }
    }
}
```

2. Attach `ExitTrigger.cs` to the `Exit` GameObject and save it as a prefab.

#### ✅ Test checkpoint 1.9

- Press **Play**.
- Walk the Thief to the **Exit** without opening the safe → Console: `"Cannot exit — safe not yet opened."`.
- Walk to the **Safe** + press **E** → Console: `"Safe opened!"`.
- Walk to the **Exit** → Console: `"Floor complete!"`.

---

### 1.10 Thief state and caught logic ✅ DONE

#### Step 22 ✅ — Add ThiefState and caught handler

Open `Assets/Scripts/Player/ThiefController.cs` and make the following additions:

1. Add the enum just **above** the class declaration (inside the namespace):

```csharp
/// <summary>Tracks the Thief's current high-level state.</summary>
public enum ThiefState { Normal, Caught, KnockoutWindow }
```

2. Add these members and methods **inside** the `ThiefController` class body:

```csharp
public ThiefState CurrentState { get; private set; } = ThiefState.Normal;

/// <summary>Called by guards/cameras when the Thief is detected.</summary>
public void OnCaught()
{
    if (CurrentState != ThiefState.Normal) return;
    CurrentState = ThiefState.Caught;
    SetInputEnabled(false);
    GameManager.Instance.OnThiefCaught();
}

/// <summary>
/// Opens the knockout escape window.
/// Called by future GameManager logic when dark-room conditions are met.
/// </summary>
public void EnterKnockoutWindow()
{
    CurrentState = ThiefState.KnockoutWindow;
    SetInputEnabled(true);
}

/// <summary>Resets to Normal state — called on floor restart.</summary>
public void ResetState()
{
    CurrentState = ThiefState.Normal;
    SetInputEnabled(true);
}
```

> **Note:** The `using TheMole.Managers;` directive is required at the top of the file for `GameManager.Instance` to resolve.

---

### 1.11 Knockout-in-darkness mechanic ✅ DONE (completes in Section 3 via `PartitionController`)

The knockout requires `PartitionController.IsDark` and `PartitionController.GuardCount`, implemented in Section 3. `KnockoutController` is now fully implemented — `SetCurrentPartition(PartitionController)` replaces the former `object` stub.

#### Step 23 ✅ — Create KnockoutController

1. Create `Assets/Scripts/Player/KnockoutController.cs`:

> ⚠️ **Historical stub below** — the initial version written during Day 1 before `PartitionController` existed. The actual implementation in `Assets/Scripts/Player/KnockoutController.cs` is complete and uses `PartitionController` (see Section 3). The stub is preserved here for reference only.

```csharp
// KnockoutController.cs — INITIAL STUB (Day 1)
// Listens for the Space key and performs a knockout when ALL conditions are met:
//   1. Thief's current PARTITION is dark (mole disabled partition lights).
//   2. Exactly one guard is present in that same partition.
//   3. ThiefState is Normal or KnockoutWindow.
//
// ✅ IMPLEMENTED: _currentPartition is a PartitionController, set by
//    PartitionController.OnTriggerEnter2D/Exit2D when the Thief crosses partition triggers.
//    TryKnockout() calls _currentPartition.CanKnockout() → IsDark && GuardCount == 1.

using TheMole.Player;
using TheMole.Miscellaneous;
using UnityEngine;

namespace TheMole.Player
{
    [RequireComponent(typeof(ThiefController))]
    public class KnockoutController : MonoBehaviour
    {
        private PartitionController _currentPartition; // set by PartitionController triggers
        private ThiefController _thief;

        private void Awake()
        {
            _thief = GetComponent<ThiefController>();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
                TryKnockout();
        }

        private void TryKnockout()
        {
            if (_currentPartition is not null && _currentPartition.CanKnockout())
            {
                GuardAI guard = _currentPartition.GetSingleGuard();
                guard.enabled = false;
                _thief.ResetState();
            }
        }

        /// <summary>Called by PartitionController when the Thief enters or exits a partition trigger.</summary>
        public void SetCurrentPartition(PartitionController partition) => _currentPartition = partition;
    }
}
```

#### Step 24 ✅ — Attach KnockoutController

1. Drag `KnockoutController.cs` onto the `Thief` GameObject.
2. The `[RequireComponent]` attribute ensures `ThiefController` is always present alongside it.

#### ✅ Test checkpoint 1.11

- Press **Play**, press **Space** anywhere. If the Thief is not inside a dark partition with exactly one guard, nothing happens (conditions not met). If conditions are met, the guard is disabled in place and the Thief's state resets to `Normal`.
- Full live testing requires partition `BoxCollider2D` triggers to be placed in the scene (Section 3 scene work).

---

### 1.12 Finalize the Thief prefab ✅ DONE

#### Step 25 ✅ — Verify component stack

Select the `Thief` GameObject and confirm all components are present and configured:

| Component               | Key settings                                                                |
| ----------------------- | --------------------------------------------------------------------------- |
| `SpriteRenderer`        | Placeholder sprite assigned                                                 |
| `Rigidbody2D`           | Gravity Scale = 0, Freeze Rotation Z = ✅, Collision Detection = Continuous |
| `CapsuleCollider2D`     | Sized to sprite, Physics Material with Friction = 0                         |
| `ThiefController`       | Move Speed = 5, Sprint Multiplier = 1.5                                     |
| `InteractionController` | Interaction Radius = 1.5, Interactable Layer set                            |
| `KnockoutController`    | (no extra fields needed yet)                                                |

Drag the `Thief` GameObject from the Hierarchy into `Assets/Prefabs/` to create or update the **Thief prefab**.

#### Step 26 ✅ — Add an interaction prompt label (optional but useful for playtesting)

1. In the Hierarchy, right-click → **UI → Canvas** (if none exists) → then right-click Canvas → **UI → Legacy → Text** → rename it `InteractionPromptText`.
2. Position it at the bottom-center of the canvas. Set **Font Size = 24**, **Alignment = Center**, text content = `""`.
3. In the Inspector on `InteractionController`, drag `InteractionPromptText` into the **Prompt Label** slot.
4. Now the prompt text ("Open Door", "Crack Safe", etc.) appears on screen automatically.

#### Step 27 ✅ — Create a minimal test room

To fully validate all Thief interactions, build a simple enclosed space:

1. Right-click Hierarchy → **2D Object → Sprites → Square** four times, naming them `Wall_Top`, `Wall_Bottom`, `Wall_Left`, `Wall_Right`.
2. Scale each into thin rectangles using the **Transform → Scale** fields (e.g., `Wall_Top/Bottom: Scale X=12, Y=0.5`; `Wall_Left/Right: Scale X=0.5, Y=10`) to form a closed box.
3. For each wall: set **Layer = Walls**, then click **Add Component → Physics 2D → Box Collider 2D** (leave **Is Trigger = ❌ unchecked**).
   - The collider auto-sizes to the sprite bounds; no manual resize needed if the sprite fills the GameObject.
4. Place `Thief`, `Door`, `Safe`, and `Exit` prefabs inside the box.
5. Position the `GameManager` empty object in the scene root.

#### ✅ Final test checklist for Section 1

Run through every item in Play Mode before proceeding to Section 2:

| #   | Test                                  | Expected result                                                                     |
| --- | ------------------------------------- | ----------------------------------------------------------------------------------- |
| 1   | WASD movement                         | Thief moves in all 8 directions                                                     |
| 2   | Diagonal movement speed               | Same speed as cardinal (normalized)                                                 |
| 3   | Left Shift held                       | Visibly faster                                                                      |
| 4   | Walk into wall                        | Stops cleanly, no tunnelling                                                        |
| 5   | Approach Door, no E key               | Nothing happens                                                                     |
| 6   | Approach Door + E                     | Door opens, Thief walks through                                                     |
| 7   | Press E again at open door            | Door closes, blocks movement                                                        |
| 8   | Approach Safe + E                     | Console: "Safe opened!"                                                             |
| 9   | Reach Exit before safe                | Console: "Cannot exit"                                                              |
| 10  | Reach Exit after safe                 | Console: "Floor complete!"                                                          |
| 11  | Press Space (conditions not met)      | Nothing visible — no guard/dark partition yet; full test after Section 3 scene work |
| 12  | Cyan gizmo ring visible in Scene view | Confirms interaction radius                                                         |

---

### Section 1 — Files created summary

| File                       | Location                 | Purpose                                                 |
| -------------------------- | ------------------------ | ------------------------------------------------------- |
| `ThiefController.cs`       | `Scripts/Player/`        | Movement, sprint, input enable/disable, ThiefState      |
| `InteractionController.cs` | `Scripts/Player/`        | Nearest-interactable scan, E-key dispatch, prompt label |
| `KnockoutController.cs`    | `Scripts/Player/`        | Space-key knockout (partition-dark + 1 guard, complete) |
| `IInteractable.cs`         | `Scripts/Interfaces/`    | Contract for all interactable world objects             |
| `Door.cs`                  | `Scripts/Interactables/` | Toggle open/closed with lock support                    |
| `Safe.cs`                  | `Scripts/Interactables/` | One-shot open, notifies GameManager                     |
| `ExitTrigger.cs`           | `Scripts/Interactables/` | Completes floor when Thief steps on it                  |
| `GameManager.cs`           | `Scripts/Managers/`      | Win/lose/restart coordinator (stub for future systems)  |

> **What's left incomplete on purpose:**
>
> - ~~`KnockoutController.TryKnockout()`~~ — ✅ Complete. Script uses `PartitionController` (Section 3). Live wiring requires `PartitionController` scene objects (partition triggers) to be placed in `Floor1.unity`.
> - `GameManager.OnFloorComplete()` scene loading — needs floor scene list from **Section 7**.
> - `Door.isLocked` unlock action — needs Mole actions from **Section 5**.
>
> **Next:** Proceed to **Section 3 (Rooms and Prefabs)** to create `PartitionController` sub-objects in the scene, which completes the live knockout wiring.

## 2. Camera Scheme (World Camera and Security Cameras) ✅ COMPLETE

### 2.1 Player view camera ✅ DONE

- Configure a single orthographic main camera for the entire floor.
- Optionally, add a small screen‑space overlay for the mole’s admin console instead of split cameras, to keep implementation simple.[^1]

### 2.2 Security camera prefab ✅ DONE (`CameraInRoom.cs` + `CameraRoom.prefab`)

- Create a `SecurityCamera` prefab with:
  - `SpriteRenderer` and pivot point at the rotation origin.
  - A child object `FOV` for the visible cone (can be a polygon mesh or a sprite mask).
- Implement a `CameraController` script:
  - Rotate the camera back and forth between two configurable angles over time.
  - Expose fields: `rotationSpeed`, `leftAngle`, `rightAngle`.
- Implement a detection mechanism:
  - Option 1 (simpler): Use an overlap check in front using Physics2D rays or `OverlapCircle` and angle checks to approximate cone detection.[^7][^8]
  - Option 2 (visual FOV mesh): Use a dedicated FOV script that builds a mesh for cone visualization and uses raycasts to detect walls and targets.[^9][^10]
  - For a 7‑day jam, the simpler angle‑based detection with a static cone sprite is usually faster to complete.

### 2.3 Integration with mole actions ✅ DONE

- Expose an API on `CameraInRoom`:
  - `DisableForDuration(float duration)` disables sweep and detection for the given duration; hides the light cone.
  - `IsMalfunctioning` boolean read from level data; if true, `DisableForDuration` does nothing and charges the higher trust cost (-25) via `TrustManager.ApplyMoleActionCost(false)`.
- **SPEC RULE:** When a camera detects the Thief, it does **NOT** trigger an alarm. Detection is mole-vision only — `OnThiefSpotted()` logs/notifies the mole UI, no `AlarmManager` call is made. Only `LaserTrap` and `Mole.RaiseAlarm()` trigger alarms.

---

## 3. Rooms – Prefab and Setup ⚠️ PARTIAL (script done; scene layout pending)

> **Status:** `PartitionController.cs` (renamed from `RoomController`) is **fully implemented** in `Assets/Scripts/Miscellaneous/`. All script-level logic is spec-correct (partition-scoped, `IsDark`, `DisableLights()`, `CanKnockout()`, `GetSingleGuard()`, `ResetPartition()`). What remains is **Unity scene work only** — creating partition sub-objects in `Floor1.unity`, sizing their `BoxCollider2D` triggers, and wiring the `Light2D` array in the Inspector.

**Script already created:**
| File | Namespace |
|------|-----------|
| `Assets/Scripts/Miscellaneous/PartitionController.cs` | `TheMole.Miscellaneous` |

---

### 3.1 Create the room zone GameObject ⚠️ PENDING (scene work)

Every room needs 2–4 partition trigger-zone GameObjects that each host `PartitionController`. They sit over sub-areas of the room's walkable floor and each independently track which guards are present and whether that sub-area is dark.

> **Note:** Each room is now subdivided into 2–4 _partitions_ — not one zone per room. See Section 7.5 for the full recommended scene hierarchy.

#### Step 1 ⚠️ — Create partition sub-objects in the scene

1. In the **Hierarchy**, right-click a room root `GameObject` → **Create Empty**. Name it `Partition_A`.
2. Set **Transform Position** to cover the first sub-area of the room.
3. Set **Tag** to `RoomZone` (create via **Edit → Tags and Layers → Tags → +**).
4. Repeat for `Partition_B` (and optionally `Partition_C`, `Partition_D`) to cover the full room.

#### Step 2 ⚠️ — Add and size the trigger collider

1. Select `Partition_A` → **Add Component → Physics 2D → Box Collider 2D**.
2. Check **Is Trigger ✅**.
3. Adjust **Size** to cover the partition sub-area.
4. Repeat for each partition.

#### Step 3 ⚠️ — Add PartitionController

1. Select `Partition_A` → **Add Component** → search `PartitionController` → add it.
2. Wire **Partition Lights** (array of `Light2D` for this sub-area), **Dark Overlay**, and **Lights Are Malfunctioning** in the Inspector.
3. Repeat for each partition.

---

### 3.2 Add ceiling lights (URP Light2D) ⚠️ PENDING (scene work)

#### Step 4 ⚠️ — Create a ceiling light per partition

1. Right-click a `Partition_<X>` in the Hierarchy → **Light → 2D → Point Light**. Name it `CeilingLight_A`.
2. In the **Light 2D** component:
   - **Light Type:** `Point`
   - **Intensity:** `1.5`
   - **Outer Radius:** enough to cover the partition area.
   - **Color:** white.
3. Position at the vertical centre of the partition.

#### Step 5 ⚠️ — Assign light to PartitionController

1. Select `Partition_A`.
2. In **PartitionController → Partition Lights**, set **Size** to `1`.
3. Drag `CeilingLight_A` into **Element 0**.

---

### 3.3 Add a dark overlay sprite ⚠️ PENDING (scene work)

When the mole calls `DisableLights()`, a dark semi-transparent sprite enables over the partition to give visual feedback that the lights are off.

#### Step 6 ⚠️ — Create the dark overlay per partition

1. Right-click `Partition_A` → **2D Object → Sprites → Square**. Name it `DarkOverlay_A`.
2. In the **SpriteRenderer** component:
   - **Color:** R:0, G:0, B:0, A:180 — near-black, semi-transparent.
   - **Order in Layer:** `10` (renders above floor and guard sprites).
3. Set **Transform → Scale** to match the partition size.
4. **Disable the SpriteRenderer by default** — uncheck it in the Inspector. It re-enables when `SetLightsOn(false)` is called.

#### Step 7 ⚠️ — Assign overlay to PartitionController

1. Select `Partition_A`.
2. In **PartitionController → Dark Overlay**, drag `DarkOverlay_A` in.
3. Repeat Steps 6–7 for each partition.

> ✅ **Checkpoint 3.1** — Press **Play**. The room ceiling light is on, the dark overlay is hidden. No errors in Console. `PartitionController.IsDark` starts as `false`.

---

### 3.4 Verify knockout trigger wiring ⚠️ PENDING (requires partition scene objects)

`PartitionController.OnTriggerEnter2D` calls `KnockoutController.SetCurrentPartition(this)` automatically once partition sub-objects exist in the scene. Confirm the Thief has `KnockoutController` attached.

#### Step 8 ✅ — Confirm Thief has KnockoutController

1. Select the **Thief** GameObject.
2. Confirm **KnockoutController** component is present (added in Section 1, Step 24).
3. Confirm **ThiefController** is also present (required by `[RequireComponent]`).

> ✅ **Script wiring is done.** Once partition GameObjects exist in the scene (Steps 1–3 above), enter/exit triggers will automatically call `KnockoutController.SetCurrentPartition(this)` and `null`. Pressing **Space** inside a dark partition with exactly 1 guard will then knock out that guard.

---

## 4. Traps and Trust Factor ✅ COMPLETE

> **Status:** `AlarmManager.cs`, `TrustManager.cs`, and `LaserTrap.cs` are **fully implemented and spec-correct** (fixed on `feat/thief-actions-2`).
>
> ✅ `AlarmManager` is binary `Idle/Active` — `RaiseAlarm(Vector2 position)` sends all guards to the alarm source for 3 seconds then they resume patrol.
> ✅ `TrustManager` has all 3 cost tiers: `ApplyMoleActionCost(true)` = -5, `ApplyMoleActionCost(false)` = -25, `ApplyAlarmCost()` = -15.
> ✅ `LaserTrap` calls `AlarmManager.Instance.RaiseAlarm(transform.position)` with no trust cost.

**Scripts created:**
| File | Namespace |
|------|-----------|
| `Assets/Scripts/Managers/AlarmManager.cs` | `TheMole.Managers` |
| `Assets/Scripts/Managers/TrustManager.cs` | `TheMole.Managers` |
| `Assets/Scripts/Interactables/LaserTrap.cs` | `TheMole.Interactables` |

---

### 4.1 Add TrustManager and AlarmManager to the scene ✅ DONE

Both singletons must exist in the scene before anything else in this section will work.

#### Step 1 ✅ — Add TrustManager to the scene

1. In the **Hierarchy**, right-click → **Create Empty**. Name it `TrustManager`.
2. **Add Component** → search `TrustManager` → add it.
3. In the **Inspector**, confirm default values:
   - **Starting Trust:** `100`
   - **Success Cost:** `5`
   - **Failure Cost:** `25`
   - **Mole Raised Alarm Cost:** `15`

#### Step 2 ✅ — Confirm AlarmManager is in the scene

`AlarmManager` is present in `Floor1.unity`. Confirm a `AlarmManager` GameObject exists with the **AlarmManager** component. If missing: right-click → **Create Empty** → name it `AlarmManager` → **Add Component → AlarmManager**.

> ✅ **Checkpoint 4.1** — Press **Play**. No compile errors. Console does not print any missing-reference warnings. Both `TrustManager.Instance` and `AlarmManager.Instance` are ready.

---

### 4.2 LaserTrap prefab and script ✅ DONE

A laser trap is a trigger collider. When the Thief enters it, the alarm raises immediately and all guards sprint to the trap's position for 3 seconds.

#### Step 3 ✅ — Create the LaserTrap script

`Assets/Scripts/Interactables/LaserTrap.cs` is implemented and spec-correct. Key behaviour:

```csharp
private void OnTriggerEnter2D(Collider2D other)
{
    if (isDisabled) return;
    if (!other.CompareTag("Thief")) return;
    Debug.Log("[LaserTrap] Thief entered laser trap — raising alarm.");
    AlarmManager.Instance.RaiseAlarm(transform.position); // all guards sprint to source, no trust cost
}
```

#### Step 4 ✅ — Build the LaserTrap prefab

`LaserTrap.prefab` exists in `Assets/Prefabs/`. Confirm it has:

- `SpriteRenderer` (red tint, semi-transparent)
- `BoxCollider2D` with **Is Trigger = ✅**
- `LaserTrap` script component
- **Layer** = `Trap`

#### Step 5 ✅ — Place a LaserTrap in the scene

Place `LaserTrap.prefab` instances in doorways or corridors as needed for each floor layout.

> ✅ **Checkpoint 4.2 — Laser trap test**
>
> 1. Press **Play**. Walk the Thief through the laser trap.
> 2. **Expected Console:** `[LaserTrap] Thief entered laser trap — raising alarm.` + `[AlarmManager] Alarm raised. Guards responding to position (x, y).`
> 3. All guards sprint toward the trap position for 3 seconds, then resume patrol.
> 4. **Trust is NOT decremented** (trap alarms have no trust cost).

---

### 4.3 Alarm state UI indicator ⚠️ PARTIAL (script done; scene wiring pending)

A coloured icon in the HUD tells both characters what the current alarm level is.

#### Step 6 ⚠️ — Wire the alarm UI panel in scene

> `Assets/Scripts/UI/AlarmIndicator.cs` already exists and is spec-correct (`Idle`/`Active` only). Remaining work is scene/UI wiring in `Floor1.unity` / Mole HUD.

#### Step 7 ✅ — AlarmIndicator script status

The script is already implemented with binary state mapping:

```csharp
using UnityEngine;
using UnityEngine.UI;
using TheMole.Managers;

namespace TheMole.UI
{
    /// <summary>
    /// Colours a UI Image to reflect the current alarm state.
    /// Green = Idle, Red = Active.
    /// Subscribes to AlarmManager.OnAlarmChanged.
    /// </summary>
    public class AlarmIndicator : MonoBehaviour
    {
        [SerializeField] private Image indicatorImage;

        private static readonly Color ColorIdle   = new Color(0.18f, 0.80f, 0.18f); // green
        private static readonly Color ColorActive = new Color(0.90f, 0.10f, 0.10f); // red

        private void Start()
        {
            if (indicatorImage is null)
                indicatorImage = GetComponent<Image>();

            if (AlarmManager.Instance is not null)
                AlarmManager.Instance.OnAlarmChanged += UpdateColour;

            UpdateColour(AlarmManager.AlarmState.Idle);
        }

        private void OnDestroy()
        {
            if (AlarmManager.Instance is not null)
                AlarmManager.Instance.OnAlarmChanged -= UpdateColour;
        }

        private void UpdateColour(AlarmManager.AlarmState state)
        {
            if (indicatorImage is null) return;

            indicatorImage.color = state switch
            {
                AlarmManager.AlarmState.Active => ColorActive,
                _                               => ColorIdle
            };
        }
    }
}
```

3. Select the `AlarmIndicator` GameObject in the Hierarchy → **Add Component** → search `AlarmIndicator` → add it.
4. In the **AlarmIndicator** component's Inspector field **Indicator Image**, drag the `AlarmIndicator` GameObject (which has the `Image` component) into the slot — or leave it empty; the script falls back to `GetComponent<Image>()`.

> ⚠️ **Checkpoint 4.3 — pending scene verification**
>
> 1. Add an `Image` GameObject in HUD and attach `AlarmIndicator`.
> 2. Press **Play**. Expected: **green** at idle.
> 3. Trigger a trap or mole alarm. Expected: **red** while alarm is active, then **green** after reset.

---

### 4.4 Trust UI indicator ⚠️ PARTIAL (script done; scene wiring pending)

A simple bar or text label shows the Mole's remaining trust so the player can gauge risk.

#### Step 8 ⚠️ — Create/wire trust label in HUD

> `Assets/Scripts/UI/TrustDisplay.cs` already exists. Pending work is adding/wiring the TMP label in active scenes.

#### Step 9 ✅ — TrustDisplay script status

Implemented in `Assets/Scripts/UI/TrustDisplay.cs`:

```csharp
using TMPro;
using UnityEngine;
using TheMole.Managers;

namespace TheMole.UI
{
    /// <summary>
    /// Updates a TextMeshPro label to show the current trust value each frame.
    /// </summary>
    public class TrustDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        private void Awake()
        {
            if (label is null)
                label = GetComponent<TMP_Text>();
        }

        private void Update()
        {
            if (TrustManager.Instance is not null && label is not null)
                label.text = $"Trust: {TrustManager.Instance.CurrentTrust}";
        }
    }
}
```

3. Select `TrustLabel` → **Add Component** → `TrustDisplay` → add it.
4. In the **TrustDisplay** Inspector, drag the `TrustLabel` GameObject into the **Label** slot (or leave empty — falls back to `GetComponent`).

> ✅ **Checkpoint 4.4 — Trust display test**
>
> 1. Press **Play**. Label reads `Trust: 100`.
> 2. To simulate a mole action cost without a full mole UI: open `TrustManager.cs` and temporarily add `ApplyMoleActionCost(true);` in `Start()`, save, press Play.
> 3. **Expected:** Label reads `Trust: 95` immediately.
> 4. Remove the test line after confirming.

---

## 5. Mole Actions ⚠️ PARTIAL

> **Status (updated `feat/level-design` audit):** `MoleScene.unity` admin console + room camera switching + character switching are implemented. `Mole.cs` action methods and zero-parameter wrappers are implemented. `MoleActionPanel.cs`, `RoomsManager.GetCurrentRoom()`, and `Room` targeting fields are implemented. Remaining work is reliable scene-level button/reference wiring and partition/guard target selection UX.

### 5.1 Mole entity and admin console UI ✅ DONE

**What was implemented (commits `5a86a7d` + `4ed87bb`):**

- `MoleScene.unity` — standalone scene with Cinemachine-based admin console
- `Room.cs` (`Scripts/Miscellaneous/`) — holds a `CinemachineVirtualCamera` per room
- `RoomsManager.cs` (`Scripts/Managers/`) — switches active camera by toggling `CinemachineVirtualCamera.Priority`
- `CameraManager.cs` (`Scripts/Managers/`) — manages room-select UI buttons with fade-in/out
- `ButtonCamera.cs` (`Scripts/UI/`) — per-room UI button, green = active / white = inactive
- `Room.prefab` (`Prefabs/Space/`) — room with Cinemachine virtual camera child
- `roomCameraButton.prefab` (`Prefabs/UI/`) — mole admin console button
- Backyard tileset imported (`Assets/Backyard - Free/`, `Assets/tiles/` — 90 tile assets)
- `Mole.cs` — activates/deactivates `associatedMoleObjects` list on setUp/block; `intesityOfGlobal = 0` (dims world light)

> **Known issues in mole-branch scripts:**
>
> - `CameraManager`, `RoomsManager`, `Room`, `Mole`, `ButtonCamera` have **no namespace** — inconsistent with `TheMole.*` convention. Add namespaces in a future cleanup pass.
> - ✅ ~~`CameraManager.cs` imports `using UnityEditor.Rendering;` — editor-only, must be removed before standalone builds.~~ **Fixed on `feat/thief-actions-2` (DEV-6).**

### 5.2 Control switching ✅ DONE

**What was implemented (commit `4ed87bb`):**

- `BasePlayer.cs` (`Scripts/Player/`) — base class for Thief + Mole. `setUp()` changes global light intensity; `block()` is a no-op override point.
- `PlayerManager.cs` (`Scripts/Managers/`) — `changeCharacter()` toggles between `ThiefController` and `Mole` by calling `block()` on the old and `setUp()` on the new.
- `ButtonChangeCharacter.cs` (`Scripts/UI/`) — UI button that fires a `UnityEvent` wired to `PlayerManager.changeCharacter()`. Red = Thief active, Green = Mole active.
- `LightManager.cs` (`Scripts/Managers/`) — singleton that sets `Light2D.intensity` on the global light. Thief sets `1.0`, Mole sets `0.0`.
- `ThiefController` updated to extend `BasePlayer` — `setUp()` calls `SetInputEnabled(true)`, `block()` calls `SetInputEnabled(false)`.

### 5.3 Mole actions implementation ⚠️ PARTIAL (scripts done; scene integration pending)

> **Completed in code (verified on `feat/level-design`):**
>
> - ✅ `Mole.cs`: `DisableCamera`, `DisablePartitionLights`, `OrderGuard`, `RaiseAlarm`
> - ✅ `Mole.cs` wrappers for UnityEvents: `DisableCameraInCurrentRoom()`, `DisableLightsInCurrentRoom()`, `OrderGuardInCurrentRoom()`, `RaiseAlarmInCurrentRoom()`
> - ✅ `RoomsManager.cs`: `GetCurrentRoom()`
> - ✅ `Room.cs`: `RoomCamera`, `Partitions[]`, `Guards[]`
> - ✅ `MoleActionPanel.cs`: mediator script with button callbacks

**Still pending / needs changes:**

- ⚠️ Confirm all action buttons in active scenes are wired to either `MoleActionPanel` callbacks or `Mole` wrapper methods.
- ⚠️ Validate `Room` references (`RoomCamera`, `Partitions`, `Guards`) are assigned for every room in scene.
- ⚠️ Improve target-selection behavior: current implementation uses first partition/guard in arrays for some actions.

> ✅ **Checkpoint 5.3 — expected spec behavior**
>
> 1. Mole disables camera/lights or orders guard successfully → trust decreases by `5`.
> 2. Mole triggers an action on malfunctioning device → trust decreases by `25`.
> 3. Mole raises alarm → trust decreases by `15` and all guards respond for 3s.
> 4. Camera detection remains mole-vision only (no alarm escalation).

---

### 5.4 Miscommunication / malfunction feedback 🔲 PENDING

- Implement a generic malfunction toast UI (e.g., "Equipment malfunction" message for 2–3 seconds) triggered by `GameManager.OnMalfunctionDetected(string deviceType)`.
- Feedback must be **ambiguous** — the mole player cannot clearly tell which device failed from the message alone (spec rule: deterministic malfunctions, but player must observe consequences).

---

## 6. Guards and Their Actions ✅ COMPLETE (scripts) / ⚠️ PARTIAL (scene wiring for multi-guard floors)

> **Status (updated `feat/thief-actions-2`):** `GuardAI.cs` + `AlarmManager.cs` + `Guard.prefab` + `CameraInRoom.cs` + `CameraRoom.prefab` are all **fully implemented and spec-correct**. Guards are placed in `Floor1.unity` with waypoints configured.
>
> ✅ All spec deviations fixed (DEV-1, DEV-2, DEV-7):
>
> - `GuardAI.OnThiefDetected()` calls only `thief.OnCaught()` — NO alarm raised.
> - `GuardAI` has `AlarmResponse` state + `RespondToAlarm(Vector2, float)` — guards sprint to source for 3 seconds.
> - `AlarmManager` is binary `Idle/Active`, `RaiseAlarm(Vector2)` API.
> - `CameraInRoom` detection is mole-vision only — does NOT call `AlarmManager`.

**Scripts created:**
| File | Namespace |
|------|-----------|
| `Assets/Scripts/Managers/AlarmManager.cs` | `TheMole.Managers` |
| `Assets/Scripts/Guards/GuardAI.cs` | `TheMole.Guards` |

---

### 6.1 AlarmManager singleton ✅ DONE

`AlarmManager.cs` is fully implemented. Key spec-correct API:

```csharp
public enum AlarmState { Idle, Active }
public void RaiseAlarm(Vector2 worldPosition);   // all guards respond, no trust cost
public void ResetAlarm();                         // called by GameManager on restart
public event Action<AlarmState> OnAlarmChanged;  // for UI subscribers
```

#### Step 1 ✅ — Add AlarmManager to the scene

`AlarmManager` is already in `Floor1.unity`. Confirm an `AlarmManager` GameObject exists with the **AlarmManager** component.

> ✅ **Checkpoint 6.1** — Press **Play**. No compile errors. The `AlarmManager` GameObject is in the scene.

---

### 6.2 Guard GameObject and prefab setup ✅ DONE

#### Step 3 ✅ — Create the Guard root GameObject

1. In the **Hierarchy**, right-click → **2D Object → Sprites → Square**. Name it `Guard`.
2. In the **Inspector**, set **Tag** to `Guard`.
   - If `Guard` is missing: **Edit → Tags and Layers → Tags → +** → type `Guard`.
3. Set **Layer** to `Guard`.
   - If missing: **Edit → Tags and Layers → Layers** → add `Guard` to an empty slot.
4. In **SpriteRenderer → Color**, set a distinct hue (e.g. red: R:255, G:80, B:80, A:255) to distinguish the guard from the Thief during testing.
5. Set **Transform → Scale** to `(0.8, 0.8, 1)`.

#### Step 4 ✅ — Add physics components

With `Guard` selected:

1. **Add Component → Physics 2D → Rigidbody 2D**. Configure:
   - **Body Type:** `Dynamic`
   - **Gravity Scale:** `0`
   - **Collision Detection:** `Continuous`
   - **Constraints → Freeze Rotation → Z:** checked
2. **Add Component → Physics 2D → Capsule Collider 2D**. Leave default size.

#### Step 5 ✅ — Create the FOV cone child

1. Right-click `Guard` in the Hierarchy → **2D Object → Sprites → Square**. Name the child `FOVCone`.
2. Select `FOVCone`. Configure in **Inspector**:
   - **SpriteRenderer → Color:** R:255, G:230, B:0, A:80 — **yellow, semi-transparent** (this is the _patrolling_ idle colour; the script will change it at runtime).
   - **Transform → Position:** `(0, 0.6, 0)` — offset forward (upward).
   - **Transform → Scale:** `(0.8, 1.4, 1)`.
   - **SpriteRenderer → Order in Layer:** `-1` (renders behind the guard sprite).
3. Set `FOVCone` **Layer** to `CameraFOV`.

> **FOV cone colour states (driven by `GuardAI` at runtime):**
>
> | Guard state       | Cone colour            | RGBA                 |
> | ----------------- | ---------------------- | -------------------- |
> | Patrolling / Idle | Yellow (default)       | `(255, 230, 0, 80)`  |
> | Investigating     | Orange                 | `(255, 140, 0, 120)` |
> | Thief detected    | Red flash, then hidden | `(255, 30, 30, 180)` |
>
> The `SpriteRenderer.color` property on the `FOVCone` child is set directly from `GuardAI` using a cached `_fovRenderer` reference acquired in `Awake`. No extra material or shader is needed — Unity's default `Sprites/Default` shader multiplies the sprite texture by this tint colour.

#### Step 6 ✅ — Save as a prefab

`Guard.prefab` exists in `Assets/Prefabs/`.

> ✅ **Checkpoint 6.2** — Open `Guard.prefab`. Confirm: `Rigidbody2D` (gravityScale=0, freeze Z), `CapsuleCollider2D`, and a `FOVCone` child whose `SpriteRenderer` colour is set to semi-transparent yellow `(255, 230, 0, 80)`. This is the _initial_ colour; `GuardAI` will tint it orange while investigating and red on detection.

---

### 6.3 Waypoint path setup ✅ DONE

Guards patrol a loop of waypoints. Waypoints are empty GameObjects — no components needed.

#### Step 7 ✅ — Create the Waypoints parent

1. In the **Hierarchy**, right-click → **Create Empty**. Name it `GuardPatrol_A`.
2. Set its **Transform Position** to `(0, 0, 0)`.

#### Step 8 ✅ — Add waypoint children

1. Right-click `GuardPatrol_A` → **Create Empty**. Name it `WP_0`. Position: e.g. `(-3, -3, 0)`.
2. Repeat for `WP_1` at `(3, -3, 0)`, `WP_2` at `(3, 3, 0)`, `WP_3` at `(-3, 3, 0)` — a rectangle.

> **Tip:** Enable **Gizmos** in the Scene view (Gizmos dropdown, top-right of the Scene tab) to see empty-object icons while placing waypoints.

> ✅ **Checkpoint 6.3** — Four waypoint icons are visible in the Scene view, arranged around the test room.

---

### 6.4 GuardAI script ✅ DONE

`GuardAI.cs` is fully implemented with 5 states: `Patrolling, Idle, Investigating, Returning, AlarmResponse`.

#### Step 9 ✅ — GuardAI is created and spec-correct

Key spec-correct behaviour:

- `OnThiefDetected()` calls `thief.OnCaught()` only — does **not** raise an alarm.
- `RespondToAlarm(Vector2 alarmPosition, float searchDuration)` — sprint at `moveSpeed * 1.5f`, search `searchDuration` seconds, enter `Returning`.
- `OrderInvestigate(Vector2 targetPosition)` — mole-ordered diversion.

> The full implementation is in `Assets/Scripts/Guards/GuardAI.cs`. Reference it directly for the complete code.

#### Step 10 ✅ — Attach GuardAI to the Guard prefab

`Guard.prefab` already has `GuardAI` attached with correct defaults:

| Field                     | Value                |
| ------------------------- | -------------------- |
| **Move Speed**            | `3`                  |
| **Waypoint Threshold**    | `0.2`                |
| **Idle Jitter Min/Max**   | `0` / `2`            |
| **Vision Range**          | `8`                  |
| **Vision Angle**          | `90`                 |
| **Player Layer**          | `Player`             |
| **Obstacle Layer**        | `Walls`              |
| **Investigate Duration**  | `10`                 |
| **Guard Search Duration** | `3` (alarm response) |

> ✅ **Checkpoint 6.4** — No compile errors in the Console. The `GuardAI` component appears on the prefab.

---

### 6.5 Place guard instance and wire waypoints ✅ DONE

#### Step 11 ✅ — Guard instances are in the scene

Guard prefab instances are placed in `Floor1.unity`. Each instance is named `Guard_<N>` and positioned near its first waypoint.

#### Step 12 ✅ — Assign the waypoints array

Guard instances in `Floor1.unity` have their `Waypoints` array assigned with the per-scene waypoint Transforms.

> ✅ **Checkpoint 6.5** — Press **Play**. The guard walks `WP_0 → WP_1 → WP_2 → WP_3 → WP_0` in a loop with a small random pause at each waypoint. The `FOVCone` child rotates with the guard to point in the direction of movement. While patrolling the cone is **yellow**; if you temporarily call `OrderInvestigate(...)` from `Start()` it turns **orange**; walking the Thief into the cone causes a **red** flash immediately before the scene reloads.

---

### 6.6 Verify detection and caught flow ✅ DONE

#### Step 13 ✅ — Confirm layer and tag assignments

1. Select the **Thief** GameObject → confirm **Tag** = `Thief` and **Layer** = `Player`.
2. Select all wall/boundary collider objects → confirm **Layer** = `Walls`.
3. These must match what you assigned to `GuardAI → Player Layer` and `Obstacle Layer`.

#### Step 14 ✅ — Review gizmos in Scene view

1. Select `Guard_A` in the Hierarchy.
2. In the **Scene** tab, enable **Gizmos** (top-right toggle).
3. Confirm:
   - **Yellow wire sphere** = vision radius.
   - **Two red lines** = left and right edges of the vision cone.
4. Move the Thief to visually verify it falls inside the cone during your test path.

> ✅ **Checkpoint 6.6 — Detection test**
>
> 1. Press **Play**.
> 2. Walk the Thief into the guard's FOV cone with no wall in between.
>    - **Expected:** Console prints `[GuardAI] Thief detected!` then `[GameManager] Thief caught! Restarting floor.` and the scene reloads.
> 3. Walk the Thief behind a wall tile that crosses the guard's line of sight.
>    - **Expected:** No detection — the wall blocks the raycast.

---

### 6.7 Verify alarm response (spec-correct) ✅ DONE

> ✅ **Checkpoint 6.7 — Alarm response test**
>
> 1. Press **Play**. Walk Thief into a `LaserTrap` → `[AlarmManager] Alarm raised.` in Console.
> 2. **Expected:** All guards immediately sprint toward the trap's world position at `moveSpeed * 1.5f`.
> 3. After 3 seconds guards enter `Returning` state and resume patrol.
> 4. `TrustManager.CurrentTrust` is **unchanged** (trap alarms have no trust cost).

---

### 6.8 MoleController integration hook ✅ DONE

`OrderInvestigate(Vector2)` and `RespondToAlarm(Vector2, float)` are the public APIs that `Mole.cs` (Section 5.3) calls. Both are implemented in `GuardAI.cs`.

---

### 6.9 Section 6 files created ✅

| File                                      | Purpose                                                                                                  |
| ----------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| `Assets/Scripts/Managers/AlarmManager.cs` | Binary `Idle/Active` alarm singleton — `RaiseAlarm(Vector2)`, all guards respond via `RespondToAlarm()`  |
| `Assets/Scripts/Guards/GuardAI.cs`        | 5-state patrol AI (Patrol/Idle/Investigate/Return/AlarmResponse), FOV detection, spec-correct catch flow |
| `Assets/Prefabs/Guard.prefab`             | Guard sprite + Rigidbody2D + CapsuleCollider2D + FOVCone child + GuardAI                                 |

> ✅ **Full Section 6 smoke test**
>
> 1. Open `Floor1.unity`. Confirm `AlarmManager`, `GameManager`, `Guard_A`, and the Thief are all in the scene.
> 2. Press **Play**. Guard patrols its waypoint loop with random idle pauses — no exceptions in the Console.
> 3. Walk Thief into guard's cone (clear line of sight) → scene restarts.
> 4. Walk Thief behind a wall tile → no detection.
> 5. All four states reachable: patrol loop confirms `Patrolling` and `Idle`; temporarily call `OrderInvestigate` to confirm `Investigating` and `Returning`.

## 7. Level Design ⚠️ PARTIAL

### 7.1 Level structure and data 🔲 PENDING

- Plan 5 distinct floors with increasing complexity as per spec (more guards, cameras, and malfunctioning devices).[^1]
- For each floor, define:
  - Room layout (manual composition using prefabs in the scene).
  - Safe location (unique per floor) and exit location.
  - Guard count and patrol routes.
  - Camera count, positions, and malfunction flags.
  - Light malfunction flags per room.

### 7.2 Authoring methodology 🔲 PENDING

- Option 1: Scene‑only authoring
  - Create 5 separate scenes (`Floor1`–`Floor5`) using the same base template.
  - Place room prefabs, guards, cameras, and traps directly in each scene.
  - Set per‑object parameters in the inspector (e.g., camera rotation, malfunction flag).

- Option 2: ScriptableObjects for level data
  - Store floor definitions in `ScriptableObject` assets referenced by a single `BaseFloor` scene that instantiates rooms and actors at runtime.[^1]
  - This offers more reuse but may be more work for a 7‑day project; scene‑only is usually faster.

### 7.3 Difficulty progression 🔲 PENDING

- Implement progression based on spec defaults:[^1]
  - Level 1: 2 guards, few cameras, minimal malfunctioning devices.
  - Level 2–5: gradually increase guards (3–6), camera coverage, and number of malfunctioning devices.
- Use playtests to tune:
  - Patrol path lengths and timings.
  - Camera rotation angles and speeds.
  - Trust decay values and malfunction placement for tension without frequent unwinnable states.[^1]

### 7.4 Win/lose transitions 🔲 PENDING

- In each level:
  - When safe is opened and thief reaches exit, call `OnFloorComplete()` to load the next floor or show a floor summary.
  - On thief capture without escape or failed escape, restart the current floor.
  - On mole caught, show game over screen and return to main menu.[^1]

### 7.5 Multi-room Floor1 test layout (Unity setup guide) ⚠️ PARTIAL

This section describes how to build the 3-room layout in `Floor1.unity` that lets you test the full guard → knockout → trust → alarm pipeline. **Scripts are complete — only the scene layout is pending.**

#### Scene hierarchy (spec-correct — ⚠️ pending scene setup)

```

Floor1 (scene root)
├── Managers
│ ├── GameManager (GameManager.cs) ✅
│ ├── AlarmManager (AlarmManager.cs — binary Idle/Active, guardSearchDuration=3f) ✅
│ ├── TrustManager (TrustManager.cs — startingTrust=100, all 3 cost tiers) ✅
│ └── PlayerManager (PlayerManager.cs — Tab key switching) ✅
│
├── Lighting
│ └── GlobalLight (Light2D — Global type, intensity controlled by LightManager.cs) ✅
│
├── Room_EntryHall (empty root — no components)
│ ├── Walls (Tilemap + TilemapCollider2D, layer = Walls)
│ ├── Partition_A ⚠️ (PartitionController.cs, BoxCollider2D isTrigger=✅)
│ │ ├── CeilingLight_A (Light2D Point — drag into partitionLights[])
│ │ └── DarkOverlay_A (SpriteRenderer black tint — drag into darkOverlay, disabled by default)
│ └── Partition_B ⚠️ (PartitionController.cs, BoxCollider2D isTrigger=✅)
│ ├── CeilingLight_B
│ └── DarkOverlay_B
│
├── Room_GuardRoom (empty root — no components)
│ ├── Walls
│ ├── Partition_A ⚠️ (PartitionController.cs, BoxCollider2D isTrigger=✅)
│ │ ├── CeilingLight_A
│ │ └── DarkOverlay_A
│ ├── Partition_B ⚠️ (PartitionController.cs, BoxCollider2D isTrigger=✅)
│ │ ├── CeilingLight_B
│ │ └── DarkOverlay_B
│ ├── Guard_A (Guard.prefab) ✅
│ │ ├── FOVCone (SpriteRenderer semi-transparent cone, layer=CameraFOV)
│ │ └── Waypoints
│ │ ├── WP_0 (empty Transform)
│ │ └── WP_1 (empty Transform)
│ ├── Safe (Safe.prefab — IInteractable, tag=Safe, layer=Interactable) ✅
│ ├── LaserTrap (LaserTrap.prefab — BoxCollider2D isTrigger=✅, layer=Trap) ✅
│ └── CameraRoom_A (CameraRoom.prefab — CameraInRoom.cs + rotating Light2D cone) ✅
│ └── FOVLight (Light2D freeform — the visible cone)
│
├── Room_Exit (empty root — no components)
│ ├── Walls
│ ├── Partition_A ⚠️ (PartitionController.cs, BoxCollider2D isTrigger=✅)
│ │ ├── CeilingLight_A
│ │ └── DarkOverlay_A
│ ├── Guard_B (Guard.prefab — optional, for 2-guard block test) ✅
│ │ ├── FOVCone
│ │ └── Waypoints
│ └── ExitTrigger (ExitTrigger.prefab — BoxCollider2D isTrigger=✅, tag=Exit) ✅
│
├── Thief (ThiefController + KnockoutController + InteractionController) ✅
│ ├── SpriteRenderer (placeholder sprite, tint blue)
│ ├── Rigidbody2D (gravityScale=0, freezeRotationZ=✅, Continuous)
│ └── CapsuleCollider2D (layer=Player, tag=Thief)
│
└── UI_Canvas (Canvas — Screen Space Overlay)
├── InteractionPromptText (TMP_Text — wired to InteractionController.promptLabel) ✅
├── AlarmIndicator ⚠️ (`AlarmIndicator.cs` exists; scene object wiring pending verification)
├── TrustLabel ⚠️ (`TrustDisplay.cs` exists; scene object wiring pending verification)
└── MoleActionPanel ⚠️ (`MoleActionPanel.cs` + Mole wrappers exist; button binding/targets pending verification)

```

> **Legend:** ✅ = implemented and verified | ⚠️ = implemented in scripts, scene setup/verification pending | 🔲 = not yet created

#### Setting up each PartitionController

1. Create an empty `GameObject` as a child of a room root, named `Partition_<X>`.
2. Add **BoxCollider2D** → set **Is Trigger = ✅**. Size to cover the partition sub-area.
3. Add **PartitionController** component.
4. In the Inspector, assign:
   - **Partition Lights** (`Light2D[]`): drag in the ceiling `Light2D`(s) for this sub-area.
   - **Dark Overlay** (`SpriteRenderer`): drag in the black-tint sprite child (disabled by default).
   - **Lights Are Malfunctioning** (`bool`): leave unchecked for normal partitions; check to test malfunction feedback.
   - **Light Disable Duration**: `10` (seconds — spec default).

#### Guard patrol setup inside a room

1. Place the `Guard.prefab` inside the room hierarchy.
2. Create two or more empty GameObjects as children — name them `WP_0`, `WP_1`, etc.
3. On the **GuardAI** component, drag the waypoint Transforms into the `waypoints[]` array.
4. Confirm **Layer** = `Guard` and **Tag** = `Guard`.

#### Partition-scoped knockout test checklist

| Step | Action                                                              | Expected result                                                                 |
| ---- | ------------------------------------------------------------------- | ------------------------------------------------------------------------------- |
| 1    | Enter `Partition_A` of `Room_GuardRoom` with the Thief              | Console: `[KnockoutController] Conditions not met — IsDark=False, GuardCount=X` |
| 2    | Switch to Mole (Tab) → click Disable Lights (targets `Partition_A`) | Partition goes dark; `IsDark = true`; Trust → `95`                              |
| 3    | Switch back to Thief; only 1 guard in the same partition            | `CanKnockout()` returns `true`                                                  |
| 4    | Press Space                                                         | Guard's `GuardAI.enabled = false`; Thief state resets to Normal                 |
| 5    | Have 2 guards in the same partition → Press Space                   | Nothing — `CanKnockout()` returns false (`GuardCount=2`)                        |
| 6    | Disable lights on a `lightsAreMalfunctioning = true` partition      | Malfunction logged; Trust → `75` (−25)                                          |
| 7    | Walk Thief into a `LaserTrap`                                       | All guards sprint to trap position for 3s; Trust unchanged                      |
| 8    | Mole click Raise Alarm                                              | All guards sprint to chosen position for 3s; Trust → `60` (−15)                 |

#### MoleScene hierarchy (admin console)

```

MoleScene (scene root)
├── PlayerManager (PlayerManager.cs — Tab key, changeCharacter() button) ✅
├── LightManager (LightManager.cs — global Light2D intensity) ✅
│
├── AdminConsole (Canvas — Screen Space Overlay) ✅
│ ├── RoomButtonPanel (CameraManager.cs — fade-in/out panel)
│ │ ├── RoomBtn_0 (roomCameraButton.prefab — ButtonCamera.cs, green=active)
│ │ ├── RoomBtn_1
│ │ └── ...
│ ├── CharacterSwitchBtn (ButtonChangeCharacter.cs — red=Thief, green=Mole)
│ └── MoleActionPanel ⚠️ (MoleActionPanel.cs script done — scene button wiring pending)
│ ├── Btn_DisableCamera ⚠️ (On Click → MoleActionPanel.OnDisableCameraClicked / Mole.DisableCameraInCurrentRoom)
│ ├── Btn_DisableLights ⚠️ (On Click → MoleActionPanel.OnDisableLightsClicked / Mole.DisableLightsInCurrentRoom)
│ ├── Btn_OrderGuard ⚠️ (On Click → MoleActionPanel.OnOrderGuardClicked / Mole.OrderGuardInCurrentRoom)
│ └── Btn_RaiseAlarm ⚠️ (On Click → MoleActionPanel.OnRaiseAlarmClicked / Mole.RaiseAlarmInCurrentRoom)
│
├── Mole (Mole.cs — setUp/block + action methods) ✅
│ └── associatedMoleObjects: [AdminConsole]
│
├── RoomsManager (RoomsManager.cs — `GetCurrentRoom()` implemented ✅) ⚠️ (Room references pending scene wiring)
│ ├── Room_0 (Room.cs + CinemachineVirtualCamera child + RoomCamera/Partitions/Guards fields ✅) ⚠️ (Inspector assignment pending)
│ ├── Room_1 (Room.cs + CinemachineVirtualCamera child + RoomCamera/Partitions/Guards fields ✅) ⚠️ (Inspector assignment pending)
│ └── ...
│
└── CinemachineBrain (on Main Camera — drives virtual camera switching) ✅

```

---

## 7.6 Floor1 Scene — Camera & Room Switching Setup (Unity Editor Steps) ⚠️ PENDING

This section is the authoritative step-by-step guide for wiring the Cinemachine room-camera system in `Floor1.unity` so that:

- The game opens zoomed in on **Room_EntryHall** only.
- The **Cameras** button panel switches the Mole's view between rooms.

All scripts (`RoomsManager`, `CameraManager`, `ButtonCamera`, `Room`) are complete and compile-error-free. Only the scene is pending.

---

### Prerequisites — confirm before starting

- `Floor1.unity` is open in the Unity Editor.
- The hierarchy already has `Room_EntryHall` and any other Room GameObjects.
- `RoomsManager` and `CameraManager` GameObjects are in the scene (under `Managers` or directly in the root).
- A **Canvas** exists for the Mole's admin UI panel.
- The `Main Camera` is in the scene.

---

### Step A — Add CinemachineBrain to the Main Camera

1. In the **Hierarchy**, select **Main Camera**.
2. In the **Inspector**, click **Add Component** → search for `Cinemachine Brain` → add it.
3. Leave all defaults:
   - **Update Method:** Smart Update
   - **Default Blend:** Cut (0 s) — gives instant room switching with no blend animation.
4. Confirm the Main Camera's **Projection** is **Orthographic** (required for 2D top-down).

> ✅ **Checkpoint A** — `Main Camera` has a `CinemachineBrain` component. No errors in Console.

---

### Step B — Add a CinemachineVirtualCamera child to each Room

Do this for **every** Room GameObject in the scene (`Room_EntryHall`, etc.).

1. Select `Room_EntryHall` in the Hierarchy.
2. Right-click → **Create Empty** → name it `VCam_EntryHall`.
3. In the Inspector → **Add Component** → `CinemachineVirtualCamera`.
4. Set the following on the virtual camera:

   | Field                        | Value                                                          |
   | ---------------------------- | -------------------------------------------------------------- |
   | **Priority**                 | `0` (RoomsManager sets it to 10 at runtime when active)        |
   | **Follow**                   | _None_ (static overhead view — we don't follow the Thief here) |
   | **Look At**                  | _None_                                                         |
   | **Body** → Transposer        | Remove it (click the gear on Body → Remove)                    |
   | **Aim** → Do Nothing         | Set Aim to **Do Nothing**                                      |
   | **Lens → Orthographic Size** | Tune to frame the room; start with `6` and adjust in Play mode |

5. **Position** `VCam_EntryHall` in the Scene so its transform is centred above `Room_EntryHall` at the correct Z depth (e.g. `z = -10` to match the Main Camera's Z).
6. Repeat steps 1–5 for every other Room, naming each vcam `VCam_<RoomName>`.

> **Why no Follow target?** The Mole admin view is a fixed overhead camera per room — not a tracking camera. Leaving Follow empty means the vcam sits at its own transform position, which you position to frame the room.

> ✅ **Checkpoint B** — Each Room has one `CinemachineVirtualCamera` child. Selecting a vcam in the Scene view shows its framing. All priorities are `0` in the Inspector.

---

### Step C — Add the Room component and wire Inspector fields

The `Room.cs` script on each Room GameObject gives `RoomsManager` access to the vcam, security camera, partitions, and guards for that room.

1. Select `Room_EntryHall`.
2. **Add Component** → `Room` (under `TheMole.Miscellaneous`).
3. In the Inspector, wire:

   | Field           | What to drag in                                                                                                                               |
   | --------------- | --------------------------------------------------------------------------------------------------------------------------------------------- |
   | **Room Camera** | The `CameraInRoom` component from the security camera GameObject inside this room (or leave None if there is no security camera in this room) |
   | **Partitions**  | All `PartitionController` GameObjects that are children of this room                                                                          |
   | **Guards**      | All `GuardAI` GameObjects patrolling this room                                                                                                |

4. The `Camera` property (the vcam) is filled automatically by `Room.Awake()` via `GetComponentInChildren<CinemachineVirtualCamera>()` — **you do not need to assign it manually** as long as `VCam_<RoomName>` is a direct or indirect child of the Room.
5. Repeat for every Room.

> ✅ **Checkpoint C** — Each Room GameObject has the `Room` component with its fields assigned. `Room.Camera` will be set automatically on Play.

---

### Step D — Set up RoomsManager

1. In the Hierarchy, find or create a `RoomsManager` GameObject (place it under `Managers`).
2. Add the **RoomsManager** component if missing.
3. **Make all Room GameObjects children of `RoomsManager`** — this is how `RoomsManager.Start()` discovers rooms via `GetComponentsInChildren<Room>()`.

   ```
   RoomsManager (GameObject)
   ├── Room_EntryHall  ← Room component + VCam child
   ├── Room_GuardRoom  ← Room component + VCam child
   └── Room_Exit       ← Room component + VCam child
   ```

4. The **order** of Room children determines index: the **first child is index 0** and will be the startup room. Make sure `Room_EntryHall` is the **first child** of `RoomsManager`.

   To reorder: drag Room GameObjects in the Hierarchy so `Room_EntryHall` appears at the top.

5. In the Inspector on `RoomsManager`, the serialised `rooms` list and `currentRoomIndex` fields are informational — they are populated at runtime. You do not need to assign them manually.

> ✅ **Checkpoint D** — `RoomsManager` is in the scene and all Room GOs are its direct children with `Room_EntryHall` first. Press **Play**: the Console should show `[RoomsManager] Startup room: 'Room_EntryHall' (total rooms: N).` and the Main Camera should zoom to `Room_EntryHall`.

---

### Step E — Create the Camera-switching UI buttons

The Mole uses a panel of `ButtonCamera` buttons — one per room — to switch the view.

#### E.1 — Create the panel GameObject

1. Inside the Mole's admin **Canvas**, create an empty `GameObject` named `CameraButtonPanel`.
2. Add a **`CameraManager`** component to `CameraButtonPanel`.
3. Add a **`CanvasGroup`** component to `CameraButtonPanel` (required for the fade animation in `CameraManager.appearDisappear()`).

#### E.2 — Create one button per room

For each room (e.g. 2 rooms = 2 buttons):

1. Right-click `CameraButtonPanel` → **UI** → **Button - TextMeshPro** → name it `RoomBtn_0`, `RoomBtn_1`, etc.
2. On each button's root GameObject, add the **`ButtonCamera`** component.
3. `ButtonCamera.Awake()` auto-assigns the `Image` and `Button` references — nothing to wire manually.
4. Leave **Index Of Room** at `0` for all buttons; `CameraManager.Start()` assigns the correct index automatically based on child order.

> **Important — child order matters:** `CameraManager` maps button index to room index by the child position of `ButtonCamera` children inside `CameraButtonPanel`. Button 0 (first child) → Room 0 (`Room_EntryHall`). Keep them in the same order as the rooms under `RoomsManager`.

#### E.3 — Wire CameraManager references

1. Select `CameraButtonPanel`.
2. In the Inspector on `CameraManager`:
   - **Rooms Manager**: drag the `RoomsManager` GameObject here (or leave empty — it is found automatically via `FindAnyObjectByType` at Start).
   - **Buttons**: leave empty — populated automatically from children.

> ✅ **Checkpoint E** — Press **Play**. The Console shows `[CameraManager] Initialized with N mapped buttons. Active index: 0.`. The first button is highlighted green. Clicking any button prints `[CameraManager] Camera button clicked: ...` and `[RoomsManager] Switching to room index N: ...`. The Main Camera instantly cuts to that room's vcam.

---

### Step F — Wire the "Cameras" toggle button

The existing `ButtonChangeCharacter` (the red/green Thief↔Mole toggle) calls `PlayerManager.changeCharacter()`. The **Cameras** button is a _separate_ button that shows/hides the `CameraButtonPanel`.

1. Find or create a `Button` named `Btn_Cameras` in the Mole's admin Canvas.
2. In its **On Click ()** list:
   - Click **+** → drag `CameraButtonPanel` into the object slot.
   - From the function dropdown choose **CameraManager → activateShowing ()**.
3. This fades the panel in (if hidden) or out (if visible).

> ✅ **Checkpoint F** — In Play mode, pressing the **Cameras** button fades the room-button panel in and out. Clicking a room button switches the camera view.

---

### Step G — Verify the full flow end-to-end

1. Press **Play**.
2. **Starting view:** Main Camera is zoomed in on `Room_EntryHall` only. Console: `[RoomsManager] Startup room: 'Room_EntryHall'`.
3. **Switch to Mole:** Press Tab (or click the red/green button). Console: `[PlayerManager] Active character set to: Mole`.
4. **Open camera panel:** Click the **Cameras** button. The panel fades in.
5. **Switch room:** Click `RoomBtn_1`. Console: `[CameraManager] Camera button clicked: RoomBtn_1, room index: 1` → `[RoomsManager] Switching to room index 1: Room_GuardRoom` → camera cuts instantly.
6. **Switch back:** Click `RoomBtn_0`. Camera returns to `Room_EntryHall`.
7. **Close panel:** Click **Cameras** again. Panel fades out.

> ✅ **Full camera-switching checkpoint** — All steps above pass with no Console errors. The Mole can freely cycle between all rooms via the button panel.

---

### Troubleshooting quick-reference

| Symptom                                   | Cause                                              | Fix                                                                                                      |
| ----------------------------------------- | -------------------------------------------------- | -------------------------------------------------------------------------------------------------------- |
| Camera stays on full floor view           | `Main Camera` has no `CinemachineBrain`            | Add `CinemachineBrain` to Main Camera (Step A)                                                           |
| Camera stays on full floor view           | No vcam has Priority > 0 on startup                | Confirm `Room_EntryHall` is first child of `RoomsManager`; check logs for `[RoomsManager] Startup room:` |
| `[RoomsManager] No Room components found` | Room GOs are not children of `RoomsManager`        | Reparent Room GOs under `RoomsManager` (Step D)                                                          |
| Room vcam not found                       | `VCam_<Room>` is not a child of the Room GO        | Make `VCam_<Room>` a child of its Room (Step B)                                                          |
| Button click does nothing                 | `CameraManager` not on `CameraButtonPanel`         | Add `CameraManager` component to panel GO (Step E.1)                                                     |
| Button click does nothing                 | `ButtonCamera` component missing from button GO    | Add `ButtonCamera` to each button (Step E.2)                                                             |
| Button click does nothing                 | `RoomsManager` not found                           | Drag `RoomsManager` into `CameraManager.roomsManager` field or confirm it's in the scene                 |
| Character not switching                   | `PlayerManager` not in scene                       | Add `PlayerManager` component to a `Managers` GameObject                                                 |
| Character not switching                   | `ButtonChangeCharacter` can't find `PlayerManager` | Drag `PlayerManager` into the `Player Manager` field on `ButtonChangeCharacter`                          |

---

### 7.7 Fix: Dark Rooms on Camera Switch & MoleActionPanel Wiring ⚠️ PENDING

Both issues are **pure Unity editor / Inspector fixes** — all C# code is already correct.

---

#### Issue A — Rooms 3 & 4 appear completely dark when Mole switches to them

**Primary root cause (confirmed in current codebase):** `Mole.cs` sets global light intensity for Mole mode via `intesityOfGlobal`, and it was `0f`. With global light at zero, any room that lacks strong local partition lights appears fully black when viewed by Mole cameras.

**Code fix applied:** `Assets/Scripts/Player/Mole.cs` now uses a configurable Inspector value:

- `moleGlobalLightIntensity` (Range `0..1`, default `0.25`)
- `intesityOfGlobal = Mathf.Clamp01(moleGlobalLightIntensity)` in `Awake()`

This preserves the dim Mole aesthetic without collapsing visibility to pure black.

**Secondary root cause:** Sprites in `Room_GuardRoom_B` and `Room_Exit` are on a sorting layer that is not included in your `Global Light 2D -> Target Sorting Layers`. In URP 14 (Unity 2022.3), Lights 2D only affect sprites on targeted sorting layers.

**Other common causes (same visual symptom):**

- Those room objects are on a **GameObject Layer** excluded by `Main Camera -> Culling Mask`.
- Those room sprites use an unlit/incompatible material while other rooms use lit sprite materials.
- The active URP renderer is not the intended 2D Renderer Data.
- The room's `PartitionController.partitionLights[]` references are missing (so that room has no active per-partition lights when global light is dimmed for Mole view).

##### Step H — Fix GlobalLight Target Sorting Layers

0. **First verify Mole global intensity is non-zero (new critical step):**
   - Select the `Mole` GameObject.
   - In Inspector, set `Mole (Script) -> Mole View Lighting -> Mole Global Light Intensity` to `0.2` to `0.35`.
   - Enter Play Mode and switch to Mole.
   - In Console (from `LightManager.changeIntensityGlobal`), confirm value is not `0`.

1. Select one sprite in `Room_EntryHall` (working room) and one in `Room_GuardRoom_B` (dark room).
2. In both sprites, note:
   - `Sprite Renderer -> Sorting Layer`
   - `Sprite Renderer -> Material`
3. Select the `GlobalLight` object and open `Light 2D -> Target Sorting Layers`.
4. Add the dark-room sorting layers (or set to **Everything** temporarily for diagnosis).
5. Enter Play Mode and switch to camera 3/4.
6. If fixed, keep explicit layer selection (recommended) or leave **Everything** for faster setup.

> Unity URP reference (2022.3 / URP 14): **"Lights only light up the Sprites on their targeted sorting layers."**

##### Step H.1 — 30-second culling-mask check (important)

1. Select `Main Camera` (the one with `CinemachineBrain`).
2. Inspector -> **Camera -> Culling Mask**.
3. Ensure the GameObject layers used by room 3/4 tilemaps/sprites are included (or set to **Everything** to test).
4. Re-test camera buttons 3 and 4.

If scene objects become visible after enabling culling layers, this was not a lighting issue — it was a camera layer-filter issue.

##### Step H.2 — Material/shader parity check

1. Compare a visible sprite (room 1/2) and an invisible/dark sprite (room 3/4).
2. Verify both use equivalent URP sprite material/shader setup.
3. For lit workflows, use `Sprite-Lit-Default` compatible material setup consistently.
4. As a quick test, temporarily assign the exact same material from a working-room sprite onto one dark-room sprite.

If that single sprite appears, the issue is material/shader mismatch in room 3/4 assets.

##### Step H.3 — Confirm URP 2D renderer is active

1. Open `Project Settings -> Graphics` and check active URP pipeline asset.
2. Open the assigned URP asset and verify the renderer list includes your 2D renderer.
3. Ensure the active renderer for this scene/camera path is your intended **2D Renderer Data**.

If a non-2D renderer is active unexpectedly, 2D Light behavior can appear broken or inconsistent.

##### Step H.4 — Verify partition light wiring in dark rooms (project-specific)

1. In the Hierarchy, open `Room_GuardRoom_B` and `Room_Exit`.
2. Select each partition object with `PartitionController`.
3. In Inspector, verify `partitionLights` array has at least one `Light2D` reference.
4. Compare with a working room partition (`Room_EntryHall` / `Room_GuardRoom_A`) and mirror the same setup.
5. Enter Play Mode and switch cameras again.

If a partition has no assigned lights, that partition can appear fully dark when Mole mode reduces global intensity.

##### Step H.5 — Fast isolate test (2 minutes)

Use this exact order to isolate the true cause quickly:

1. Set `Mole Global Light Intensity = 0.3` and test camera 3/4.
2. If fixed immediately: root cause was global intensity `0`.
3. If still dark: set `Global Light 2D -> Target Sorting Layers = Everything` and retest.
4. If still dark: set `Main Camera -> Culling Mask = Everything` and retest.
5. If still dark: copy material from visible room sprite to one dark-room sprite and retest.

Stop at the first step that restores visibility, then revert temporary broad settings (`Everything`) back to explicit project-safe values.

##### Step I — Optional: per-room Point / Spot lights

If you want individual rooms to have distinct light levels (different brightness or colour):

1. Add a child `Light 2D` (type: **Point** or **Global**) to each room's root GO.
2. Set its `Target Sorting Layers` to the same layers as the GlobalLight.
3. Adjust `Intensity` and `Inner/Outer Radius` per room.
4. `LightManager.changeIntensityGlobal(float)` only touches the single `Light2D global` reference — assign the appropriate room light to that field if you want character-switching to dim/brighten per-room lights.

---

#### Issue B — MoleActionPanel buttons not acting on the focused room

**Code status:** `MoleActionPanel.cs` is already correct. All four methods call `roomsManager.GetCurrentRoom()`, which returns whichever room was last activated via `RoomsManager.setRoom(i)`. The only missing step is Inspector wiring.

**Key change also applied:** `OnDisableLightsClicked()` now iterates **all** partitions in the room (previously only `Partitions[0]`), and `OnRaiseAlarmClicked()` has null-safety and a `Debug.Log` matching the other three methods.

##### Step J — Wire MoleActionPanel Inspector fields

1. Select the **`MoleActionPanel`** GameObject in the Hierarchy.
2. In the **Inspector → MoleActionPanel** component:
   | Field | Drag from Hierarchy |
   |-------|-------------------|
   | `Mole` | The `Mole` GameObject |
   | `Rooms Manager` | The `RoomsManager` GameObject |
3. If either field shows `None (...)`, Unity will log `[MoleActionPanel] … no current room.` warnings in the Console — use those as your diagnostic signal.

##### Step K — Wire button OnClick events

For each of the four action buttons (`Btn_DisableCamera`, `Btn_DisableLights`, `Btn_OrderGuard`, `Btn_RaiseAlarm`):

1. Select the button GameObject.
2. Inspector → **`Button → On Click ()`** → click **`+`**.
3. Drag the **`MoleActionPanel`** GO into the object slot.
4. From the function dropdown select:
   | Button | Function |
   |--------|----------|
   | `Btn_DisableCamera` | `MoleActionPanel.OnDisableCameraClicked` |
   | `Btn_DisableLights` | `MoleActionPanel.OnDisableLightsClicked` |
   | `Btn_OrderGuard` | `MoleActionPanel.OnOrderGuardClicked` |
   | `Btn_RaiseAlarm` | `MoleActionPanel.OnRaiseAlarmClicked` |

##### Step L — Confirm Room field assignments

Each `Room` GO (children of `RoomsManager`) needs its **own fields wired** — `MoleActionPanel` reads these at runtime:

| Room field    | What to assign                                                                        |
| ------------- | ------------------------------------------------------------------------------------- |
| `Room Camera` | The `CameraInRoom` component in that room (security camera, NOT the Cinemachine vcam) |
| `Partitions`  | All `PartitionController` child GOs in that room                                      |
| `Guards`      | All `GuardAI` GOs patrolling that room                                                |

If a room has no security camera, `OnDisableCameraClicked` will log `DisableCamera targeting room '…'` but `mole.DisableCamera(null)` will no-op gracefully.

##### Runtime diagnostics

Click a button in Play Mode and watch the **Console**:

| Log message                                                             | Meaning                                           |
| ----------------------------------------------------------------------- | ------------------------------------------------- |
| `[MoleActionPanel] DisableCamera targeting room 'Room_GuardRoom_B'.`    | ✅ Correct room targeted                          |
| `[MoleActionPanel] DisableCamera: no current room.`                     | `roomsManager` field not assigned in Inspector    |
| `[MoleActionPanel] DisableLights: room 'X' has no partitions assigned.` | `Room.Partitions[]` array not wired for that room |
| `[MoleActionPanel] OrderGuard: room 'X' has no guards assigned.`        | `Room.Guards[]` array not wired for that room     |

---

### 7.7 Troubleshooting additions

Add these rows to the troubleshooting table in [§ 7.6](#76-scene-wiring-cinemachine-room-switching):

| Symptom                              | Cause                                                                  | Fix                                                                                                |
| ------------------------------------ | ---------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| Rooms 3 & 4 fully black in Mole view | `Mole` global light intensity configured as `0`                        | Set `Mole Global Light Intensity` to `0.2-0.35` in `Mole` Inspector (Step H.0)                     |
| Rooms 3 & 4 completely dark          | `Global Light 2D` target sorting layers exclude room 3/4 sprites       | Add those sorting layers (or set **Everything** to verify), then narrow back (Step H)              |
| Rooms dark after switching cameras   | `Main Camera` culling mask excludes room 3/4 GameObject layers         | Select `Main Camera` → include those layers in **Culling Mask** (Step H.1)                         |
| Rooms dark after switching cameras   | Room 3/4 sprites use incompatible/unlit material setup                 | Match material/shader with a working room sprite (Step H.2)                                        |
| Rooms dark only in Mole view         | `PartitionController.partitionLights[]` missing in room 3/4 partitions | Assign per-partition `Light2D` references in each dark-room partition (Step H.4)                   |
| Action buttons do nothing            | `MoleActionPanel.mole` or `.roomsManager` not assigned                 | Drag references into `MoleActionPanel` Inspector fields (Step J)                                   |
| Actions always target room 0         | `RoomsManager.setRoom()` not called on camera-button click             | Confirm `CameraManager.roomsManager` is assigned and button `OnClick` is wired via `CameraManager` |
| "no partitions assigned" warning     | `Room.Partitions[]` array empty in Inspector                           | Assign all `PartitionController` children to `Room.Partitions[]` (Step L)                          |

---

## 7.8 Guard Navigation & Thief-Caught Resolution (Unity Editor Setup) ⚠️ PENDING

This section covers two scenarios introduced in this update:

1. **Guard navigation with wall awareness** — guards now use 5-ray wall-avoidance steering so they navigate around corners rather than walking straight through walls.
2. **Thief-caught resolution** — when a guard spots the thief, all guards converge; then the outcome is either a `KnockoutWindow` (1 guard in partition → Space to knock out) or an immediate game-over (>1 guard).

### Code changes summary (already applied)

| File                                       | What changed                                                                                                                                                                                                                                           |
| ------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `GuardAI.cs`                               | Added `ChaseThief` state, `StartChasingThief(Vector2)`, `ChaseThiefBehavior()`, `ApplyWallAvoidance(Vector2)`. Wall-avoidance applied to Patrol, Investigate, AlarmResponse, and ChaseThief movement.                                                  |
| `GameManager.cs`                           | `OnThiefCaught(Vector2)` overload dispatches `StartChasingThief` to all guards, snapshots whether knockout-escape is valid at catch time (`CurrentPartition` exists and `GuardCount == 1`), then resolves after 2s. `OnThiefCaughtGameOver()` added.   |
| `ThiefController.cs`                       | `OnCaught()` now calls `GameManager.OnThiefCaught(transform.position)` (passes world position).                                                                                                                                                        |
| `KnockoutController.cs`                    | `TryKnockout()` checks `GuardCount > 1` first. During `KnockoutWindow`, if exactly 1 guard is present, knockout succeeds even if lights are on; success restarts floor. Normal stealth knockout still uses `CanKnockout()` (dark + exactly one guard). |
| `PartitionController.cs`                   | `OnTriggerExit2D` now clears thief partition only if `KnockoutController.CurrentPartition == this`, preventing stale-exit events from nulling the active partition during boundary transitions.                                                        |
| `GameOverMenu.cs` + `CompleteFloorMenu.cs` | `ReturnMainMenu()` now tries serialized `mainMenuSceneName` first (`Application.CanStreamedLevelBeLoaded`) and falls back to build index `0`, with explicit error log if neither is valid.                                                             |

---

### Prerequisites — confirm before starting

- `Floor1.unity` open in Unity Editor.
- At least two `PartitionController` GameObjects exist as children of a room, each with a `BoxCollider2D` trigger sized to cover its partition area.
- At least one `GuardAI` GameObject is placed with `waypoints[]` assigned.
- `GameManager`, `AlarmManager`, `TrustManager` singletons exist in the scene.

---

### Part A — Wire `obstacleLayer` on every Guard (wall avoidance prerequisite)

Wall avoidance casts rays against `obstacleLayer`. If this layer mask is empty, guards still move but will clip through walls.

**Step A1.** In the **Hierarchy**, select every `Guard` GameObject (or open `Assets/Prefabs/Guard.prefab`).

**Step A2.** In the **Inspector**, find the `GuardAI` component → **Detection** header → **Obstacle Layer** field.

**Step A3.** Click the drop-down and tick the **Walls** layer (the layer your wall tilemaps / colliders are on).

> ⚠️ If you don't have a dedicated `Walls` layer yet:
>
> - Edit → Project Settings → **Tags and Layers** → add `Walls` to a free user layer slot.
> - Select all wall Tilemap/collider GameObjects → set their **Layer** to `Walls`.

**Step A4.** In `GuardAI` Inspector, tune the new **Wall Avoidance** fields:

- `Steer Ray Length` = `1.2` (world units; raise to `1.5` for faster guards)
- `Steer Ray Angle` = `45` (degrees; lower for tighter turns)
- `Steer Force` = `2.5` (multiplier; raise if guards still clip corners)

**Step A5.** Press **Play**. Watch a guard approach a wall corner — it should curve around it rather than clip through. If it still clips, increase `Steer Force` or `Steer Ray Length`.

---

### Part B — Verify alarm dispatch reaches all guards

**Step B1.** With the scene in **Play** mode, trigger an alarm (e.g., walk the thief into a `LaserTrap`, or call `AlarmManager.Instance.RaiseAlarm(somePos)` from a debug button).

**Step B2.** In the **Console**, confirm you see:

```
[AlarmManager] Alarm raised at (x, y)
```

followed by one line per guard:

```
(no log — guards immediately enter AlarmResponse state and sprint)
```

**Step B3.** Watch all guards change their FOV cone to **red** and sprint toward the alarm source.

**Step B4.** If a guard does not respond:

- Confirm `AlarmManager.Instance` is non-null (check scene has an `AlarmManager` GameObject).
- Confirm `FindObjectsByType<GuardAI>` can find the guard — it must be active in the hierarchy.
- Confirm the guard's `GuardAI` component is enabled and not already in `ChaseThief` state from a prior frame.

---

### Part C — Verify "Order Guard" diverts a guard to a room

**Step C1.** In Play mode, press **Tab** to switch to Mole.

**Step C2.** Select a room via the room-camera buttons in the admin console.

**Step C3.** Click the **Order Guard** button (wired to `MoleActionPanel.OnOrderGuardClicked` or `Mole.OrderGuardInCurrentRoom`).

**Step C4.** In the **Console** confirm:

```
[GuardAI] (no log — guard enters Investigating state)
```

Watch the ordered guard's FOV cone turn **orange** and move toward the room's centre position (`Room.transform.position + orderGuardTargetOffset`).

**Step C5.** If no guard moves:

- Select the room's `Room` component → confirm `Guards[]` has at least one entry.
- Confirm `MoleActionPanel`'s `roomsManager` field is assigned in Inspector.
- Confirm `orderGuardTargetOffset` in `Mole` Inspector is (0, 0) or a sensible offset inside the room.

**Step C6.** Tune `GuardAI.InvestigateDuration` (Inspector) — default `10f` seconds before the guard returns to patrol.

---

### Part D — Set up the Thief-Caught convergence flow (scene wiring)

No new GameObjects are required. The flow is driven entirely by scripts, but you need these Inspector fields set correctly.

**Step D1.** Select the **GameManager** GameObject in the Hierarchy.

**Step D2.** Verify that `AlarmManager` and `TrustManager` GameObjects exist in the scene — `GameManager.OnThiefCaught(Vector2)` calls `AlarmManager.Instance?.ResetAlarm()`. If `AlarmManager.Instance` is null the call silently no-ops (harmless, but alarm state won't reset).

**Step D3.** Select the **Thief** (or `ThiefController`) GameObject.

**Step D4.** In the Inspector, confirm it has both:

- `ThiefController` component
- `KnockoutController` component

Both must be on the same GameObject (`KnockoutController` has `[RequireComponent(typeof(ThiefController))]`).

**Step D5.** Make sure `KnockoutController` is enabled at the start of play — it should not be disabled by default.

---

### Part E — Set up partition triggers for catch-time snapshot resolution

`GameManager.OnThiefCaught(Vector2)` now snapshots escape eligibility at catch time using `KnockoutController.CurrentPartition` and `GuardCount`. For this to work reliably:

**Step E1.** In the Hierarchy, locate the room(s) where the thief will be caught. Under each room, find (or create) `PartitionController` child GameObjects.

**Step E2.** For each `PartitionController`:

- Attach a **BoxCollider2D** → tick **Is Trigger**.
- Size the collider so it covers the partition area exactly.
- Set the GameObject's **Layer** to **Default** (or a custom `Partition` layer — just not `Walls`, to avoid blocking guard raycasts).

**Step E3.** Confirm `PartitionController.OnTriggerEnter2D` will fire for both `Guard` and `Thief` tags:

- Select the **Thief** GameObject → confirm **Tag** = `Thief`.
- Select each **Guard** GameObject → confirm **Tag** = `Guard`.

**Step E4.** In **Edit → Project Settings → Physics 2D**, verify that the layer your partition collider is on has collision enabled with both the `Player` layer and the `Guard` layer. If "Thief" is on the `Player` layer, that layer must intersect with the `Default` (or Partition) layer.

---

### Part F — Test the 1-guard knockout scenario

**Step F1.** Place exactly **1** guard inside (or near) the partition where the thief will be caught.

**Step F2.** Press **Play**. Move the thief into the guard's FOV.

**Step F3.** In the **Console** you should see:

```
[GuardAI] Thief detected!
[GameManager] Thief caught at (x, y) — dispatching all guards.
```

**Step F4.** After **2 seconds**, the console should log:

```
[GameManager] Catch resolution armed. EscapeAvailable=True.
```

**Step F5.** Press **Space** during `KnockoutWindow`. The guard's `GuardAI` component is disabled (guard stops in place). The console logs:

```
[KnockoutController] Guard knocked out in partition 'PartitionName'.
```

**Step F6.** The floor restarts immediately after successful knockout in `KnockoutWindow` (this is intentional for the thief-caught recovery loop).

> 🔧 **If "KnockoutWindow opened" never logs:**
>
> - Confirm the partition trigger fires for the Thief (Step E3 Physics 2D matrix).
> - Confirm the thief had an active partition at the instant of catch (`CurrentPartition` must be non-null).
> - Verify adjacent partitions do not incorrectly clear active partition on border crossing (fixed by `OnTriggerExit2D` guard in `PartitionController`).

---

### Part G — Test the >1 guard game-over scenario

**Step G1.** Place **2 or more** guards near the thief's position.

**Step G2.** Press **Play**. Let one guard detect the thief (or trigger via a laser trap + all guards converge).

**Step G3.** After **2 seconds**, console should log:

```
[GameManager] Thief cornered by multiple guards — GAME OVER.
```

**Step G4.** If `GameOverMenu` is wired, that menu opens. If not, the scene reloads as fallback.

**Step G5.** Verify the game-over UI remains visible even when gameplay is paused (`Time.timeScale = 0`):

- Select the GameOver canvas root (the object containing `GameOverMenu` + `CanvasGroup`).
- Confirm `CanvasGroup.alpha` is not locked at `0` after game over triggers.
- Confirm `CanvasGroup.blocksRaycasts = true` and `CanvasGroup.interactable = true` once open.

**Step G6.** If menu is still not visible, check two common causes:

- `GameOverMenu` object starts inactive and is not found at runtime.
- UI fade uses scaled time (`Time.deltaTime`) while `Time.timeScale` is `0`.

Both are now handled in code (`GameManager` inactive-object lookup + `GameOverMenu` unscaled fade).

> 🔧 **If the scene reloads before the 2-second wait:**
>
> - The old `OnThiefCaught()` (no-argument overload) is being called instead of the new `OnThiefCaught(Vector2)`. Ensure `ThiefController.OnCaught()` compiles against the updated `GameManager`.
> - Re-open Unity so it recompiles the updated scripts.

---

### Part H — Validate automatic multi-guard game-over in KnockoutWindow

**Step H1.** Set up a scene with 2 guards in the same partition as the thief.

**Step H2.** Press **Play** and let the thief be caught.

**Step H3.** Do **not** press Space. Keep observing.

**Step H4.** If guard count in the current partition becomes `>1` during `KnockoutWindow`, console should log:

```
[KnockoutController] 2 guards present in KnockoutWindow — auto game over.
[GameManager] Thief cornered by multiple guards — GAME OVER.
```

`GameOverMenu` must open immediately without requiring keyboard input.

**Step H5.** Optional regression check:

- Press Space in the same situation; game-over should remain consistent (no duplicate flow).

**Step H6.** While the menu is open, verify gameplay is paused:

- Thief and guards stop moving.
- UI buttons on the menu remain clickable.
- No additional catch/restart loop is triggered until a menu button is pressed.

---

### Part I — Fix warning: "There are 2 event systems in the scene"

Unity 2022.3 expects only one active `EventSystem` at runtime. This project now enforces that automatically in `GameManager.EnsureSingleEventSystem()`.

**Step I1.** Confirm each gameplay scene has exactly one authored `EventSystem`:

- `Assets/Scenes/Floor1.unity` → one `EventSystem`
- `Assets/Scenes/MoleScene.unity` → one `EventSystem`
- `Assets/Scenes/MenuBuilding.unity` → one `EventSystem`

**Step I2.** Open `GameManager.cs` and verify these hooks exist:

- `Awake()` calls `EnsureSingleEventSystem()`
- `OnEnable()` subscribes to `SceneManager.sceneLoaded`
- `OnSceneLoaded(...)` calls `EnsureSingleEventSystem()`

**Step I3.** Enter Play mode in `Floor1.unity`, get caught, and let the scene restart.

**Step I4.** Confirm warning no longer appears:

```
There are 2 event systems in the scene...
```

If duplicates are detected, Console should instead show:

```
[GameManager] Destroying duplicate EventSystem on '...'
```

**Step I5.** If warning still appears, inspect `DontDestroyOnLoad` roots:

- Ensure no `EventSystem` is parented under persistent roots.
- Keep `AudioManager` prefab root limited to audio components only.
- Do not instantiate additional UI prefabs that include an `EventSystem` during restart.

---

### Part J — Unity 2022.3.62f3 checklist for invisible GameOver menu (additional editor actions)

Use this when the thief is caught by multiple guards and game-over appears to "not show".

**Step J1. Open scene and locate UI roots**

1. Open `Assets/Scenes/Floor1.unity`.
2. In Hierarchy, locate the GameOver UI root object (the one with `GameOverMenu.cs`).
3. Select `GameManager` and keep Inspector visible.

**Step J2. Verify serialized references on GameManager**

1. In `GameManager` Inspector, confirm `Complete Menu` and `Game Over Menu` fields are assigned.
2. If missing, drag the corresponding scene objects into these fields.
3. Save scene (`Ctrl+S`).

**Step J3. Verify GameOver CanvasGroup setup**

1. Select GameOver menu root object.
2. Confirm `CanvasGroup` component exists.
3. Recommended initial values:
   - `Alpha = 0`
   - `Interactable = false`
   - `Block Raycasts = false`
4. Confirm render order is above gameplay HUD (Canvas sorting/layer order).

**Step J4. Verify EventSystem availability**

1. Ensure exactly one active `EventSystem` exists at runtime.
2. Enter Play mode and check Console for duplicate-system warnings.
3. If duplicates appear, remove extra authored EventSystems from the scene.

**Step J5. Reproduce the multi-guard catch**

1. Place at least 2 guards with overlapping detection on the thief.
2. Enter Play mode.
3. Trigger detection and wait for game-over resolution.
4. Confirm Console contains:

```
[GameManager] Thief cornered by multiple guards — GAME OVER.
```

**Step J6. Validate paused-time UI animation behavior**

1. While game-over is open, confirm `Time.timeScale` is `0` (optional via debug inspector/log).
2. Confirm menu still fades/appears and becomes interactable.
3. Click Return/Main Menu button to confirm input works while paused.

**Step J7. Regression checks (must pass)**

1. Single-guard catch still opens knockout window path.
2. `Space` with `GuardCount > 1` still forces immediate game-over.
3. Scene does not hard-reload unless menu is genuinely missing.

**Why these checks matter (Unity docs alignment):**

- `Time.timeScale = 0` pauses scaled time, including `WaitForSeconds` and time-dependent gameplay loops.
- UI fades that should continue during pause must use unscaled time (`Time.unscaledDeltaTime` or `WaitForSecondsRealtime`).
- `CanvasGroup` controls visibility and interactivity for the full menu hierarchy.

References (Unity 2022.3):

- `Time.timeScale`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Time-timeScale.html
- `Time.unscaledDeltaTime`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Time-unscaledDeltaTime.html
- `WaitForSecondsRealtime`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/WaitForSecondsRealtime.html
- Canvas Group manual: https://docs.unity3d.com/2022.3/Documentation/Manual/class-CanvasGroup.html

---

### Inspector tuning reference

| Field                          | Component            | Default | Notes                                                                 |
| ------------------------------ | -------------------- | ------- | --------------------------------------------------------------------- |
| `Steer Ray Length`             | `GuardAI`            | `1.2`   | Raise for tighter corridors where guards clip walls                   |
| `Steer Ray Angle`              | `GuardAI`            | `45°`   | Lowering makes guards try to squeeze through gaps less aggressively   |
| `Steer Force`                  | `GuardAI`            | `2.5`   | Higher = stronger push away from walls                                |
| `Obstacle Slide Force`         | `GuardAI`            | `1.2`   | Extra tangential push when direct path is blocked by a wall           |
| `guardSearchDuration`          | `AlarmManager`       | `3f`    | Seconds guards search at alarm source before resuming patrol          |
| `investigateDuration`          | `GuardAI`            | `10f`   | Seconds guard investigates ordered position                           |
| `waypointThreshold`            | `GuardAI`            | `0.2`   | Distance at which guard considers it has "arrived" at a target        |
| `moveSpeed`                    | `GuardAI`            | `3f`    | Base patrol speed; chase/alarm speed = `moveSpeed * 1.5`              |
| `minimumFacingSpeed`           | `GuardAI`            | `0.05`  | Prevents visual facing jitter when guard is blocked in place          |
| `patrolStuckDistanceThreshold` | `GuardAI`            | `0.35`  | Distance threshold used to detect patrol stuck state                  |
| `patrolStuckTimeout`           | `GuardAI`            | `0.75`  | Time before guard skips to next waypoint when stuck                   |
| `knockoutFallbackRadius`       | `KnockoutController` | `1.5`   | Caught-window fallback radius when partition reference is unavailable |

---

### Troubleshooting quick-reference

| Symptom                                                       | Likely cause                                                   | Fix                                                                                                                              |
| ------------------------------------------------------------- | -------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------- |
| Guards walk through walls                                     | `obstacleLayer` not set or `Walls` layer not assigned          | Assign `Walls` layer to `ObstacleLayer` in `GuardAI` Inspector (Step A2–A3)                                                      |
| Guards clip corners even with avoidance                       | `Steer Ray Length` too short or `Steer Force` too low          | Increase both in `GuardAI` Inspector (Step A4)                                                                                   |
| Guards don't respond to alarm                                 | `AlarmManager` not in scene, or guard GO is inactive           | Add `AlarmManager` singleton to scene; confirm guard GO is active (Step B4)                                                      |
| "Order Guard" does nothing                                    | `Room.Guards[]` empty, or `MoleActionPanel` not wired          | Assign guards to `Room.Guards[]`; wire `MoleActionPanel` Inspector refs (Step C5)                                                |
| KnockoutWindow never opens                                    | Partition trigger not firing for Thief tag                     | Check Physics 2D layer matrix (Step E4); confirm Thief tag is correct (Step E3)                                                  |
| Floor restarts before knockout prompt                         | Old `OnThiefCaught()` (no args) called instead of new overload | Recompile scripts; confirm `ThiefController.OnCaught()` calls `OnThiefCaught(transform.position)`                                |
| Space does nothing in KnockoutWindow                          | Guard hasn't entered the partition yet                         | Enlarge partition trigger or increase `steerForce` so guard converges inside bounds                                              |
| Space logs "not inside any partition" after being caught      | Partition reference dropped during caught flow                 | Use `KnockoutController` fallback path; verify `knockoutFallbackRadius`, Thief trigger overlaps, and `Guard` tags (Part O)       |
| Game-over fires on 1 guard                                    | Guard exited partition before resolution                       | Increase `waypointThreshold` slightly or check partition collider bounds                                                         |
| "There are 2 event systems in the scene" warning on restart   | Multiple active `EventSystem` objects during/after reload      | Keep one authored `EventSystem` per scene and rely on `GameManager.EnsureSingleEventSystem()` (Part I)                           |
| `Guard_D` / `Guard_I` flicker in place                        | Guard blocked near walls/partitions causing rapid facing flips | Keep `Obstacle Layer = Walls`, then tune `minimumFacingSpeed`, `patrolStuckDistanceThreshold`, and `patrolStuckTimeout` (Part K) |
| `LightManager.changeIntensityGlobal` NullReference on restart | `global` Light2D missing/unassigned in reloaded scene          | Assign a Global `Light2D`, keep `LightManager` active in scene, and verify fallback logs are absent (Part P)                     |

### Part J — Verify Return-to-Main-Menu buttons

`GameOverMenu.ReturnMainMenu()` and `CompleteFloorMenu.ReturnMainMenu()` now support scene-name-first loading with build-index fallback.

**Step J1.** In the Inspector for both menu scripts, set `Main Menu Scene Name` to your menu scene (for example: `MenuBuilding` or `MainMenu`).

**Step J2.** Open **File → Build Settings** and ensure that menu scene exists in the build list.

**Step J3.** Trigger `GameOverMenu` or `CompleteFloorMenu` in Play mode and click **Return Main Menu**.

**Expected:** The menu scene loads by name. If the name is invalid but build index `0` exists, index `0` loads. If neither is valid, console logs an explicit error.

### Part S — Multi-guard catch does not open Game Over (Unity 2022.3.62f3 checklist)

Use these exact steps when reproducing and validating the "caught by multiple guards" path.

**Step S1. Confirm scripts are recompiled after pull**

1. Open Unity and wait until compilation finishes (bottom-right spinner idle).
2. Open Console and clear all logs.
3. Press Play once, then stop, to ensure scene objects bind to updated assemblies.

**Step S2. Verify guard + thief tagging/layers**

1. Select each guard prefab instance used in the test.
2. Confirm tag is `Guard` and object is active.
3. Select thief object and confirm tag is `Thief` and object is active.
4. In `GuardAI`, confirm `playerLayer` includes the thief layer.

**Step S3. Verify partition coverage at catch point**

1. Select the partition where the test occurs.
2. Ensure `BoxCollider2D` is `Is Trigger = true` and fully covers the thief + both guards during detection.
3. Ensure this partition has `PartitionController` and is assigned in room setup.

**Step S4. Build the reproduction scenario**

1. Place thief in one partition.
2. Place at least 2 guards with overlapping FOV so they can detect at nearly the same time.
3. Enter Play mode and let guards detect the thief.

**Step S5. Expected runtime logs (must appear)**

1. First log should include:

   ```
   [GameManager] Catch resolution armed. EscapeAvailable=..., GuardCount=...
   ```

2. After about 2 real-time seconds (even if `Time.timeScale` is 0), one of these should appear:

   ```
   [GameManager] Catch resolution: X guards in partition — forcing game over.
   ```

   or

   ```
   [GameManager] Catch resolution: no single-guard knockout path available — game over.
   ```

3. Then game-over log:

   ```
   [GameManager] Thief cornered by multiple guards — GAME OVER.
   ```

**Step S6. Validate Game Over UI behaviour**

1. Confirm `GameOverMenu` canvas becomes visible.
2. Confirm UI is interactable (`CanvasGroup.interactable = true`, `blocksRaycasts = true` after open).
3. Confirm gameplay is paused (`Time.timeScale = 0`).

**Step S7. If "nothing happens" still occurs**

1. Check for compile errors preventing updated code from loading.
2. Confirm there is only one active `EventSystem` in scene during play.
3. Confirm `GameManager.gameOverMenu` is assigned, or that inactive lookup can still find it.
4. Re-open scene, save, and retest.

**Step S8. Regression checks**

1. Single-guard catch still allows knockout window path.
2. `Space` with 2+ guards still forces immediate game over from `KnockoutController`.
3. Return-to-main-menu from game-over still works.

**Why this fix works (Unity docs alignment)**

- Catch resolution now uses `WaitForSecondsRealtime`, so it continues on unscaled time.
- Unity documents that `WaitForSeconds` is paused when `Time.timeScale = 0`.
- `EventSystem` remains the UI event coordinator; duplicate active systems can break UI interaction.

References (Unity 2022.3):

- `WaitForSecondsRealtime`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/WaitForSecondsRealtime.html
- `Time.timeScale`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Time-timeScale.html
- Event System Manager: https://docs.unity3d.com/2022.3/Documentation/Manual/script-EventSystem.html

### Part K — Fix `Guard_D` / `Guard_I` flicker-in-place (Unity editor checklist)

The movement script now includes anti-jitter facing and patrol stuck recovery for blocked guards.

**Step K1.** Select `Guard_D` and `Guard_I` in `Floor1.unity`.

**Step K2.** In `GuardAI`, verify these values first:

- `Minimum Facing Speed` = `0.05`
- `Patrol Stuck Distance Threshold` = `0.35`
- `Patrol Stuck Timeout` = `0.75`

**Step K3.** Confirm `Obstacle Layer` includes only `Walls` (not partition triggers or UI layers).

**Step K4.** Expand each guard's parent patrol object (`GuardPatrol_D`, `GuardPatrol_I`) and confirm `WP_0..WP_3` are reachable points (not inside solid colliders).

**Step K5.** Press Play and observe:

- Guard no longer rapidly flips up/down while stationary.
- If blocked, guard recovers by switching patrol target after timeout.

**Step K6.** If one guard still stalls, slightly increase `Patrol Stuck Timeout` to `1.0` and/or set waypoints a bit farther from walls.

### Part L — Verify warning fixes

These warnings were addressed in code and should be gone after Unity recompiles scripts.

**Step L1.** Open Unity Console and clear old logs/warnings.

**Step L2.** Recompile scripts (save any script file or re-enter Play Mode).

**Step L3.** Confirm warning `CS0108` is gone:

```text
ThiefController.camera hides inherited member Component.camera
```

(`ThiefController` now uses `thiefCamera` instead of `camera`.)

**Step L4.** Confirm warning `CS0414` is gone:

```text
Mole.lightDisableDuration is assigned but its value is never used
```

(unused serialized field removed from `Mole`.)

### Part M — Return-main-menu default scene alignment

`EditorBuildSettings` currently lists `Assets/Scenes/MenuBuilding.unity` as build index `0`.

**Step M1.** In `GameOverMenu` and `CompleteFloorMenu`, keep `Main Menu Scene Name` set to `MenuBuilding` unless your menu scene is renamed.

**Step M2.** Verify the button `OnClick` entry calls `ReturnMainMenu()` on the active menu component in the scene.

**Step M3.** Play-test both flows:

- Trigger game over → click Return to Main Menu.
- Trigger floor complete → click Return to Main Menu.

Both should load `MenuBuilding` (or fallback to build index `0`).

### Part N — Validate alarm movement respects obstacles/partitions

The alarm flow still sends all guards to the alarm source, but movement now uses stronger obstacle-aware steering (`ApplyWallAvoidance` + `obstacleSlideForce`) and timeout fallback in AlarmResponse.

**Step N1.** Select each Guard (or open `Guard.prefab`) and verify these `GuardAI` fields:

- `Obstacle Layer` includes `Walls`.
- `Steer Ray Length` = `1.2-1.8`.
- `Steer Force` = `2.5-4.0`.
- `Obstacle Slide Force` = `1.2-2.0`.

**Step N2.** Verify wall objects actually participate in raycasts:

- Wall/tilemap collider GameObjects are on `Walls` layer.
- Physics 2D layer matrix allows `Guard` ↔ `Walls` collision.
- Partition trigger objects are **not** on `Walls` layer (keep partition trigger-only behavior).

**Step N3.** In Play Mode, trigger an alarm from multiple positions (laser trap and Mole-raised alarm).

**Step N4.** Observe expected behavior:

- Guards no longer jitter/run in-place against walls indefinitely.
- Guards slide along walls/corners and continue progressing.
- If completely blocked, they stop trying after search timeout and return to patrol.

**Step N5.** If a guard still appears to "blindly run":

- Increase `Steer Ray Length` by `+0.2`.
- Increase `Obstacle Slide Force` by `+0.2`.
- Move that guard's nearest waypoint at least `0.5-1.0` world units away from a wall corner.

### Part O — Fix caught-window Space knockout when partition reference is lost

`KnockoutController` now includes two safeguards for the caught flow:

1. It tries to reacquire partition from `Physics2D.OverlapPointAll` during `KnockoutWindow`.
2. If partition is still unavailable, it can knockout a nearby single guard using `knockoutFallbackRadius`.

**Step O1.** Select `Thief` and confirm `KnockoutController` is present and enabled.

**Step O2.** In `KnockoutController` Inspector, verify `Knockout Fallback Radius` (default `1.5`).

**Step O3.** Re-test your failing case:

- Get caught by one guard.
- Press Space during caught/knockout window.

**Expected:** You should no longer get only:

```text
[KnockoutController] Space pressed — thief is not inside any partition.
```

You should now see either:

```text
[KnockoutController] Guard knocked out in partition '...'.
```

or fallback path:

```text
[KnockoutController] Guard knocked out via caught-window fallback near '...'.
```

**Step O4.** If fallback never triggers:

- Confirm the catching guard keeps `Tag = Guard`.
- Confirm the guard still has an enabled `GuardAI` component.
- Increase `Knockout Fallback Radius` to `1.8` and retest.

### Part P — Remove restart-time `LightManager` null errors

`LightManager` now auto-resolves scene `Light2D.Global` and `BasePlayer.setUp()` now null-checks/reacquires `LightManager`.

**Step P1.** Open `Floor1.unity` and verify at least one `Light2D` in the active scene has:

- `Light Type = Global`
- Enabled in hierarchy.

**Step P2.** Select `LightManager` in scene and leave the `global` field assigned if possible (recommended), even though runtime fallback exists.

**Step P3.** Enter Play Mode and force a restart (get caught or trigger restart flow).

**Expected:** No `NullReferenceException` in:

```text
LightManager.changeIntensityGlobal
BasePlayer.setUp
PlayerManager.setCharacter
```

**Step P4.** Re-test both **Return Main Menu** buttons after a restart cycle:

- From `GameOverMenu`
- From `CompleteFloorMenu`

Both should consistently load your configured menu scene (`MenuBuilding`) with build-index fallback.

### Part Q — Fix `MissingReferenceException` on `GameOverMenu.OpenMenu()`

This specific exception is typically caused by checking Unity objects with C# pattern checks (`is null` / `is not null`) instead of Unity's overloaded null operators (`== null`, `!= null`). In Unity 2022.3, a destroyed `UnityEngine.Object` wrapper can still be a non-null C# reference while comparing `== null` in Unity terms.

Reference (Unity 2022.3 docs):

- `UnityEngine.Object.operator ==`
- `UnityEngine.Object` class notes on null semantics

**Step Q1.** Open `Assets/Scripts/Managers/GameManager.cs` and verify menu references are resolved on scene load, not only once at startup:

- `ResolveUiMenus()` exists.
- `ResolveUiMenus()` is called in `Start()` and `OnSceneLoaded(...)`.

**Step Q2.** In the same file, verify Unity-safe checks are used when invoking menu methods:

- `if (gameOverMenu != null)` before `gameOverMenu.OpenMenu()`
- `if (completeMenu != null)` before `completeMenu.OpenMenu()`

Avoid `is not null` for `MonoBehaviour`/`GameObject` references in runtime flow.

**Step Q3.** Open `Assets/Scripts/UI/GameOverMenu.cs` and `Assets/Scripts/UI/CompleteFloorMenu.cs` and verify:

- `OpenMenu()` early-returns when `!this`
- If menu object is inactive, it is activated before coroutine start
- `StartCoroutine(...)` is called only when `isActiveAndEnabled`
- `EnsureCanvasGroup()` uses `== null` check

**Step Q4.** In Unity Editor, verify button + object wiring:

- `GameOver` and `CompleteFloor` canvases are active in scene hierarchy (or intentionally toggled by script)
- Their `CanvasGroup` component is present on the same object as script (or field assigned in Inspector)

**Step Q5.** Play-mode regression test:

1. Trigger thief caught with >1 guard.
2. Wait for catch resolution.
3. Confirm no `MissingReferenceException` appears for `GameOverMenu.OpenMenu()`.
4. Click **Return Main Menu** and verify scene transition succeeds.

**Expected:** No errors like:

```text
MissingReferenceException: The object of type 'GameOverMenu' has been destroyed but you are still trying to access it.
```

**Step Q6 (optional cleanup pass).** Search project for `is null` / `is not null` usages on `MonoBehaviour`, `GameObject`, and other `UnityEngine.Object` types and convert them case-by-case to Unity-safe checks where destroyed object semantics matter.

### Part R — Fix GameOver return-button failure + duplicate EventSystem warning on menu transition

The remaining issue combines two runtime problems:

1. stale serialized button callback type names in prefabs after namespacing UI scripts, and
2. EventSystem overlap during scene transitions when gameplay/UI remain active.

Unity 2022.3 references:

- `UnityEngine.Object` null semantics (`operator ==`) in runtime checks.
- `EventSystem` single-active-instance expectation for UI input.

**Step R1.** Open `Assets/Prefabs/UI/GameOver.prefab` and verify the Return button callback points to:

- `m_TargetAssemblyTypeName: TheMole.UI.GameOverMenu, Assembly-CSharp`
- `m_MethodName: ReturnMainMenu`

**Step R2.** Open `Assets/Prefabs/UI/CompleteFloor.prefab` and verify equivalent callback:

- `m_TargetAssemblyTypeName: TheMole.UI.CompleteFloorMenu, Assembly-CSharp`
- `m_MethodName: ReturnMainMenu`

**Step R3.** In `GameManager.OnThiefCaughtGameOver()` verify game is paused before showing menu:

- `Time.timeScale` set to `0` through helper.
- `_isGameOverUiOpen` gate prevents repeated game-over flow reentry.

**Step R4.** In `GameOverMenu.ReturnMainMenu()` (and `CompleteFloorMenu.ReturnMainMenu()`), verify before load:

- `Time.timeScale = 1f` (unpause),
- active-scene `EventSystem` objects are disabled,
- audio SFX is optional (button still works even when `AudioManager` is missing),
- then `SceneManager.LoadScene(...)` is called.

**Step R4a.** Verify menu scene target names:

- In `GameOverMenu`, set `mainMenuSceneName` to your real menu scene (for this project typically `MenuBuilding`).
- Keep `fallbackMainMenuSceneName` as an alternate (for example `MainMenu`) only if it exists in Build Settings.

**Step R5.** Play-mode validation (exact repro):

1. Trigger Game Over.
2. Click **Return to Main Menu** once.
3. Confirm menu scene loads immediately.
4. If not, check Console for `[GameOverMenu] Unable to load main menu scene...` and fix Build Settings scene names/order.

**Step R5a.** If click still does nothing and `ReturnMainMenu()` log does not appear:

1. Confirm `GameOverMenu` has a `GraphicRaycaster` on the same Canvas.
2. Confirm `CanvasGroup` on `GameOver` has `Interactable=true` and `Block Raycasts=true` after open.
3. Confirm no full-screen UI above GameOver has active raycast blocking.
4. Confirm runtime button binding exists (`GameOverMenu` now binds `Button.onClick` in `Awake/Start`).

**Step R5b.** Scene override audit in `Floor1.unity`:

1. Select the in-scene `GameOver` prefab instance.
2. Check Overrides for the Return button callback target.
3. Ensure callback target is the in-scene `GameOverMenu` component and method is `ReturnMainMenu`.
4. Apply/Revert stale overrides if callback points to missing target.

**Expected:** No trust-drain loop while on game-over screen, and no recurring duplicate EventSystem logs during this transition.

Additional Unity 2022.3 references:

- Graphic Raycaster: https://docs.unity3d.com/2022.3/Documentation/Manual/script-GraphicRaycaster.html
- Canvas Group: https://docs.unity3d.com/2022.3/Documentation/Manual/class-CanvasGroup.html

**Step R6.** If duplicate warning still appears once, inspect persistent roots:

- Ensure `DontDestroyOnLoad` roots (especially audio) do **not** include UI/EventSystem objects.
- Ensure each authored scene (`Floor1`, `MoleScene`, `MenuBuilding`) has exactly one EventSystem.
- Avoid runtime-instantiating UI prefabs that include EventSystem components.

### Part U — Fix MenuBuilding warnings for missing gameplay canvases

When running `MenuBuilding`, these warnings are non-actionable noise:

- `No Complete Floor Canvas, this could be a problem or intentional`
- `No GameOver Canvas, this could be a problem or intentional`

`GameManager` should only require `CompleteFloorMenu` and `GameOverMenu` in gameplay floor scenes.

**Step U1.** Open `Assets/Scripts/Managers/GameManager.cs` and verify:

1. `Awake()` returns immediately for duplicate instances (`Destroy(gameObject); return;`).
2. `Start()` returns for non-active singleton instances.
3. Missing-menu warnings run only when active scene is in `floorSceneOrder`.

**Step U2.** Open `Assets/Scenes/MenuBuilding.unity` and enter Play mode.

**Expected:** No warnings about missing complete/game-over canvases.

**Step U3.** Open `Assets/Scenes/Floor1.unity` and enter Play mode.

**Expected:**

- If floor overlays are unwired, warning appears once (useful signal).
- If overlays are correctly wired, warning does not appear.

**Step U4.** Inspector wiring checklist for each floor scene:

1. `GameManager.completeMenu` points to `CompleteFloorMenu`.
2. `GameManager.gameOverMenu` points to `GameOverMenu`.
3. Keep exactly one active `GameManager` object in the scene.

**Step U5.** If warning appears twice:

1. Search Hierarchy for duplicate `GameManager` objects.
2. Remove extras, keep one.
3. Re-enter Play mode and re-check logs.

Unity 2022.3 references:

- `SceneManager.GetActiveScene`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SceneManagement.SceneManager.GetActiveScene.html
- `Object.Destroy`: https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Object.Destroy.html

---

## 8. Audio ⚠️ PARTIAL

### 8.1 Audio asset sourcing 🔲 PENDING

- Identify a small set of free or licensed SFX from online repositories (e.g., footsteps, UI clicks, alarm siren, electrical hum, camera beeps, guard shouts).[^1]
- Organize audio assets into `Audio/Footsteps`, `Audio/UI`, `Audio/Ambience`, `Audio/SFX` folders.

### 8.2 Audio manager and routing ⚠️ PARTIAL

- `AudioManager.cs` + `Sound.cs` exist, but currently provide only baseline music/SFX playback.
- Remaining work: migrate to spec-aligned event routing and mixer controls:
  - Expose volume sliders for master, SFX, ambient.
  - Provide helper methods: `PlaySFX(string id, Vector3 position)` and `PlayUISFX(string id)`.
- Attach `AudioSource` components to:
  - Thief (footsteps loop or one‑shot per step).
  - Guards (footsteps, shout when detecting thief).
  - Cameras (soft beeps when rotating or detecting).
  - Global alarm (looping siren during `Full` alarm state).

### 8.3 Event‑driven sound triggers 🔲 PENDING

- Hook into key gameplay events:
  - Thief walking/running → footsteps SFX.
  - Thief interacting with doors, safe, consoles → UI/interaction SFX.
  - Camera detection or malfunction → short alert tone and glitch SFX.
  - Guard investigate/order received → radio chatter or acknowledgement.
  - Trust threshold reached → distinct raid sound followed by game over music.
- Keep sound design minimal but clear so core states (stealth, detection, malfunction, alarm) are easily recognizable.

---

## 9. Suggested 7‑Day Work Plan for 2 Developers

### Day 1 – Core movement, control, and scaffolding ✅ COMPLETE (commit a708512)

- ✅ Developer A:
  - Set up Unity project, layers, tags, base scene, main camera.
  - Implement thief movement and collision.
  - Implement interaction controller and basic door/safe interactables.
- ✅ Developer B (merged alongside A):
  - `GameManager` singleton (win/lose/restart).
  - `KnockoutController.cs` — complete (partition-scoped via `PartitionController`).
  - `Floor1.unity` scene with all Thief-side prefabs placed.

### Day 2 – Mole scene and room prefabs ✅ COMPLETE (commit 5a86a7d)

- ✅ Developer B (AfonsoOrmonde):
  - `MoleScene.unity` with Cinemachine-based admin console.
  - `Room.cs` + `Room.prefab` (CinemachineVirtualCamera per room).
  - `RoomsManager` — Cinemachine Priority-based room switching.
  - `CameraManager` — UI room list with fade-in/out (`CanvasGroup` coroutine).
  - `ButtonCamera` — per-room button with green/white highlight.
  - `Mole.cs` stub.
  - Backyard tileset imported.

### Day 3 – Guards and security cameras ✅ COMPLETE (commits 51b501d + 4ed87bb)

- ✅ Developer A (vijethph):
  - `GuardAI.cs` — 5-state patrol AI (Patrol/Idle/Investigate/Return/AlarmResponse), Rigidbody2D movement, FOV detection, `OrderInvestigate()`, `RespondToAlarm()`.
  - `AlarmManager.cs` — singleton, binary `Idle/Active`, `RaiseAlarm(Vector2)`, `OnAlarmChanged` event.
  - `Guard.prefab` — Rigidbody2D, FOVCone child, waypoints.
  - Guards placed in `Floor1.unity`.
- ✅ Developer B (AfonsoOrmonde):
  - `BasePlayer.cs`, `PlayerManager.cs`, `LightManager.cs` — character switching + global light.
  - `ButtonChangeCharacter.cs` — UI toggle button.
  - `CameraInRoom.cs` — visual-only URP freeform cone for security cameras.
  - `CameraRoom.prefab` — camera with rotating cone light.
  - `Mole.cs` updated with proper `setUp()`/`block()` and `associatedMoleObjects`.
  - `ThiefController` updated to extend `BasePlayer`.

> ✅ **Spec deviations from this day's work have been resolved on `feat/thief-actions-2` (see `deviationfixes.md`):**
>
> - DEV-1: `AlarmManager` reworked to binary `Idle/Active` + `RaiseAlarm(Vector2)`. ✅
> - DEV-2: `GuardAI.OnThiefDetected()` no longer calls `EscalateAlarm()`; `AlarmResponse` state added. ✅
> - DEV-4: `LaserTrap` updated to call `RaiseAlarm(transform.position)`. ✅
> - DEV-6: `CameraManager` `using UnityEditor.Rendering` removed. ✅
> - DEV-7: `CameraInRoom` sweep rotation + mole-vision detection + `DisableForDuration()` added. ✅

### Day 4 – Room system, knockout, trust, and spec corrections ✅ COMPLETE (scripts) / ⚠️ Partial (scene + UI)

**✅ Completed on branch `feat/thief-actions-2`:**

- ✅ `PartitionController.cs` (renamed from `RoomController`) — partition-scoped trigger, guard tracking, `IsDark`, `DisableLights()`, `CanKnockout()`, `GetSingleGuard()`, `ResetPartition()`.
- ✅ `KnockoutController.cs` — Space key, `PartitionController.CanKnockout()` check, guard disabled in place.
- ✅ `TrustManager.cs` — singleton, `ApplyMoleActionCost(bool)` (-5/-25), `ApplyAlarmCost()` (-15), `ResetTrust()`, mole raid at trust ≤ 0.
- ✅ `AlarmManager.cs` — reworked to binary `Idle/Active`, `RaiseAlarm(Vector2)`, all guards sprint to source via `RespondToAlarm()`.
- ✅ `GuardAI.cs` — `AlarmResponse` state added, `RespondToAlarm()` public API, `EscalateAlarm()` removed from detection.
- ✅ `LaserTrap.cs` — calls `RaiseAlarm(transform.position)`, no trust cost.
- ✅ `CameraInRoom.cs` — sweep rotation + Thief detection (mole-vision only, no alarm) + `DisableForDuration()` + malfunction check.
- ✅ `Mole.cs` — `DisableCamera()`, `DisablePartitionLights()`, `OrderGuard()`, `RaiseAlarm()` action methods added.
- ✅ `CameraManager.cs` — `using UnityEditor.Rendering` removed (build-safe).
- ✅ `GameManager.cs` updated — `OnThiefCaught()` resets `AlarmManager` + `TrustManager` before scene reload.

**✅ Also completed on `feat/level-design` audit:**

- ✅ `Mole.cs` — zero-parameter wrappers for UnityEvents added (`DisableCameraInCurrentRoom`, `DisableLightsInCurrentRoom`, `OrderGuardInCurrentRoom`, `RaiseAlarmInCurrentRoom`).
- ✅ `MoleActionPanel.cs` — mediates mole UI buttons → `Mole.cs` action methods via `RoomsManager.GetCurrentRoom()`.
- ✅ `RoomsManager.cs` — `GetCurrentRoom()` added.
- ✅ `Room.cs` — `RoomCamera`, `Partitions[]`, `Guards[]` target fields added.
- ✅ `TrustDisplay.cs` — `TMP_Text` label updated each frame from `TrustManager.Instance.CurrentTrust`.
- ✅ `AlarmIndicator.cs` — subscribes to `AlarmManager.OnAlarmChanged`; green = Idle, red = Active.
- ✅ `AudioManager.cs` + `Sound.cs` — basic skeleton with music/SFX playback (event hooks pending).

**⚠️ Still pending (scene layout + UI wiring only):**

- Set up per-partition GameObjects in `Floor1.unity`: 2–4 `PartitionController` children per room, each with its own `BoxCollider2D` trigger and `Light2D` array.
- Wire four action buttons (`Btn_DisableCamera`, `Btn_DisableLights`, `Btn_OrderGuard`, `Btn_RaiseAlarm`) in the admin console UI panel to `MoleActionPanel` or `Mole` wrapper methods.
- Assign `Room.RoomCamera`, `Room.Partitions[]`, `Room.Guards[]` for each room in scene.
- Add `TrustDisplay` + `AlarmIndicator` UI objects to HUD canvases and wire Inspector references.

### Day 5 – Level design and progression 🔲 PENDING

- Both developers:
  - Design and build Levels 1–3 in separate scenes.
  - Place guards, patrols, cameras, traps, and adjust difficulty.
  - Wire safe and exit for each level.

> ✅ **Code-level progression logic is now implemented in `GameManager.cs`:**
>
> - Completing `Floor1` loads `Floor2`, then `Floor3`, `Floor4`, `Floor5`.
> - Completing final floor attempts to load `GameComplete` scene.
> - If `GameComplete` is not loadable, fallback is `CompleteFloorMenu` in current scene.

### Day 6 – Remaining levels, audio, and polish 🔲 PENDING

- Both developers:
  - Build Levels 4–5 based on tuned difficulty curve.
  - Integrate sourced audio assets and hook them to events.
  - Improve visual clarity of FOV cones, room lighting, and malfunction feedback.

### Day 7 – Playtest and tuning 🔲 PENDING

- Both developers:
  - Conduct full playthroughs, adjust trust decay, alarm timings, and patrol routes.
  - Fix critical bugs and edge cases (e.g., multiple simultaneous mole actions, restarting floors, FOV glitches).
  - Prepare final build, main menu, and minimal settings (volume, quit).

---

## 10. Implementation Tips and References

- For smooth 2D top‑down movement, reference tutorials that use `Rigidbody2D` velocity with normalized input vectors for consistent speed diagonally.[^6][^5][^2]
- For guard AI and patrols, refer to NavMesh‑based or waypoint‑based enemy tutorials that show how to cycle through waypoints and return to patrol after investigation.[^3][^4][^12]
- For field‑of‑view visualization and detection, follow FOV tutorials that render a mesh‑based cone and combine it with angle and raycast checks, adapted to 2D top‑down.[^10][^7][^8][^9]
- For 2D NavMesh support, consider NavMeshPlus or similar community packages that extend Unity’s NavMesh to 2D projects.[^11][^3]

These references can be skimmed for code patterns and concepts, then adapted to the specific constraints and design of "The Mole".

---

## 11. Floor Progression + Game Complete Setup (Unity 2022.3.62f3) ✅ NEW

This section is the exact editor checklist to finalize the new scene-flow code.

### 11.1 Runtime behavior now in code (`GameManager`)

- `OnExitReached()` now attempts progression using configured floor order first.
- Default order in Inspector/code:
  - `Floor1`
  - `Floor2`
  - `Floor3`
  - `Floor4`
  - `Floor5`
- After final floor, `gameCompleteSceneName` (`GameComplete` by default) is loaded.
- If target scene is missing from build, the system logs a warning and falls back to opening `CompleteFloorMenu`.

### 11.2 Step-by-step Unity editor tasks (do these now)

#### Part A — Build Settings scene order

**Step A1.** Open **File → Build Settings**.

**Step A2.** In **Scenes In Build**, ensure this exact order (drag/drop):

1. `Assets/Scenes/MenuBuilding.unity`
2. `Assets/Scenes/Floor1.unity`
3. `Assets/Scenes/Floor2.unity`
4. `Assets/Scenes/Floor3.unity`
5. `Assets/Scenes/Floor4.unity`
6. `Assets/Scenes/Floor5.unity`
7. `Assets/Scenes/GameComplete.unity` _(create in Part B if missing)_

**Step A3.** Ensure all these scenes are checked/enabled in the list.

#### Part B — Create and wire `GameComplete` scene

**Step B1.** Create scene: **File → New Scene**, save as `Assets/Scenes/GameComplete.unity`.

**Step B2.** Add a Canvas UI with:

- Title text: `GAME COMPLETE`
- Button: `Play Again`
- Button: `Main Menu`
- Optional button: `Quit`

**Step B3.** Create empty object `GameCompleteUI`, attach `Assets/Scripts/UI/GameCompleteMenu.cs`.

**Step B4.** In Inspector on `GameCompleteMenu`:

- `Main Menu Scene Name` = `MenuBuilding`
- `First Floor Scene Name` = `Floor1`

**Step B5.** Wire buttons:

- `Play Again` → `GameCompleteMenu.PlayAgain()`
- `Main Menu` → `GameCompleteMenu.ReturnMainMenu()`
- `Quit` (optional) → `GameCompleteMenu.QuitGame()`

**Step B6.** Confirm scene has exactly one active `EventSystem`.

#### Part C — Wire each floor's `GameManager`

**Step C1.** Open each floor scene (`Floor1` … `Floor5`).

**Step C2.** Select `GameManager` object.

**Step C3.** In Inspector verify `Floor Progression` values:

- `Floor Scene Order` has 5 entries: `Floor1..Floor5`
- `Game Complete Scene Name` = `GameComplete`

**Step C4.** If these fields are empty in any scene, copy values from `Floor1`.

#### Part D — Validation pass (must pass)

**Step D1.** Play from `MenuBuilding`, start game, clear `Floor1`.

**Expected:** `Floor2` loads automatically.

**Step D2.** Repeat through `Floor5`.

**Expected:** `GameComplete` loads after `Floor5` exit.

**Step D3.** In `GameComplete`:

- `Play Again` loads `Floor1`
- `Main Menu` loads `MenuBuilding`

**Step D4.** Negative test: temporarily remove `GameComplete` from Build Settings and clear `Floor5`.

**Expected:** warning in Console + fallback to `CompleteFloorMenu` if present.

### 11.3 Notes and rationale

- Scene loading uses `SceneManager.LoadScene(..., LoadSceneMode.Single)`.
- Scene validity is guarded using `Application.CanStreamedLevelBeLoaded(...)`.
- Build list ordering still matters for user flow clarity and menu assumptions.

### 11.4 Unity 2022.3 documentation references

- Build Settings / Scenes In Build management:
  - https://docs.unity3d.com/2022.3/Documentation/Manual/BuildSettings.html
- SceneManager scene loading API:
  - https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SceneManagement.SceneManager.LoadScene.html
- Scene loadability validation:
  - https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Application.CanStreamedLevelBeLoaded.html

---

## 11.5 Guard NavMesh Pathfinding Migration (Unity 2022.3.62f3) ✅ CODE / ⚠️ UNITY SETUP PENDING

This section supersedes the old wall-steering setup in §7.8 for movement/pathing.

### 11.5.1 What changed in code

- `Assets/Scripts/Guards/IGuardPathfinder.cs` — pluggable pathfinding contract.
- `Assets/Scripts/Guards/NavMeshGuardPathfinder.cs` — NavMesh-backed utility implementation.
- `Assets/Scripts/Guards/GuardAI.cs` — now consumes `IGuardPathfinder` and no longer uses custom wall-avoidance rays.
- `Packages/manifest.json` — adds `com.unity.ai.navigation` package.
- `IGuardPathfinder` and `NavMeshGuardPathfinder` use **block-scoped namespaces** for C# 9 compatibility (no file-scoped namespace syntax).

### 11.5.1a C# 9 compatibility checklist (do this for future guard scripts)

Use this checklist whenever you add/modify scripts in this repository.

**Step C9-1.** In any new `.cs` file, use block-scoped namespace style:

```csharp
namespace TheMole.Guards
{
    public class Example
    {
    }
}
```

**Step C9-2.** Do not use file-scoped syntax:

```csharp
namespace TheMole.Guards;
```

**Step C9-3.** After script edits in Unity, wait for compilation to finish and confirm no `CS8773` errors in Console.

**Step C9-4.** If `CS8773` appears, convert namespace declarations to block-scoped form and re-save scripts.

**Step C9-5.** Keep project language/runtime unchanged (no C# version upgrade required for this fix).

### 11.5.2 Unity editor steps you must do now

#### Part A — Install/verify AI Navigation package

**Step A1.** Open **Window → Package Manager**.

**Step A2.** Choose **Packages: In Project** and verify `AI Navigation` is installed (version `1.1.x`, project uses `1.1.7`).

**Step A3.** If missing, click **+** → **Add package by name...** and enter:

- Name: `com.unity.ai.navigation`
- Version: `1.1.7`

#### Part B — Create a NavMeshSurface for each playable floor scene

**Step B1.** Open `Assets/Scenes/Floor1.unity`.

**Step B2.** Create `GameObject → AI → NavMesh Surface` and rename it `Floor1_NavMeshSurface`.

**Step B2.1 (critical visibility check).** In Scene view, open the **AI Navigation overlay** and under **Surfaces** turn ON:

- `Show NavMesh`

If this toggle is off, baked navmesh will not be drawn in blue even if bake succeeded.

**Step B2.2.** Select `Floor1_NavMeshSurface` in Hierarchy and confirm the Inspector is showing the **NavMeshSurface component**, not only the right-side **Navigation window (Agents tab)**.

You must configure/bake from the `NavMeshSurface` component on the selected GameObject.

**Step B3.** In `NavMeshSurface`, set:

- `Collect Objects = All` (use this first while debugging)
- `Include Layers = Walls` + floor/walkable layers
- `Use Geometry = Render Meshes` (recommended for sprite/tilemap-based 2D scenes)
- `Default Area = Walkable`

**Step B4.** Click **Bake** and confirm a blue navmesh appears over all reachable guard paths.

**Step B5.** Repeat B1–B4 for `Floor2` to `Floor5` when those scenes are authored.

**Step B6.** If you still see no blue mesh after Bake:

- In Scene view, re-check `AI Navigation overlay → Surfaces → Show NavMesh`.
- Confirm your walkable floor has renderable mesh input (SpriteRenderer/TilemapRenderer) included by `NavMeshSurface.Include Layers`.
- Temporarily set `Include Layers = Everything` and rebake. If blue appears now, narrow layers back one by one.
- If your floor is collider-only (no render mesh), add a hidden bake mesh (for example a flat quad) on a dedicated walkable layer and include that layer.
- For top-down XY scenes, test rotating the `NavMeshSurface` object so bake aligns to your gameplay plane, then bake again.

**Step B7 (tilemap-specific).** If your playable floor is a Tilemap:

- Ensure the Tilemap GameObject has active renderer and is on an included layer.
- If using only `TilemapCollider2D` with no visible render geometry, switch to a bake source mesh approach (hidden quad/sprite floor) and rebake.

**Step B8 (quick sanity test).** Create a temporary `3D Object → Plane` at floor height on an included layer, then Bake.

- If blue appears on the Plane, NavMesh pipeline is working and your original level geometry is excluded/misaligned.
- Remove temporary plane after confirming.

#### Part C — Configure each guard for NavMesh-driven movement

**Step C1.** Open `Assets/Prefabs/Guard.prefab`.

**Step C2.** Ensure `GuardAI` remains attached and waypoints are assigned.

**Step C3.** Ensure `Obstacle Layer = Walls` is configured for line-of-sight + fallback wall checks.

**Step C4.** Remove or disable `NavMeshAgent` on guard prefab/instances for this implementation.

This project's guard movement uses `NavMesh.CalculatePath` in `NavMeshGuardPathfinder` and does not require a live `NavMeshAgent` component.

Keeping `NavMeshAgent` enabled without valid nearby NavMesh is what causes:

`Failed to create agent because it is not close enough to the NavMesh`

#### Part D — Mark non-walkable geometry and special traversal

**Step D1.** On blockers/solid obstacles that might be accidentally baked, add `NavMeshModifier`:

- `Mode = Remove Object` or
- `Override Area = Not Walkable`

**Step D2.** If two baked islands should connect (door gaps, catwalk transitions), add `NavMeshLink`:

- Link start/end points at the two edge positions
- Agent Type must match the guard agent type

#### Part E — Validate runtime behaviors

**Step E1.** Play `Floor1` and observe patrol: guard should follow waypoints via navmesh, without wall clipping.

**Step E2.** Trigger mole **Order Guard**: guard should path to room target and idle for `investigateDuration`.

**Step E3.** Trigger trap alarm: all guards should sprint (`moveSpeed * 1.5`) to alarm source and search for 3s.

**Step E4.** Trigger guard detection of thief: catch flow should still run exactly as before.

#### Part F — Common issues checklist

- If guards do not move: confirm scene has baked `NavMeshSurface` data.
- If guards jitter in place: reduce `waypointThreshold` mismatch and verify waypoints sit on navmesh.
- If you get `Failed to create agent because it is not close enough to the NavMesh`: remove/disable `NavMeshAgent` on guards and rebake `NavMeshSurface`.
- If Bake produces no blue mesh: switch `Use Geometry` to `Render Meshes`, verify included layers have renderable floor geometry, and enable navigation visualization in Scene view.
- If Bake appears to do nothing while Navigation/Agents tab is open: ensure you are editing the `NavMeshSurface` component in Inspector and `Show NavMesh` is ON in overlay.
- If movement works in one scene only: each scene needs its own baked navmesh.
- If no NavMesh exists at runtime, guards now use a direct movement fallback path and log a warning; still fix baking to restore optimal pathing.

### 11.5.3 Extensibility notes

- `GuardAI` depends on `IGuardPathfinder`, so you can later swap in grid/A\* or custom partition-aware pathfinding with no state-machine rewrite.
- Keep all future pathfinding implementations under `Assets/Scripts/Guards/` and implement `IGuardPathfinder`.

### 11.5.4 Unity 2022.3 references

- AI Navigation package manual (1.1):
  - https://docs.unity3d.com/Packages/com.unity.ai.navigation@1.1/manual/index.html
- Navigation overview (create NavMesh / agent / obstacles):
  - https://docs.unity3d.com/Packages/com.unity.ai.navigation@1.1/manual/NavigationOverview.html
- Navigation window / agent type settings:
  - https://docs.unity3d.com/Packages/com.unity.ai.navigation@1.1/manual/NavigationWindow.html
- NavMesh Surface component:
  - https://docs.unity3d.com/Packages/com.unity.ai.navigation@1.1/manual/NavMeshSurface.html
- NavMesh Modifier component:
  - https://docs.unity3d.com/Packages/com.unity.ai.navigation@1.1/manual/NavMeshModifier.html
- NavMesh Link component:
  - https://docs.unity3d.com/Packages/com.unity.ai.navigation@1.1/manual/NavMeshLink.html

---

## References

1. [gamespecification.md](gamespecification.md) - Theme: The Mole

We (team of 2) are building a stealth based game in Unity, adhering to the abo...

2. [How To Do 2D Top-Down Movement – Unity C# – Stuart's Pixel ...](https://stuartspixelgames.com/2018/06/24/simple-2d-top-down-movement-unity-c/) - First, attach a Rigidbody2D component to your 2D character, and turn the gravity scale down to 0. Ne...

3. [2D Sprite, Top Down AI with Unity navmesh](https://www.youtube.com/watch?v=xwpzaboz5B4) - Using a Github package, of Navmesh Pro. we very easily extend the unity navmesh system to be used o...

4. [Patrolling Pathfinding AI In Unity 6 (NavMesh) - 2D - YouTube](https://www.youtube.com/watch?v=M8Jzc883hmE) - Learn Game Development And Skip Tutorial Hell: https://www.skool.com/unity-unlocked-gamedev-skool-16...

5. [TOP DOWN MOVEMENT in UNDER 1 MINUTE! Unity 2D Tutorial](https://www.youtube.com/watch?v=tFblCEFQoTs) - In this video I'll show you a quick and simple way to create top down player movement in Unity!

Che...

6. [Quick and Easy Top Down Movement - Unity 2D - YouTube](https://www.youtube.com/watch?v=HCaSnZvs90g) - FREE code file on my Patreon!\*\* This video shows you how to easily get your player moving in an 8 di...

7. [Creating a basic field of vision system [Unity/C# 🇬🇧 tutorial]](https://www.youtube.com/watch?v=2Q5n7KFsr3s) - #unity #csharp #gamedev #fov #system

In this Unity tutorial, let's explore how to setup a field of ...

8. [How to Add a Field of View for Your Enemies [Unity Tutorial]](https://www.youtube.com/watch?v=j1-OyLo77ss) - Enemies usually have eyes, right? So lets give your enemies some vision! In this video we're going t...

9. [Field of View Effect in Unity (Line of Sight, View Cone)](https://www.youtube.com/watch?v=CSeUMTaNFYk) - In this video we're going to make a very nice field of view affect the view cone won't start from th...

10. [Field of View Effect in Unity (Line of Sight, View Cone)](https://unitycodemonkey.com/video_comments.php?v=CSeUMTaNFYk) - Let's make an awesome Line of Sight effect that interacts with walls, enemies outside the Field of V...

11. [2D Navmesh using Unity & C# / Playmaker / Bolt](https://www.youtube.com/watch?v=SDfEytEjb5o) - Buy Playmaker for Unity(affiliate links):
    https://assetstore.unity.com/packages/tools/visual-scripti...

12. [Unity Enemy AI Tutorial (Part 1): Patrol Behavior, NavMesh Setup & Navigation System](https://www.youtube.com/watch?v=A_Wb2z7LBLI) - Welcome to Part 1 of our Crafting Enemy Intelligence in Unity series! In this video, we explore the...

```

```
