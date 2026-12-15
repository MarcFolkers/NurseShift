using System;
using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    /// <summary>Physics layers used by the walkable ward. Unnamed user layers work by index.</summary>
    public static class Layers
    {
        public const int Walls = 8;      // blocks the camera and the player
        public const int Interact = 9;   // beds and buttons
        public const int Player = 10;
        public const int Furniture = 11; // blocks the player, not the camera
        public const int CameraMask = 1 << Walls;
    }

    /// <summary>Anything the player can use with E. Found by distance and view angle.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public Vector3 focusOffset;
        public float range = 2.0f;

        public Vector3 Point => transform.TransformPoint(focusOffset);
        public abstract string Prompt { get; }   // null = not usable right now
        public abstract void Use();

        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }
    }

    public class SimpleInteractable : Interactable
    {
        public Func<string> prompt;
        public Action use;
        public override string Prompt => prompt?.Invoke();
        public override void Use() => use?.Invoke();

        public static SimpleInteractable Make(Transform parent, string name, Vector3 worldPos, Func<string> prompt, Action use, float range = 1.8f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var si = go.AddComponent<SimpleInteractable>();
            si.prompt = prompt;
            si.use = use;
            si.range = range;
            return si;
        }
    }

    /// <summary>Hinged or sliding door that opens by itself when a person comes near.</summary>
    public class Door : MonoBehaviour
    {
        public static readonly List<Transform> Movers = new List<Transform>();
        public enum Kind { Hinged, Sliding }

        public Kind kind;
        public bool auto = true;
        public float openAmount;           // 0..1
        public Vector3 centre;             // world centre of the opening
        public float senseRadius = 1.7f;
        public Action<bool> moved;

        readonly List<Transform> leaves = new List<Transform>();
        readonly List<Vector3> closedPos = new List<Vector3>(), openPos = new List<Vector3>();
        readonly List<Quaternion> closedRot = new List<Quaternion>(), openRot = new List<Quaternion>();
        readonly List<Collider> cols = new List<Collider>();
        float holdOpen, duration = 0.7f;
        bool wasOpen;
        public bool forceOpen;

        public void AddHingedLeaf(Transform pivot, float swingDeg)
        {
            kind = Kind.Hinged;
            duration = 0.6f;
            leaves.Add(pivot);
            closedPos.Add(pivot.localPosition); openPos.Add(pivot.localPosition);
            closedRot.Add(pivot.localRotation); openRot.Add(pivot.localRotation * Quaternion.Euler(0, swingDeg, 0));
            cols.AddRange(pivot.GetComponentsInChildren<Collider>());
        }

        public void AddSlidingLeaf(Transform leaf, Vector3 travelLocal)
        {
            kind = Kind.Sliding;
            duration = 1.1f;
            leaves.Add(leaf);
            closedPos.Add(leaf.localPosition); openPos.Add(leaf.localPosition + travelLocal);
            closedRot.Add(leaf.localRotation); openRot.Add(leaf.localRotation);
            cols.AddRange(leaf.GetComponentsInChildren<Collider>());
        }

        void Update()
        {
            bool someone = forceOpen;
            if (auto && !someone)
            {
                foreach (var m in Movers)
                {
                    if (m == null || !m.gameObject.activeInHierarchy) continue;
                    var d = m.position - centre; d.y = 0;
                    if (d.sqrMagnitude < senseRadius * senseRadius) { someone = true; break; }
                }
            }
            if (someone) holdOpen = 1.2f; else holdOpen -= Time.deltaTime;
            float target = holdOpen > 0 ? 1f : 0f;
            openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / duration);
            float e = UIKit.Ease(openAmount);
            for (int i = 0; i < leaves.Count; i++)
            {
                leaves[i].localPosition = Vector3.Lerp(closedPos[i], openPos[i], e);
                leaves[i].localRotation = Quaternion.Slerp(closedRot[i], openRot[i], e);
            }
            bool closed = openAmount < 0.04f;
            foreach (var c in cols) if (c) c.enabled = closed;
            bool isOpen = openAmount > 0.5f;
            if (isOpen != wasOpen) { wasOpen = isOpen; moved?.Invoke(isOpen); }
        }
    }

    /// <summary>Hand-made waypoint graph for NPC walking (the ward is generated, so no baked NavMesh).</summary>
    public static class NavGraph
    {
        public static readonly List<Vector3> Nodes = new List<Vector3>();
        static readonly List<List<int>> adj = new List<List<int>>();
        static readonly Dictionary<string, int> named = new Dictionary<string, int>();

        public static int N(string name) => named.TryGetValue(name, out var i) ? i : 0;

        static int Add(string name, float x, float z)
        {
            Nodes.Add(new Vector3(x, 0, z));
            adj.Add(new List<int>());
            named[name] = Nodes.Count - 1;
            return Nodes.Count - 1;
        }

        static void Link(string a, string b)
        {
            int i = N(a), j = N(b);
            if (!adj[i].Contains(j)) adj[i].Add(j);
            if (!adj[j].Contains(i)) adj[j].Add(i);
        }

        public static void Init()
        {
            Nodes.Clear(); adj.Clear(); named.Clear();
            float[] cx = { -14f, -12.8f, -10f, -8.6f, -6f, -4.6f, -2.9f, 0f, 2.9f, 3.9f, 4.7f, 7.1f, 9f, 9.8f };
            for (int i = 0; i < cx.Length; i++) Add("c" + i, cx[i], 2.4f);
            for (int i = 1; i < cx.Length; i++) Link("c" + (i - 1), "c" + i);
            Add("outside", 11.6f, 2.4f); Link("c13", "outside");

            Add("sr1Door", -12.8f, 4.6f); Link("sr1Door", "c1");
            Add("sr1In", -11.9f, 6.5f); Link("sr1In", "sr1Door");
            Add("arch", -4.6f, 4.6f); Link("arch", "c5");
            Add("bayNE", -5.0f, 7.0f); Link("bayNE", "arch");
            Add("bayMid", -6.4f, 7.2f); Link("bayMid", "arch"); Link("bayMid", "bayNE");
            Add("bayN", -7.6f, 9.9f); Link("bayN", "bayMid");
            Add("sr2Door", 0f, 4.6f); Link("sr2Door", "c7");
            Add("sr2In", 0.9f, 6.5f); Link("sr2In", "sr2Door");
            Add("medDoor", 3.9f, 4.6f); Link("medDoor", "c9");
            Add("medIn", 3.9f, 7.2f); Link("medIn", "medDoor");
            Add("sluDoor", 7.1f, 4.6f); Link("sluDoor", "c11");
            Add("sluIn", 7.8f, 7.2f); Link("sluIn", "sluDoor");
            Add("famDoor", -12.8f, 0.2f); Link("famDoor", "c1");
            Add("famIn", -12.8f, -1.5f); Link("famIn", "famDoor");
            Add("bathDoor", -8.6f, 0.2f); Link("bathDoor", "c3");
            Add("staffDoor", 4.7f, 0.2f); Link("staffDoor", "c10");
            Add("staffIn", 6.5f, -1.5f); Link("staffIn", "staffDoor");
            Add("alcove", -5.3f, 1.6f); Link("alcove", "c4"); Link("alcove", "c5");
            Add("gapW", -2.9f, 0.7f); Link("gapW", "c6");
            Add("hubW", -2.9f, -1.3f); Link("hubW", "gapW");
            Add("gapE", 2.9f, 0.7f); Link("gapE", "c8");
            Add("hubE", 2.9f, -1.3f); Link("hubE", "gapE");
            Add("hub", 0f, -1.7f); Link("hub", "hubW"); Link("hub", "hubE");
        }

        /// <summary>Shortest node path from node a to node b (inclusive).</summary>
        public static List<Vector3> Path(int a, int b)
        {
            var result = new List<Vector3>();
            if (Nodes.Count == 0) return result;
            var dist = new float[Nodes.Count];
            var prev = new int[Nodes.Count];
            var done = new bool[Nodes.Count];
            for (int i = 0; i < dist.Length; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[a] = 0;
            for (int it = 0; it < Nodes.Count; it++)
            {
                int u = -1; float best = float.MaxValue;
                for (int i = 0; i < Nodes.Count; i++) if (!done[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0 || u == b) break;
                done[u] = true;
                foreach (var v in adj[u])
                {
                    float nd = dist[u] + Vector3.Distance(Nodes[u], Nodes[v]);
                    if (nd < dist[v]) { dist[v] = nd; prev[v] = u; }
                }
            }
            for (int at = b; at >= 0; at = prev[at]) { result.Insert(0, Nodes[at]); if (at == a) break; }
            return result;
        }
    }
}
