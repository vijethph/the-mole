using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TheMole.PlayModeTests
{
    /// <summary>
    /// End-to-end gates for the NavMesh guard rewrite on Floor1:
    /// patrol movement + partition triggers, alarm arrival + auto-reset,
    /// and suspicion-meter catch. Kept as one sequential test so scene
    /// state (catch resolution pauses time) cannot leak between tests.
    /// Game types are reached by reflection: this test assembly cannot
    /// reference the predefined Assembly-CSharp.
    /// </summary>
    public class GuardPlayModeTests
    {
        private static List<Component> ByTypeName(string typeName)
        {
            var result = new List<Component>();
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == typeName)
                    result.Add(mb);
            return result;
        }

        private static Component SingletonOf(string typeName)
        {
            foreach (var c in ByTypeName(typeName))
            {
                var prop = c.GetType().GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                if (prop != null && prop.GetValue(null) is Component inst)
                    return inst;
            }
            return null;
        }

        private static object GetProp(object target, string name)
        {
            var prop = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            return prop?.GetValue(target);
        }

        [UnityTest]
        public IEnumerator TabSwitch_SwitchesCharacters_BlocksWhenPaused()
        {
            yield return SceneManager.LoadSceneAsync("Floor1", LoadSceneMode.Single);
            for (int i = 0; i < 5; i++) yield return null;

            var managers = ByTypeName("PlayerManager");
            Assert.IsTrue(managers.Count > 0, "PlayerManager missing in Floor1");
            var pm = managers[0];
            var activeField = pm.GetType().GetField("playerActive", BindingFlags.NonPublic | BindingFlags.Instance);

            // Game starts as the Thief.
            Assert.AreEqual("ThiefController", activeField.GetValue(pm)?.GetType().Name,
                "game should start controlling the Thief");

            // Tab switch -> Mole.
            pm.GetType().GetMethod("TryTabSwitch").Invoke(pm, null);
            Assert.AreEqual("Mole", activeField.GetValue(pm)?.GetType().Name,
                "Tab should switch Thief -> Mole");

            // Tab switch back -> Thief.
            pm.GetType().GetMethod("TryTabSwitch").Invoke(pm, null);
            Assert.AreEqual("ThiefController", activeField.GetValue(pm)?.GetType().Name,
                "Tab should switch Mole -> Thief");

            // While paused, Tab must not switch.
            var pauseMenus = ByTypeName("PauseMenu");
            Assert.IsTrue(pauseMenus.Count > 0, "PauseMenu missing");
            var pause = pauseMenus[0];
            pause.GetType().GetMethod("Pause").Invoke(pause, null);
            pm.GetType().GetMethod("TryTabSwitch").Invoke(pm, null);
            Assert.AreEqual("ThiefController", activeField.GetValue(pm)?.GetType().Name,
                "Tab must not switch while paused");
            pause.GetType().GetMethod("Resume").Invoke(pause, null);

            // The Change button's indicator shows the active character.
            var buttons = ByTypeName("ButtonChangeCharacter");
            Assert.IsTrue(buttons.Count > 0, "ButtonChangeCharacter missing in Floor1");
            Component indicatorLabel = null;
            foreach (var c in buttons[0].GetComponentsInChildren<Component>(true))
                if (c != null && c.GetType().Name == "TextMeshProUGUI") { indicatorLabel = c; break; }
            Assert.IsNotNull(indicatorLabel, "Change button missing a TMP label for the indicator");
            var textProp = indicatorLabel.GetType().GetProperty("text");
            Assert.AreEqual("THIEF", textProp.GetValue(indicatorLabel) as string,
                "indicator should show THIEF while the thief is active");
            pm.GetType().GetMethod("TryTabSwitch").Invoke(pm, null);
            yield return null;
            Assert.AreEqual("MOLE", textProp.GetValue(indicatorLabel) as string,
                "indicator should show MOLE after switching");
        }

        [UnityTest]
        public IEnumerator Floors2to5_GuardsPatrolAndRespond()
        {
            foreach (string floor in new[] { "Floor2", "Floor3", "Floor4", "Floor5" })
            {
                yield return SceneManager.LoadSceneAsync(floor, LoadSceneMode.Single);
                for (int i = 0; i < 5; i++) yield return null;

                var guards = ByTypeName("GuardAI");
                Assert.That(guards, Has.Count.GreaterThanOrEqualTo(4), floor + " should have 4+ guards");

                var startPos = new Vector3[guards.Count];
                for (int i = 0; i < guards.Count; i++)
                {
                    var agent = guards[i].GetComponent<NavMeshAgent>();
                    Assert.IsNotNull(agent, floor + " guard missing NavMeshAgent");
                    Assert.IsTrue(agent.isOnNavMesh, floor + " " + guards[i].name + " not on NavMesh");
                    startPos[i] = guards[i].transform.position;
                }

                float elapsed = 0f;
                while (elapsed < 2f)
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                int moved = 0;
                for (int i = 0; i < guards.Count; i++)
                    if (Vector3.Distance(startPos[i], guards[i].transform.position) > 0.5f) moved++;
                Assert.That(moved, Is.GreaterThanOrEqualTo(guards.Count / 2),
                    floor + ": at least half the guards should patrol-move within 2s");

                var alarmManager = SingletonOf("AlarmManager");
                Assert.IsNotNull(alarmManager, floor + " missing AlarmManager");
                Vector2 alarmPos = guards[0].transform.position;
                alarmManager.GetType().GetMethod("RaiseAlarm").Invoke(alarmManager, new object[] { alarmPos });
                Assert.AreEqual("Active", GetProp(alarmManager, "CurrentState").ToString(),
                    floor + ": alarm should go Active when raised");

                // Animator sanity: every guard has directional walk art.
                foreach (var g in guards)
                {
                    var body = g.transform.Find("Body");
                    Assert.IsNotNull(body, floor + " " + g.name + " missing Body sprite holder");
                    var bodyAnim = body.GetComponent("TopDownCharacterAnimator");
                    Assert.IsNotNull(bodyAnim, floor + " " + g.name + " missing character animator");
                }
            }
        }

        [UnityTest]
        public IEnumerator ReadmeScreenshots_Capture()
        {
            System.IO.Directory.CreateDirectory("Temp/ReadmeShots");

            // Menu
            yield return SceneManager.LoadSceneAsync("MenuBuilding", LoadSceneMode.Single);
            for (int i = 0; i < 30; i++) yield return null;
            ScreenCapture.CaptureScreenshot("Temp/ReadmeShots/menu.png");
            for (int i = 0; i < 30; i++) yield return null;

            // Floor1 thief view (guards patrolling, FOV cones visible)
            yield return SceneManager.LoadSceneAsync("Floor1", LoadSceneMode.Single);
            for (int i = 0; i < 270; i++) yield return null; // ~4.5s of patrol
            ScreenCapture.CaptureScreenshot("Temp/ReadmeShots/floor1_thief.png");
            for (int i = 0; i < 30; i++) yield return null;

            // Mole admin view
            var managers = ByTypeName("PlayerManager");
            if (managers.Count > 0)
                managers[0].GetType().GetMethod("TryTabSwitch").Invoke(managers[0], null);
            for (int i = 0; i < 60; i++) yield return null;
            ScreenCapture.CaptureScreenshot("Temp/ReadmeShots/floor1_mole.png");
            for (int i = 0; i < 30; i++) yield return null;

            // Late floor
            yield return SceneManager.LoadSceneAsync("Floor5", LoadSceneMode.Single);
            for (int i = 0; i < 180; i++) yield return null;
            ScreenCapture.CaptureScreenshot("Temp/ReadmeShots/floor5.png");
            for (int i = 0; i < 30; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator GuardAI_Floor1_Gates()
        {
            yield return SceneManager.LoadSceneAsync("Floor1", LoadSceneMode.Single);
            for (int i = 0; i < 5; i++) yield return null;

            var guards = ByTypeName("GuardAI");
            Assert.That(guards, Has.Count.EqualTo(4), "Floor1 should have 4 guards");

            // --- Patrol: agents on mesh, moving, partition triggers firing ---
            var startPos = new Vector3[guards.Count];
            var agents = new NavMeshAgent[guards.Count];
            for (int i = 0; i < guards.Count; i++)
            {
                agents[i] = guards[i].GetComponent<NavMeshAgent>();
                Assert.IsNotNull(agents[i], guards[i].name + " missing NavMeshAgent");
                Assert.IsTrue(agents[i].isOnNavMesh, guards[i].name + " not on NavMesh");
                startPos[i] = guards[i].transform.position;
            }

            bool sawGuardInPartition = false;
            float elapsed = 0f;
            while (elapsed < 2f)
            {
                elapsed += Time.deltaTime;
                foreach (var p in ByTypeName("PartitionController"))
                    if ((int)GetProp(p, "GuardCount") > 0) sawGuardInPartition = true;
                yield return null;
            }

            int moved = 0;
            for (int i = 0; i < guards.Count; i++)
                if (Vector3.Distance(startPos[i], guards[i].transform.position) > 0.5f) moved++;
            Assert.That(moved, Is.GreaterThanOrEqualTo(3), "at least 3 guards should patrol-move within 2s");

            // Partition trigger mechanism: most jam-era partition zones in Rooms A/Exit are
            // degenerate (tiny) triggers that patrols never cross, so drive a guard into
            // Partition_C (EntryHall's real-sized trigger) instead of relying on patrol overlap.
            if (!sawGuardInPartition)
            {
                Component partitionC = null;
                foreach (var p in ByTypeName("PartitionController"))
                    if (p.name == "Partition_C") partitionC = p;
                Assert.IsNotNull(partitionC, "Partition_C not found in Floor1");

                var probe = guards[0];
                var probeType = probe.GetType();
                var stateType2 = probeType.GetNestedType("State", BindingFlags.NonPublic);
                probeType.GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(probe, System.Enum.Parse(stateType2, "Investigating"));
                probeType.GetField("_investigateTarget", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(probe, (Vector2)partitionC.transform.position);
                probeType.GetField("_hasDestination", BindingFlags.NonPublic | BindingFlags.Instance)
                    .SetValue(probe, false);

                float driveWait = 0f;
                while (driveWait < 10f && !sawGuardInPartition)
                {
                    driveWait += Time.deltaTime;
                    foreach (var p in ByTypeName("PartitionController"))
                        if ((int)GetProp(p, "GuardCount") > 0) sawGuardInPartition = true;
                    yield return null;
                }
            }
            Assert.IsTrue(sawGuardInPartition, "partition GuardCount never rose — triggers not firing for agents; diag: " +
                string.Join(" | ", guards.ConvertAll(g =>
                    g.name + " tag=" + g.tag + " layer=" + LayerMask.LayerToName(g.gameObject.layer) +
                    " pos=" + ((Vector2)g.transform.position).ToString("0.0") +
                    " col=" + (g.GetComponent<Collider2D>() != null ? g.GetComponent<Collider2D>().bounds.ToString() : "none"))));
            for (int i = 0; i < guards.Count; i++)
                Assert.AreNotEqual(NavMeshPathStatus.PathInvalid, agents[i].pathStatus, guards[i].name + " has invalid path");

            // --- FOV mesh: cone built and wall-clipped (no vertex beyond vision range) ---
            var coneChild = guards[0].transform.Find("FOVCone");
            Assert.IsNotNull(coneChild, "guard missing FOVCone child");
            var coneFilter = coneChild.GetComponent<MeshFilter>();
            Assert.IsNotNull(coneFilter, "FOVCone missing MeshFilter");
            Assert.IsNotNull(coneFilter.sharedMesh, "FOV mesh never built");
            float maxVert = 0f;
            foreach (var v in coneFilter.sharedMesh.vertices)
                maxVert = Mathf.Max(maxVert, v.magnitude);
            float visionRange = (float)guards[0].GetType()
                .GetField("visionRange", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(guards[0]);
            Assert.That(maxVert, Is.LessThanOrEqualTo(visionRange + 0.01f), "cone vertex beyond vision range — not wall-clipped");

            // Cone CENTRE must point along the guard's facing (transform.up), not rotated away.
            // Per-guard minimum: a single coincidentally-aligned guard must not mask the bug.
            float minAlign = float.MaxValue;
            int alignSamples = 0;
            foreach (var g in guards)
            {
                var child = g.transform.Find("FOVCone");
                var filter2 = child.GetComponent<MeshFilter>();
                if (filter2 == null || filter2.sharedMesh == null) continue;
                Component fovComp = null;
                foreach (var c in child.GetComponents<Component>())
                    if (c.GetType().Name == "FovMeshRenderer") fovComp = c;
                if (fovComp == null) continue;
                int seg = (int)fovComp.GetType()
                    .GetField("segments", BindingFlags.NonPublic | BindingFlags.Instance)
                    .GetValue(fovComp);
                var verts = filter2.sharedMesh.vertices;
                int centreIdx = seg / 2 + 1;
                if (centreIdx >= verts.Length) continue;
                var centreLocal = verts[centreIdx];
                if (centreLocal.magnitude < 0.2f) continue;
                Vector3 worldDir = child.TransformPoint(centreLocal) - g.transform.position;
                worldDir.z = 0f;
                if (worldDir.sqrMagnitude < 0.001f) continue;
                float align = Vector3.Dot(worldDir.normalized, g.transform.up);
                minAlign = Mathf.Min(minAlign, align);
                alignSamples++;
            }
            Assert.That(alignSamples, Is.GreaterThanOrEqualTo(2), "need at least 2 alignment samples");
            Assert.That(minAlign, Is.GreaterThan(0.85f), "FOV cone centre misaligned with guard facing (min=" + minAlign + ")");

            // --- Pause menu toggles time scale ---
            var pauseMenus = ByTypeName("PauseMenu");
            Assert.IsTrue(pauseMenus.Count > 0, "PauseMenu missing in Floor1");
            var pause = pauseMenus[0];
            pause.GetType().GetMethod("TogglePause").Invoke(pause, null);
            Assert.AreEqual(0f, Time.timeScale, "pause should freeze time");
            pause.GetType().GetMethod("TogglePause").Invoke(pause, null);
            Assert.AreEqual(1f, Time.timeScale, "resume should restore time");

            // --- Character size regression gate: sprites must render at readable scale
            // (a PPU import bug once made them 0.16-unit specks) ---
            foreach (var t in ByTypeName("ThiefController"))
            {
                var body = t.transform.Find("Body");
                Assert.IsNotNull(body, "Thief missing Body sprite holder");
                var bodySr = body.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(bodySr, "Thief Body missing SpriteRenderer");
                float worldSize = bodySr.sprite.bounds.size.x * body.lossyScale.x;
                Assert.That(worldSize, Is.InRange(1.2f, 2.5f),
                    "Thief renders at " + worldSize.ToString("0.00") + " world units — outside the readable 1.2-2.5 band (import/scale regression?)");
            }
            foreach (var g in guards)
            {
                var gb = g.transform.Find("Body");
                Assert.IsNotNull(gb, g.name + " missing Body sprite holder");
                var gbSr = gb.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(gbSr, g.name + " Body missing SpriteRenderer");
                float gWorldSize = gbSr.sprite.bounds.size.x * gb.lossyScale.x;
                Assert.That(gWorldSize, Is.InRange(1.2f, 2.5f),
                    g.name + " renders at " + gWorldSize.ToString("0.00") + " world units — outside the readable 1.2-2.5 band (import/scale regression?)");
            }

            // --- Phantom duplicate regression: ThiefRoot must carry only the real Thief
            // (a bad prefab upgrade once spawned a static twin at the spawn point) ---
            var thiefRootGo = GameObject.Find("ThiefRoot");
            Assert.IsNotNull(thiefRootGo, "ThiefRoot missing in Floor1");
            var phantomBody = thiefRootGo.transform.Find("Body");
            Assert.IsNull(phantomBody, "ThiefRoot has a root-level Body sprite — phantom duplicate thief");
            var realThief = thiefRootGo.transform.Find("Thief");
            Assert.IsNotNull(realThief, "ThiefRoot missing its Thief child");
            Assert.IsNotNull(realThief.Find("Body"), "Thief missing its Body sprite holder");

            // --- Alarm: guards converge on the source, then alarm auto-resets ---
            var traps = ByTypeName("LaserTrap");
            Assert.IsTrue(traps.Count > 0, "Floor1 needs a LaserTrap for the alarm gate");
            // Deterministic choice: the trap nearest the guards' centroid (stable across runs).
            Vector3 centroid = Vector3.zero;
            foreach (var g in guards) centroid += g.transform.position;
            centroid /= guards.Count;
            Component chosenTrap = traps[0];
            float bestTrapDist = float.MaxValue;
            foreach (var t in traps)
            {
                float d = Vector3.Distance(t.transform.position, centroid);
                if (d < bestTrapDist) { bestTrapDist = d; chosenTrap = t; }
            }
            Vector2 alarmPos = chosenTrap.transform.position;
            var alarmManager = SingletonOf("AlarmManager");
            Assert.IsNotNull(alarmManager, "AlarmManager singleton missing");
            alarmManager.GetType().GetMethod("RaiseAlarm").Invoke(alarmManager, new object[] { alarmPos });
            Assert.AreEqual("Active", GetProp(alarmManager, "CurrentState").ToString());

            float wait = 0f;
            var arrivedGuards = new System.Collections.Generic.HashSet<string>();
            while (wait < 45f)
            {
                wait += Time.deltaTime;
                foreach (var g in guards)
                    if (Vector2.Distance(g.transform.position, alarmPos) <= 4f)
                        arrivedGuards.Add(g.name);
                if (arrivedGuards.Count == guards.Count) break;
                yield return null;
            }
            bool allArrived = arrivedGuards.Count == guards.Count;
            Assert.IsTrue(allArrived, "not all guards converged near the alarm within 45s; alarm=" + alarmPos +
                " states=" + string.Join(" | ", guards.ConvertAll(g =>
                    g.name + " d=" + Vector2.Distance(g.transform.position, alarmPos).ToString("0.0") +
                    " rem=" + g.GetComponent<NavMeshAgent>().remainingDistance.ToString("0.0") +
                    " vel=" + g.GetComponent<NavMeshAgent>().velocity.magnitude.ToString("0.00") +
                    " path=" + g.GetComponent<NavMeshAgent>().pathStatus +
                    " state=" + g.GetType().GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g) +
                    " phase=" + g.GetType().GetField("_alarmPhase", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g) +
                    " susp=" + GetProp(g, "SuspicionValue"))));

            wait = 0f;
            while (wait < 12f && GetProp(alarmManager, "CurrentState").ToString() != "Idle")
            {
                wait += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual("Idle", GetProp(alarmManager, "CurrentState").ToString(),
                "alarm should auto-reset after guards finish searching");

            // --- Suspicion: stationary thief in open area, guard investigates it head-on ---
            var thieves = ByTypeName("ThiefController");
            Assert.IsTrue(thieves.Count > 0, "ThiefController missing");
            var thief = thieves[0];
            var guard = guards[0];
            var thiefRb = thief.GetComponent<Rigidbody2D>();
            var thiefPos = new Vector2(5.1f, 0.5f); // Partition_C open floor
            thiefRb.velocity = Vector2.zero;
            thiefRb.position = thiefPos;
            thief.transform.position = new Vector3(thiefPos.x, thiefPos.y, 0f);
            // Teleport the GUARD through its NavMeshAgent (Warp) — writing
            // transform.position alone leaves the agent's internal position
            // behind and it wanders instead of approaching.
            var guardAgent = guard.GetComponent<NavMeshAgent>();
            if (guardAgent != null) guardAgent.Warp(new Vector3(5.1f, -1.5f, 0f));
            else guard.transform.position = new Vector3(5.1f, -1.5f, 0f);
            guard.transform.rotation = Quaternion.identity; // facing +Y, straight at the thief
            var guardType = guard.GetType();
            var stateType = guardType.GetNestedType("State", BindingFlags.NonPublic);
            guardType.GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(guard, System.Enum.Parse(stateType, "Investigating"));
            guardType.GetField("_investigateTarget", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(guard, thiefPos);
            guardType.GetField("_hasDestination", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(guard, false);
            wait = 0f;
            bool caught = false;
            while (wait < 8f)
            {
                wait += Time.deltaTime;
                thiefRb.velocity = Vector2.zero;
                if (GetProp(thief, "CurrentState")?.ToString() == "Caught") { caught = true; break; }
                yield return null;
            }
            Assert.IsTrue(caught, "thief pinned in guard cone should fill suspicion and be caught; guard=" + guard.name +
                " susp=" + GetProp(guard, "SuspicionValue") +
                " canSee=" + guard.GetType().GetField("_canSeeThief", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guard) +
                " state=" + guard.GetType().GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(guard) +
                " guardPos=" + guard.transform.position + " thiefPos=" + thief.transform.position +
                " guardUp=" + guard.transform.up);
        }
    }
}
