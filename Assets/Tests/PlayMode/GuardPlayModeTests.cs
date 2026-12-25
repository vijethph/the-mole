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
            Assert.IsTrue(sawGuardInPartition, "partition GuardCount never rose — triggers not firing for agents");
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
            Assert.IsTrue(allArrived, "not all guards converged near the alarm within 15s; alarm=" + alarmPos +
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

            // --- Suspicion: pin the thief in front of a guard until caught ---
            var thieves = ByTypeName("ThiefController");
            Assert.IsTrue(thieves.Count > 0, "ThiefController missing");
            var thief = thieves[0];
            var guard = guards[0];
            var thiefRb = thief.GetComponent<Rigidbody2D>();
            wait = 0f;
            bool caught = false;
            while (wait < 4f)
            {
                wait += Time.deltaTime;
                Vector3 ahead = guard.transform.position + guard.transform.up * 2f;
                thiefRb.position = ahead;
                thief.transform.position = ahead;
                thiefRb.velocity = Vector2.zero;
                if (GetProp(thief, "CurrentState")?.ToString() == "Caught") { caught = true; break; }
                yield return null;
            }
            Assert.IsTrue(caught, "thief pinned in guard cone should fill suspicion and be caught");
        }
    }
}
