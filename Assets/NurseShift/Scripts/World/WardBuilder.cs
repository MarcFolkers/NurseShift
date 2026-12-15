using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace NurseShift
{
    /// <summary>Builds the walkable Ward 4B from the tables in design/level.md.</summary>
    public class WardBuilder
    {
        const float H = WardLayout.H;
        static readonly Color WallC = new Color(0.66f, 0.70f, 0.74f), WallLowC = new Color(0.36f, 0.49f, 0.53f), CeilC = new Color(0.50f, 0.53f, 0.58f);
        public Transform root;
        public readonly List<Door> doors = new List<Door>();
        public readonly Dictionary<string, (Light light, Material panel, float on)> roomLights = new Dictionary<string, (Light, Material, float)>();
        public readonly Dictionary<string, Material> callDomes = new Dictionary<string, Material>();
        public TextMeshPro annunciator;
        public Light moon;

        struct Opening
        {
            public float a, b, sill, head;
            public bool window, glass, frosted;
        }

        // ================================================================== entry

        public void BuildAll(Transform parent)
        {
            root = new GameObject("Ward 4B").transform;
            root.SetParent(parent, false);
            BuildFloorAndCeiling();
            BuildWalls();
            BuildDoors();
            BuildStation();
            BuildRooms();
            BuildCorridor();
            BuildSigns();
            BuildLights();
        }

        // ================================================================== helpers

        static GameObject Solid(GameObject go, int layer = Layers.Furniture)
        {
            go.AddComponent<BoxCollider>();
            go.layer = layer;
            return go;
        }

        GameObject Blocker(Vector3 centre, Vector3 size, int layer = Layers.Furniture)
        {
            var go = new GameObject("Blocker");
            go.transform.SetParent(root, false);
            go.transform.localPosition = centre;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            go.layer = layer;
            return go;
        }

        static float YawFor(Vector3 face) => Quaternion.LookRotation(-face).eulerAngles.y;

        GameObject Glow(Transform p, Vector3 pos, Vector3 size, Color c, float intensity, Vector3 euler = default)
        {
            var go = Build.Prim(PrimitiveType.Cube, p, pos, size, Mats.Glow(c, intensity), euler);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        TextMeshPro Label(Transform p, string text, Vector3 pos, Vector3 face, float size, Color c, float width = 1.2f)
        {
            var go = new GameObject("Label " + text);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(0, YawFor(face), 0);
            var tmp = go.AddComponent<TextMeshPro>();
            if (UIKit.Font) tmp.font = UIKit.Font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = c;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(width, 0.3f);
            tmp.fontStyle = FontStyles.Bold;
            return tmp;
        }

        void Sign(string text, Vector3 pos, Vector3 face, float width = 0.95f, Color? plate = null, Color? ink = null, float fontSize = 0.75f)
        {
            float yaw = YawFor(face);
            var s = new GameObject("Sign").transform;
            s.SetParent(root, false);
            s.localPosition = pos;
            s.localEulerAngles = new Vector3(0, yaw, 0);
            Build.Box(s, new Vector3(0, 0, 0.012f), new Vector3(width, 0.22f, 0.02f), plate ?? Palette.Panel, default, 0.6f);
            var t = Label(s, text, Vector3.zero, Vector3.back, fontSize, ink ?? Palette.Trim, width - 0.06f);
            t.characterSpacing = 2;
            t.enableAutoSizing = true; t.fontSizeMin = 0.4f; t.fontSizeMax = fontSize;
        }

        // ================================================================== floor and ceiling

        void BuildFloorAndCeiling()
        {
            var floorTex = Tex.FloorTiles();
            const float tw = 2.5f, td = 2.84f;
            var fm = Mats.Textured(floorTex, new Vector2(tw / 2f, td / 2f), 0.55f);
            var cm = Mats.Get(CeilC, 0.1f);
            for (int ix = 0; ix < 10; ix++)
            for (int iz = 0; iz < 5; iz++)
            {
                float x = -15f + tw * (ix + 0.5f), z = -3.6f + td * (iz + 0.5f);
                var f = Build.Prim(PrimitiveType.Cube, root, new Vector3(x, -0.1f, z), new Vector3(tw, 0.2f, td), fm);
                f.name = "Floor"; Solid(f, Layers.Walls);
                var c = Build.Prim(PrimitiveType.Cube, root, new Vector3(x, H + 0.05f, z), new Vector3(tw, 0.1f, td), cm);
                c.name = "Ceiling"; Solid(c, Layers.Walls);
                c.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            }
            // vestibule outside the entrance
            var vf = Build.Prim(PrimitiveType.Cube, root, new Vector3(11.1f, -0.1f, 2.4f), new Vector3(2f, 0.2f, 3.6f), fm);
            Solid(vf, Layers.Walls);
            Build.Box(root, new Vector3(11.1f, H + 0.05f, 2.4f), new Vector3(2f, 0.1f, 3.6f), Palette.WallLow * 0.6f);
            Build.Box(root, new Vector3(12.1f, H / 2, 2.4f), new Vector3(0.2f, H, 3.6f), Palette.Wall * 0.8f);
            Build.Box(root, new Vector3(11.1f, H / 2, 0.55f), new Vector3(2f, H, 0.2f), Palette.Wall * 0.8f);
            Build.Box(root, new Vector3(11.1f, H / 2, 4.25f), new Vector3(2f, H, 0.2f), Palette.Wall * 0.8f);
            Blocker(new Vector3(12.1f, H / 2, 2.4f), new Vector3(0.2f, H, 3.6f), Layers.Walls);
            Label(root, "LIFTS  >", new Vector3(12.0f, 2.1f, 2.4f), Vector3.left, 1.4f, Palette.Trim, 1.6f);

            // corridor runner strip
            var rm = Mats.Get(Palette.FloorAlt, 0.45f);
            for (int i = 0; i < 5; i++)
            {
                var r = Build.Prim(PrimitiveType.Cube, root, new Vector3(-12.5f + i * 5f, 0.004f, 2.4f), new Vector3(5f, 0.01f, 1.6f), rm);
                r.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ================================================================== walls

        void BuildWalls()
        {
            // north exterior with windows
            WallAlongX("W1 north", 10.6f, -15.15f, 10.15f, 0.3f, +1, new[]
            {
                Win(-13.8f, -11.8f, 0.9f, 2.2f), Win(-8.8f, -7.0f, 0.9f, 2.2f), Win(-5.9f, -4.1f, 0.9f, 2.2f), Win(-0.8f, 0.8f, 0.9f, 2.2f)
            });
            WallAlongX("W2 south", -3.6f, -15.15f, 10.15f, 0.3f, -1, new[]
            {
                Win(-13.7f, -11.9f, 0.9f, 2.2f), new Opening { a = -9.3f, b = -8.3f, sill = 1.6f, head = 2.2f, window = true, frosted = true }, Win(5.75f, 7.75f, 1.0f, 2.2f)
            });
            WallAlongZ("W3 west", -15f, -3.75f, 10.75f, 0.3f, +1, new[] { Door(1.8f, 3.0f, 2.1f) });
            WallAlongZ("W4 east", 10f, -3.75f, 10.75f, 0.3f, -1, new[] { Door(1.5f, 3.3f, 2.2f) });
            WallAlongX("W5 corridor north", 3.8f, -15f, 10f, 0.15f, 0, new[]
            {
                Door(-13.5f, -12.1f, 2.1f), Door(-5.6f, -3.6f, 2.4f), Door(-0.7f, 0.7f, 2.1f),
                new Opening { a = 0.95f, b = 2.0f, sill = 0.9f, head = 2.1f, window = true, glass = true },
                Door(3.4f, 4.4f, 2.1f), Door(6.6f, 7.6f, 2.1f)
            });
            WallAlongX("W6 corridor SW", 1.0f, -15f, -7.0f, 0.15f, 0, new[] { Door(-13.3f, -12.3f, 2.1f), Door(-9.2f, -8.0f, 2.1f) });
            WallAlongX("W7 corridor SE", 1.0f, 3.5f, 10f, 0.15f, 0, new[] { Door(4.2f, 5.2f, 2.1f) });
            WallAlongZ("W8", -10.6f, 3.8f, 10.6f, 0.15f, 0, null);
            WallAlongZ("W9", -2.2f, 3.8f, 10.6f, 0.15f, 0, null);
            WallAlongZ("W10", 2.2f, 3.8f, 10.6f, 0.15f, 0, null);
            WallAlongZ("W11", 5.6f, 3.8f, 10.6f, 0.15f, 0, null);
            WallAlongZ("W12", -10.6f, -3.6f, 1.0f, 0.15f, 0, null);
            WallAlongZ("W13", -7.0f, -3.6f, 1.0f, 0.15f, 0, null);
            WallAlongX("W14", -1.6f, -7.0f, -3.5f, 0.15f, 0, null);
            WallAlongZ("W15", -3.5f, -3.6f, -1.6f, 0.15f, 0, null);
            WallAlongZ("W16", 3.5f, -3.6f, 1.0f, 0.15f, 0, null);
            // the closed store behind the alcove: fill it so nobody sees into a void
            Build.Box(root, new Vector3(-5.25f, H / 2, -2.6f), new Vector3(3.4f, H, 1.9f), Palette.WallLow * 0.8f);
        }

        static Opening Win(float a, float b, float sill, float head) => new Opening { a = a, b = b, sill = sill, head = head, window = true };
        static Opening Door(float a, float b, float head) => new Opening { a = a, b = b, sill = 0, head = head };

        void WallAlongX(string name, float z, float x0, float x1, float t, int outside, Opening[] ops)
        {
            var w = new GameObject(name).transform;
            w.SetParent(root, false);
            w.localPosition = new Vector3(0, 0, z);
            Wall(w, x0, x1, t, outside, ops, false);
        }

        void WallAlongZ(string name, float x, float z0, float z1, float t, int outside, Opening[] ops)
        {
            // local +X runs along world +Z; local +Z points to world -X
            var w = new GameObject(name).transform;
            w.SetParent(root, false);
            w.localPosition = new Vector3(x, 0, 0);
            w.localEulerAngles = new Vector3(0, -90, 0);
            Wall(w, z0, z1, t, outside, ops, true);
        }

        void Wall(Transform w, float u0, float u1, float t, int outside, Opening[] ops, bool alongZ)
        {
            var list = new List<Opening>();
            if (ops != null) list.AddRange(ops);
            list.Sort((p, q) => p.a.CompareTo(q.a));
            float cur = u0;
            foreach (var o in list)
            {
                if (o.a > cur) Segment(w, cur, o.a, 0, H, t);
                // lintel above
                Segment(w, o.a, o.b, o.head, H, t);
                if (o.sill > 0) Segment(w, o.a, o.b, 0, o.sill, t);
                Frame(w, o, t);
                if (o.window)
                {
                    Window(w, o, t, outside, alongZ);
                    var pane = new GameObject("Pane collider");
                    pane.transform.SetParent(w, false);
                    pane.transform.localPosition = new Vector3((o.a + o.b) / 2, (o.sill + o.head) / 2, 0);
                    pane.AddComponent<BoxCollider>().size = new Vector3(o.b - o.a, o.head - o.sill, 0.05f);
                    pane.layer = Layers.Walls;
                }
                cur = o.b;
            }
            if (u1 > cur) Segment(w, cur, u1, 0, H, t);
        }

        void Segment(Transform w, float a, float b, float y0, float y1, float t)
        {
            float len = b - a, cx = (a + b) / 2;
            if (len <= 0.001f || y1 - y0 <= 0.001f) return;
            var holder = new GameObject("Seg").transform;
            holder.SetParent(w, false);
            holder.localPosition = new Vector3(cx, (y0 + y1) / 2, 0);
            var bc = holder.gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(len, y1 - y0, t);
            holder.gameObject.layer = Layers.Walls;
            const float dado = 1.1f;
            if (y0 < dado)
            {
                float top = Mathf.Min(dado, y1);
                Build.Box(w, new Vector3(cx, (y0 + top) / 2, 0), new Vector3(len, top - y0, t), WallLowC, default, 0.3f);
                if (y0 <= 0.001f) Build.Box(w, new Vector3(cx, 0.05f, 0), new Vector3(len, 0.1f, t + 0.025f), Palette.Trim * 0.8f);
                if (y1 > dado) Build.Box(w, new Vector3(cx, dado, 0), new Vector3(len, 0.045f, t + 0.03f), Palette.Trim);
            }
            if (y1 > dado)
            {
                float bot = Mathf.Max(dado, y0);
                Build.Box(w, new Vector3(cx, (bot + y1) / 2, 0), new Vector3(len, y1 - bot, t), WallC, default, 0.2f);
            }
        }

        void Frame(Transform w, Opening o, float t)
        {
            var c = Palette.Trim;
            float d = t + 0.04f;
            Build.Box(w, new Vector3(o.a + 0.025f, (o.sill + o.head) / 2, 0), new Vector3(0.05f, o.head - o.sill, d), c);
            Build.Box(w, new Vector3(o.b - 0.025f, (o.sill + o.head) / 2, 0), new Vector3(0.05f, o.head - o.sill, d), c);
            Build.Box(w, new Vector3((o.a + o.b) / 2, o.head - 0.025f, 0), new Vector3(o.b - o.a, 0.05f, d), c);
            if (o.sill > 0) Build.Box(w, new Vector3((o.a + o.b) / 2, o.sill + 0.02f, 0), new Vector3(o.b - o.a + 0.08f, 0.04f, d + 0.06f), c);
        }

        void Window(Transform w, Opening o, float t, int outside, bool alongZ)
        {
            float cx = (o.a + o.b) / 2, cy = (o.sill + o.head) / 2;
            float wdt = o.b - o.a, hgt = o.head - o.sill;
            if (o.frosted)
            {
                Build.Prim(PrimitiveType.Cube, w, new Vector3(cx, cy, 0), new Vector3(wdt, hgt, 0.02f), Mats.Glow(Palette.Trim, 0.15f));
                return;
            }
            // glass pane
            var glass = Mats.Additive(Tex.SoftDot(), Palette.A(Palette.Calm, 0.07f));
            Build.Quad(w, new Vector3(cx, cy, 0), new Vector2(wdt, hgt), glass);
            Build.Quad(w, new Vector3(cx, cy, 0), new Vector2(wdt, hgt), glass, new Vector3(0, 180, 0));
            Build.Box(w, new Vector3(cx, cy, 0), new Vector3(0.04f, hgt, 0.06f), Palette.Trim); // mullion
            if (o.glass)
            {
                // half-open blind on SR2 observation glazing
                for (int i = 0; i < 6; i++)
                    Build.Box(w, new Vector3(cx, o.head - 0.06f - i * 0.09f, 0.05f), new Vector3(wdt - 0.06f, 0.012f, 0.05f), Palette.Linen, new Vector3(35, 0, 0));
                return;
            }
            // night sky backdrop outside
            float off = 0.6f * outside;
            var sky = Mats.UnlitTex(Tex.NightSky(), Color.white * 1.1f);
            var bq = Build.Quad(w, new Vector3(cx, cy + 0.2f, off), new Vector2(wdt * 1.6f, hgt * 1.6f), sky, new Vector3(0, outside > 0 ? 0 : 180, 0));
            bq.name = "Sky";
            // window board
            Build.Box(w, new Vector3(cx, o.sill + 0.03f, -outside * (t / 2 + 0.08f)), new Vector3(wdt + 0.1f, 0.04f, 0.18f), Palette.Linen);
        }

        // ================================================================== doors

        void BuildDoors()
        {
            // SR1 sliding, SR2 sliding glazed, bathroom sliding
            SlidingDoor("D1 SR1", new Vector3(-12.8f, 0, 3.91f), 1.40f, 2.1f, Vector3.left * 1.35f, false, 0);
            SlidingDoor("D3 SR2", new Vector3(0f, 0, 3.91f), 1.40f, 2.1f, Vector3.right * 1.35f, true, 0);
            SlidingDoor("D7 Bath", new Vector3(-8.6f, 0, 0.89f), 1.20f, 2.1f, Vector3.left * 1.2f, false, 0);
            // hinged single doors: hinge x, leaf direction, swing into the room
            HingedDoor("D4 Med", new Vector3(4.4f, 0, 3.8f), Vector3.left, 1.0f, 2.1f, Vector3.forward, Palette.Wood);
            HingedDoor("D5 Sluice", new Vector3(6.6f, 0, 3.8f), Vector3.right, 1.0f, 2.1f, Vector3.forward, Palette.Wood);
            HingedDoor("D6 Family", new Vector3(-13.3f, 0, 1.0f), Vector3.right, 1.0f, 2.1f, Vector3.back, Palette.Wood);
            HingedDoor("D8 Staff", new Vector3(4.2f, 0, 1.0f), Vector3.right, 1.0f, 2.1f, Vector3.back, Palette.Wood);
            // entrance double doors swing out into the vestibule
            var d9 = HingedDoor("D9 Entrance", new Vector3(10f, 0, 1.5f), Vector3.forward, 0.9f, 2.2f, Vector3.right, Palette.Calm * 0.8f);
            AddLeaf(d9, new Vector3(10f, 0, 3.3f), Vector3.back, 0.9f, 2.2f, Vector3.right, Palette.Calm * 0.8f);
            d9.centre = new Vector3(10f, 0, 2.4f);
            d9.senseRadius = 2.0f;
            // fire exit: alarmed, stays shut
            var d10 = HingedDoor("D10 Fire exit", new Vector3(-15f, 0, 1.8f), Vector3.forward, 1.2f, 2.1f, Vector3.left, Palette.Critical * 0.75f);
            d10.auto = false;
        }

        Door SlidingDoor(string name, Vector3 centre, float width, float height, Vector3 travel, bool glazed, int _)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var door = go.AddComponent<Door>();
            door.centre = new Vector3(centre.x, 0, Mathf.Abs(centre.z - 3.89f) < 0.2f ? 3.8f : 1.0f);
            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(go.transform, false);
            leaf.localPosition = centre;
            if (glazed)
            {
                foreach (var sx in new[] { -1, 1 }) Build.Box(leaf, new Vector3(sx * (width / 2 - 0.04f), height / 2, 0), new Vector3(0.08f, height, 0.05f), Palette.Linen);
                Build.Box(leaf, new Vector3(0, height - 0.04f, 0), new Vector3(width, 0.08f, 0.05f), Palette.Linen);
                Build.Box(leaf, new Vector3(0, 0.1f, 0), new Vector3(width, 0.2f, 0.05f), Palette.Linen);
                var g = Mats.Additive(Tex.SoftDot(), Palette.A(Palette.Calm, 0.1f));
                Build.Quad(leaf, new Vector3(0, height / 2, 0), new Vector2(width - 0.16f, height - 0.28f), g);
                Build.Quad(leaf, new Vector3(0, height / 2, 0), new Vector2(width - 0.16f, height - 0.28f), g, new Vector3(0, 180, 0));
                // frosted manifestation band
                Build.Box(leaf, new Vector3(0, 1.2f, 0), new Vector3(width - 0.16f, 0.12f, 0.03f), Palette.A(Palette.Linen, 1f) * 0.9f);
            }
            else
            {
                Build.Box(leaf, new Vector3(0, height / 2, 0), new Vector3(width, height, 0.05f), Palette.Wood, default, 0.45f);
                Build.Box(leaf, new Vector3(0.1f, 1.45f, 0), new Vector3(0.18f, 0.7f, 0.055f), Palette.Calm * 0.6f); // vision strip
                Build.Box(leaf, new Vector3(width / 2 - 0.12f, 1.05f, 0), new Vector3(0.03f, 0.35f, 0.1f), Palette.Metal);
            }
            Build.Box(go.transform, centre + new Vector3(travel.x / 2, height + 0.06f, 0), new Vector3(width + Mathf.Abs(travel.x), 0.08f, 0.1f), Palette.Metal); // track
            var col = leaf.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, height / 2, 0);
            col.size = new Vector3(width, height, 0.08f);
            leaf.gameObject.layer = Layers.Walls;
            door.AddSlidingLeaf(leaf, travel);
            doors.Add(door);
            return door;
        }

        Door HingedDoor(string name, Vector3 hinge, Vector3 leafDir, float width, float height, Vector3 into, Color c)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var door = go.AddComponent<Door>();
            door.centre = hinge + leafDir * width / 2;
            AddLeaf(door, hinge, leafDir, width, height, into, c);
            doors.Add(door);
            return door;
        }

        void AddLeaf(Door door, Vector3 hinge, Vector3 leafDir, float width, float height, Vector3 into, Color c)
        {
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(door.transform, false);
            pivot.localPosition = hinge;
            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(pivot, false);
            leaf.localRotation = Quaternion.Euler(0, -Mathf.Atan2(leafDir.z, leafDir.x) * Mathf.Rad2Deg, 0);
            Build.Box(leaf, new Vector3(width / 2, height / 2, 0), new Vector3(width - 0.02f, height, 0.05f), c, default, 0.45f);
            Build.Box(leaf, new Vector3(width / 2 + 0.1f, 1.45f, 0), new Vector3(0.16f, 0.6f, 0.055f), Palette.Calm * 0.55f);
            Build.Box(leaf, new Vector3(width - 0.12f, 1.05f, 0), new Vector3(0.12f, 0.03f, 0.12f), Palette.Metal);
            Build.Box(leaf, new Vector3(width / 2, 0.15f, 0), new Vector3(width - 0.06f, 0.28f, 0.056f), Palette.Metal * 0.9f); // kick plate
            var col = leaf.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(width / 2, height / 2, 0);
            col.size = new Vector3(width, height, 0.08f);
            leaf.gameObject.layer = Layers.Walls;
            // choose the swing sign that turns the leaf towards "into"
            var plus = Quaternion.Euler(0, 90, 0) * leafDir;
            float swing = Vector3.Dot(plus, into) > 0 ? 90f : -90f;
            door.AddHingedLeaf(pivot, swing);
        }

        // ================================================================== nurses' station

        void BuildStation()
        {
            var st = new GameObject("Nurses station").transform;
            st.SetParent(root, false);
            // counter
            Solid(Build.Box(st, new Vector3(0, 0.5f, 0), new Vector3(4.8f, 1.0f, 0.7f), Palette.WallLow));
            Build.Box(st, new Vector3(0, 1.02f, -0.05f), new Vector3(5.0f, 0.05f, 0.85f), Palette.Wood, default, 0.5f);
            Build.Box(st, new Vector3(0, 1.2f, 0.3f), new Vector3(5.0f, 0.05f, 0.25f), Palette.Wood, default, 0.5f);
            Build.Box(st, new Vector3(0, 1.1f, 0.38f), new Vector3(4.9f, 0.18f, 0.06f), Palette.Trim);
            Glow(st, new Vector3(0, 1.16f, 0.43f), new Vector3(4.8f, 0.02f, 0.02f), Palette.Cyan, 2.2f);
            for (int i = 0; i < 3; i++)
            {
                float x = -1.6f + i * 1.6f;
                Build.Box(st, new Vector3(x, 1.33f, -0.05f), new Vector3(0.6f, 0.38f, 0.04f), Palette.MetalDark);
                Glow(st, new Vector3(x, 1.33f, -0.075f), new Vector3(0.54f, 0.32f, 0.01f), i == 1 ? Palette.Calm : Palette.Screen, 1.3f);
                Build.Box(st, new Vector3(x, 1.1f, -0.03f), new Vector3(0.06f, 0.16f, 0.06f), Palette.MetalDark);
                Build.Box(st, new Vector3(x, 1.055f, -0.3f), new Vector3(0.44f, 0.02f, 0.15f), Palette.MetalDark);
                // office chair
                // high station stool with a foot ring (the counter is tall)
                Build.Cyl(st, new Vector3(x, 0.6f, -0.92f), new Vector3(0.46f, 0.05f, 0.46f), Palette.Shadow);
                Build.Box(st, new Vector3(x, 0.92f, -1.15f), new Vector3(0.4f, 0.42f, 0.06f), Palette.Shadow);
                Build.Cyl(st, new Vector3(x, 0.3f, -0.92f), new Vector3(0.05f, 0.3f, 0.05f), Palette.MetalDark);
                Build.Cyl(st, new Vector3(x, 0.33f, -0.85f), new Vector3(0.44f, 0.012f, 0.3f), Palette.MetalDark);
                Build.Cyl(st, new Vector3(x, 0.02f, -0.92f), new Vector3(0.5f, 0.02f, 0.5f), Palette.MetalDark);
            }
            // phone, mugs, folders
            Build.Box(st, new Vector3(0.85f, 1.07f, -0.2f), new Vector3(0.22f, 0.06f, 0.18f), Palette.Shadow);
            Glow(st, new Vector3(0.85f, 1.105f, -0.2f), new Vector3(0.08f, 0.005f, 0.05f), Palette.Good, 1.2f);
            Build.Cyl(st, new Vector3(-2.1f, 1.1f, -0.2f), new Vector3(0.09f, 0.06f, 0.09f), Palette.Critical * 0.85f);
            Build.Cyl(st, new Vector3(2.0f, 1.1f, -0.1f), new Vector3(0.09f, 0.06f, 0.09f), Palette.Linen);
            Build.Box(st, new Vector3(2.15f, 1.15f, 0.1f), new Vector3(0.3f, 0.18f, 0.24f), Palette.Accent * 0.9f);
            // desk lamp
            Build.Cyl(st, new Vector3(-1.0f, 1.06f, 0.15f), new Vector3(0.18f, 0.02f, 0.18f), Palette.MetalDark);
            Build.Cyl(st, new Vector3(-1.0f, 1.3f, 0.15f), new Vector3(0.03f, 0.25f, 0.03f), Palette.MetalDark);
            Build.Prim(PrimitiveType.Sphere, st, new Vector3(-1.0f, 1.55f, 0.1f), new Vector3(0.22f, 0.14f, 0.22f), Mats.Glow(Palette.LampWarm, 3f));

            // back wall: drug chart rack, whiteboard, intercom
            Build.Box(st, new Vector3(-1.6f, 1.2f, -3.42f), new Vector3(1.0f, 0.8f, 0.06f), Palette.MetalDark);
            for (int i = 0; i < 7; i++) Build.Box(st, new Vector3(-2.0f + i * 0.13f, 1.2f, -3.37f), new Vector3(0.1f, 0.62f, 0.05f), Palette.Blankets[i]);
            Build.Box(st, new Vector3(1.0f, 1.6f, -3.43f), new Vector3(2.0f, 1.0f, 0.04f), Palette.Linen, default, 0.7f);
            Build.Box(st, new Vector3(1.0f, 1.6f, -3.45f), new Vector3(2.08f, 1.08f, 0.03f), Palette.Metal);
            var wb = Label(st, "PATIENT STATUS", new Vector3(1.0f, 2.0f, -3.40f), Vector3.forward, 0.9f, Palette.Panel, 1.8f);
            for (int i = 0; i < 6; i++)
            {
                Build.Box(st, new Vector3(0.15f, 1.85f - i * 0.12f, -3.405f), new Vector3(0.12f, 0.06f, 0.01f), Palette.Blankets[i]);
                Build.Box(st, new Vector3(0.85f, 1.85f - i * 0.12f, -3.405f), new Vector3(1.1f, 0.012f, 0.01f), Palette.MetalDark);
            }
            Build.Box(st, new Vector3(2.7f, 1.35f, -3.43f), new Vector3(0.18f, 0.28f, 0.05f), Palette.MetalDark);
            Glow(st, new Vector3(2.7f, 1.42f, -3.40f), new Vector3(0.12f, 0.06f, 0.01f), Palette.Good, 1f);
            // crash trolley
            var ct = new GameObject("Crash trolley").transform;
            ct.SetParent(st, false);
            ct.localPosition = new Vector3(2.9f, 0, -1.3f);
            Solid(Build.Box(ct, new Vector3(0, 0.55f, 0), new Vector3(0.55f, 0.9f, 0.6f), Palette.Critical * 0.85f));
            for (int d = 0; d < 4; d++) Build.Box(ct, new Vector3(0, 0.25f + d * 0.2f, -0.31f), new Vector3(0.45f, 0.03f, 0.02f), Palette.Linen);
            Build.Box(ct, new Vector3(0, 1.08f, 0), new Vector3(0.4f, 0.16f, 0.3f), Palette.Accent);
            Glow(ct, new Vector3(0, 1.1f, -0.16f), new Vector3(0.18f, 0.08f, 0.01f), Palette.Good, 1.3f);
            // notes trolley
            Solid(Build.Box(st, new Vector3(-2.8f, 0.55f, -2.6f), new Vector3(0.7f, 1.1f, 0.45f), Palette.MetalDark));
            for (int i = 0; i < 6; i++) Build.Box(st, new Vector3(-3.05f + i * 0.1f, 1.18f, -2.6f), new Vector3(0.06f, 0.25f, 0.35f), Palette.Blankets[i]);
            // plants on the hub edges
            foreach (var px in new[] { -3.1f, 3.1f })
            {
                Build.Cyl(st, new Vector3(px, 0.25f, -3.2f), new Vector3(0.4f, 0.25f, 0.4f), Palette.Trim);
                Build.Ball(st, new Vector3(px, 0.75f, -3.2f), new Vector3(0.6f, 0.7f, 0.6f), Palette.Plant);
                Build.Ball(st, new Vector3(px + 0.15f, 1.05f, -3.25f), new Vector3(0.38f, 0.45f, 0.38f), Palette.PlantDark);
            }
            // hanging sign + annunciator
            Build.Box(st, new Vector3(0, 2.35f, 0.6f), new Vector3(1.3f, 0.3f, 0.06f), Palette.Panel);
            Build.Box(st, new Vector3(-0.5f, 2.6f, 0.6f), new Vector3(0.01f, 0.2f, 0.01f), Palette.Metal);
            Build.Box(st, new Vector3(0.5f, 2.6f, 0.6f), new Vector3(0.01f, 0.2f, 0.01f), Palette.Metal);
            annunciator = Label(st, "", new Vector3(0, 2.35f, 0.565f), Vector3.back, 1.3f, Palette.Accent, 1.2f);
            var back = Label(st, "NURSES' STATION", new Vector3(0, 2.35f, 0.635f), Vector3.forward, 0.9f, Palette.Trim, 1.2f);
        }

        // ================================================================== rooms

        void BuildRooms()
        {
            // --- Bay A curtain rails and bunched curtains
            foreach (var b in new[] { 0, 1, 3, 4 })
            {
                var s = WardLayout.Beds[b];
                bool east = s.pos.x > -6f;
                float wallX = east ? -2.3f : -10.5f;
                float headX = s.pos.x + (east ? 1.06f : -1.06f);
                float footX = s.pos.x + (east ? -1.06f : 1.06f) + (east ? -0.5f : 0.5f);
                float z0 = s.pos.z - 1.5f, z1 = s.pos.z + 1.5f;
                Build.Box(root, new Vector3((wallX + footX) / 2, 2.4f, z0), new Vector3(Mathf.Abs(footX - wallX), 0.03f, 0.03f), Palette.Metal);
                Build.Box(root, new Vector3((wallX + footX) / 2, 2.4f, z1), new Vector3(Mathf.Abs(footX - wallX), 0.03f, 0.03f), Palette.Metal);
                Build.Box(root, new Vector3(footX, 2.4f, s.pos.z), new Vector3(0.03f, 0.03f, 3f), Palette.Metal);
                var cc = b % 2 == 0 ? Palette.Curtain : Palette.CurtainAlt;
                foreach (var zz in new[] { z0, z1 })
                    for (int k = 0; k < 4; k++)
                        Build.Pill(root, new Vector3(wallX + (east ? -0.15f - k * 0.16f : 0.15f + k * 0.16f), 1.45f, zz + (k % 2 == 0 ? 0.03f : -0.03f)), new Vector3(0.16f, 0.95f, 0.16f), cc);
            }

            // --- SR1: Henk's recliner family chair, photos, tealight
            var rec = new GameObject("Family recliner").transform;
            rec.SetParent(root, false);
            rec.localPosition = new Vector3(-11.4f, 0, 8.6f);
            rec.localEulerAngles = new Vector3(0, 270, 0);
            Solid(Build.Box(rec, new Vector3(0, 0.3f, 0), new Vector3(0.75f, 0.5f, 0.75f), Palette.CurtainAlt * 0.8f));
            Build.Box(rec, new Vector3(0, 0.75f, -0.33f), new Vector3(0.75f, 0.75f, 0.15f), Palette.CurtainAlt * 0.8f);
            Build.Box(rec, new Vector3(-0.36f, 0.6f, 0), new Vector3(0.1f, 0.3f, 0.7f), Palette.CurtainAlt * 0.7f);
            Build.Box(rec, new Vector3(0.36f, 0.6f, 0), new Vector3(0.1f, 0.3f, 0.7f), Palette.CurtainAlt * 0.7f);
            Build.Box(rec, new Vector3(0, 0.6f, 0.1f), new Vector3(0.55f, 0.06f, 0.45f), Palette.Blankets[5]);

            // --- SR2: orientation board and crash mats
            Build.Box(root, new Vector3(2.11f, 1.5f, 7.5f), new Vector3(0.04f, 0.6f, 0.9f), Palette.Linen);
            Label(root, "TONIGHT\nTuesday\nWard 4B", new Vector3(2.08f, 1.5f, 7.5f), Vector3.left, 0.8f, Palette.Panel, 0.8f).rectTransform.sizeDelta = new Vector2(0.8f, 0.5f);
            foreach (var sx in new[] { -0.95f, 0.95f })
                Build.Box(root, new Vector3(sx, 0.02f, 9.3f), new Vector3(0.8f, 0.04f, 1.9f), Palette.Calm * 0.7f);

            // --- Medication room
            Solid(Build.Box(root, new Vector3(5.2f, 0.45f, 7.05f), new Vector3(0.65f, 0.9f, 5.5f), Palette.Linen * 0.85f));
            Build.Box(root, new Vector3(5.2f, 0.92f, 7.05f), new Vector3(0.7f, 0.04f, 5.55f), Palette.Metal);
            Build.Box(root, new Vector3(5.32f, 1.85f, 7.05f), new Vector3(0.4f, 0.7f, 5.4f), Palette.Linen * 0.9f);
            for (int i = 0; i < 6; i++) Build.Box(root, new Vector3(5.11f, 1.85f, 4.65f + i * 0.9f), new Vector3(0.02f, 0.66f, 0.02f), Palette.Metal);
            Build.Box(root, new Vector3(4.0f, 1.5f, 10.42f), new Vector3(0.6f, 0.6f, 0.06f), Palette.Critical * 0.8f); // CD cupboard
            Label(root, "CD", new Vector3(4.0f, 1.55f, 10.38f), Vector3.back, 1.4f, Palette.Linen, 0.5f);
            Solid(Build.Box(root, new Vector3(2.7f, 0.43f, 9.9f), new Vector3(0.6f, 0.85f, 0.6f), Palette.Linen));
            Glow(root, new Vector3(2.7f, 0.75f, 9.59f), new Vector3(0.12f, 0.05f, 0.01f), Palette.Good, 1.5f);
            for (int i = 0; i < 3; i++) Build.Box(root, new Vector3(2.42f, 0.8f + i * 0.45f, 6.5f), new Vector3(0.35f, 0.03f, 2.4f), Palette.Metal);
            for (int i = 0; i < 9; i++) Build.Box(root, new Vector3(2.42f, 0.92f + (i % 3) * 0.45f, 5.6f + (i / 3) * 0.7f), new Vector3(0.18f, 0.2f, 0.4f), Palette.Linen * 0.95f);

            // --- Sluice / linen
            for (int i = 0; i < 4; i++) Build.Box(root, new Vector3(6.0f, 0.3f + i * 0.5f, 7.25f), new Vector3(0.5f, 0.03f, 4.5f), Palette.Metal);
            for (int i = 0; i < 12; i++) Build.Box(root, new Vector3(6.0f, 0.42f + (i % 4) * 0.5f, 5.4f + (i / 4) * 1.4f), new Vector3(0.42f, 0.2f, 1.1f), i % 3 == 0 ? Palette.Blankets[2] : Palette.Linen);
            Blocker(new Vector3(6.0f, 1f, 7.25f), new Vector3(0.5f, 2f, 4.5f));
            Solid(Build.Box(root, new Vector3(9.4f, 0.5f, 9.9f), new Vector3(0.7f, 1.0f, 0.7f), Palette.Linen));
            Build.Box(root, new Vector3(9.6f, 0.9f, 6.0f), new Vector3(0.5f, 0.12f, 0.6f), Palette.Linen);
            Solid(Build.Box(root, new Vector3(9.6f, 0.35f, 4.4f), new Vector3(0.45f, 0.7f, 0.45f), Palette.Warn));
            Solid(Build.Box(root, new Vector3(9.6f, 0.35f, 4.95f), new Vector3(0.45f, 0.7f, 0.45f), Palette.High));

            // --- Family room
            Sofa(new Vector3(-12.8f, 0, -3.0f), 0, Palette.CurtainAlt * 0.75f);
            Armchair(new Vector3(-14.2f, 0, -1.3f), 90, Palette.Curtain * 0.7f);
            Armchair(new Vector3(-11.4f, 0, -1.3f), 270, Palette.Curtain * 0.7f);
            Solid(Build.Box(root, new Vector3(-12.8f, 0.22f, -1.4f), new Vector3(0.9f, 0.44f, 0.6f), Palette.Wood));
            Build.Box(root, new Vector3(-12.6f, 0.5f, -1.4f), new Vector3(0.22f, 0.12f, 0.12f), Palette.Linen);
            Build.Cyl(root, new Vector3(-14.4f, 0.75f, -3.0f), new Vector3(0.04f, 0.75f, 0.04f), Palette.MetalDark);
            Build.Prim(PrimitiveType.Cylinder, root, new Vector3(-14.4f, 1.55f, -3.0f), new Vector3(0.4f, 0.15f, 0.4f), Mats.Glow(Palette.LampWarm, 1.2f));
            Build.Box(root, new Vector3(-10.73f, 1.6f, -1.3f), new Vector3(0.03f, 0.6f, 0.9f), Palette.Plant * 0.8f); // picture

            // --- Bathroom
            Solid(Build.Box(root, new Vector3(-10.2f, 0.22f, -3.1f), new Vector3(0.4f, 0.44f, 0.6f), Palette.Linen));
            Build.Box(root, new Vector3(-10.2f, 0.65f, -3.4f), new Vector3(0.4f, 0.4f, 0.15f), Palette.Linen);
            Build.Box(root, new Vector3(-9.85f, 0.75f, -3.0f), new Vector3(0.04f, 0.04f, 0.7f), Palette.Metal);
            Build.Box(root, new Vector3(-7.65f, 0.02f, -2.85f), new Vector3(1.1f, 0.04f, 1.3f), Palette.Linen * 0.9f);
            Build.Box(root, new Vector3(-10.4f, 0.85f, -0.4f), new Vector3(0.35f, 0.12f, 0.5f), Palette.Linen);
            Build.Box(root, new Vector3(-7.09f, 1.9f, -2.6f), new Vector3(0.05f, 0.1f, 0.1f), Palette.Linen);
            Build.Cyl(root, new Vector3(-7.12f, 1.0f, -2.6f), new Vector3(0.008f, 0.9f, 0.008f), Palette.Critical);
            Build.Box(root, new Vector3(-7.12f, 0.12f, -2.6f), new Vector3(0.05f, 0.05f, 0.05f), Palette.Critical);

            // --- Staff room
            Solid(Build.Box(root, new Vector3(9.6f, 0.45f, -1.95f), new Vector3(0.6f, 0.9f, 2.7f), Palette.Wood * 0.9f));
            Build.Box(root, new Vector3(9.6f, 0.92f, -1.95f), new Vector3(0.62f, 0.04f, 2.72f), Palette.Linen * 0.9f);
            Build.Box(root, new Vector3(9.75f, 1.85f, -1.95f), new Vector3(0.35f, 0.6f, 2.7f), Palette.Wood * 0.9f);
            Build.Cyl(root, new Vector3(9.55f, 1.04f, -1.8f), new Vector3(0.16f, 0.1f, 0.16f), Palette.Linen); // kettle
            Build.Box(root, new Vector3(9.55f, 1.07f, -1.68f), new Vector3(0.03f, 0.1f, 0.05f), Palette.MetalDark);
            Glow(root, new Vector3(9.55f, 0.99f, -1.88f), new Vector3(0.03f, 0.02f, 0.01f), Palette.Critical, 1.5f);
            for (int i = 0; i < 4; i++) Build.Cyl(root, new Vector3(9.5f, 0.99f, -2.6f + i * 0.12f), new Vector3(0.07f, 0.05f, 0.07f), Palette.Blankets[i]);
            Solid(Build.Box(root, new Vector3(9.55f, 0.9f, -0.3f), new Vector3(0.7f, 1.8f, 0.6f), Palette.Linen));
            Sofa(new Vector3(6.75f, 0, -3.05f), 0, Palette.ScrubNurse * 0.6f);
            Solid(Build.Box(root, new Vector3(6.3f, 0.72f, -1.0f), new Vector3(1.2f, 0.05f, 0.8f), Palette.Wood));
            Build.Cyl(root, new Vector3(6.3f, 0.36f, -1.0f), new Vector3(0.08f, 0.36f, 0.08f), Palette.MetalDark);
            foreach (var (dx, dz) in new[] { (-0.85f, 0f), (0.85f, 0f), (0f, -0.65f), (0f, 0.65f) })
            {
                Build.Box(root, new Vector3(6.3f + dx, 0.45f, -1.0f + dz), new Vector3(0.42f, 0.05f, 0.42f), Palette.Shadow);
                Build.Box(root, new Vector3(6.3f + dx * 1.2f, 0.7f, -1.0f + dz * 1.25f), dx != 0 ? new Vector3(0.05f, 0.45f, 0.42f) : new Vector3(0.42f, 0.45f, 0.05f), Palette.Shadow);
            }
            for (int i = 0; i < 4; i++)
            {
                Solid(Build.Box(root, new Vector3(3.8f, 0.95f, -3.1f + i * 0.55f), new Vector3(0.45f, 1.9f, 0.5f), Color.Lerp(Palette.MetalDark, Palette.Calm, 0.25f)));
                Build.Box(root, new Vector3(4.03f, 1.5f, -3.1f + i * 0.55f), new Vector3(0.01f, 0.05f, 0.15f), Palette.Trim);
            }
        }

        void Sofa(Vector3 pos, float yaw, Color c)
        {
            var s = new GameObject("Sofa").transform;
            s.SetParent(root, false);
            s.localPosition = pos;
            s.localEulerAngles = new Vector3(0, yaw, 0);
            Solid(Build.Box(s, new Vector3(0, 0.25f, 0), new Vector3(1.9f, 0.45f, 0.8f), c));
            Build.Box(s, new Vector3(0, 0.7f, -0.33f), new Vector3(1.9f, 0.55f, 0.18f), c * 0.9f);
            Build.Box(s, new Vector3(-0.9f, 0.55f, 0), new Vector3(0.14f, 0.25f, 0.8f), c * 0.85f);
            Build.Box(s, new Vector3(0.9f, 0.55f, 0), new Vector3(0.14f, 0.25f, 0.8f), c * 0.85f);
            Build.Box(s, new Vector3(-0.45f, 0.5f, 0.05f), new Vector3(0.85f, 0.08f, 0.65f), c * 1.05f);
            Build.Box(s, new Vector3(0.45f, 0.5f, 0.05f), new Vector3(0.85f, 0.08f, 0.65f), c * 1.05f);
        }

        void Armchair(Vector3 pos, float yaw, Color c)
        {
            var s = new GameObject("Armchair").transform;
            s.SetParent(root, false);
            s.localPosition = pos;
            s.localEulerAngles = new Vector3(0, yaw, 0);
            Solid(Build.Box(s, new Vector3(0, 0.25f, 0), new Vector3(0.8f, 0.45f, 0.8f), c));
            Build.Box(s, new Vector3(0, 0.7f, -0.33f), new Vector3(0.8f, 0.55f, 0.16f), c * 0.9f);
            Build.Box(s, new Vector3(-0.36f, 0.55f, 0), new Vector3(0.12f, 0.25f, 0.8f), c * 0.85f);
            Build.Box(s, new Vector3(0.36f, 0.55f, 0), new Vector3(0.12f, 0.25f, 0.8f), c * 0.85f);
        }

        // ================================================================== corridor dressing

        void BuildCorridor()
        {
            // handrails on both corridor walls (skip door openings roughly)
            foreach (var (z, x0, x1) in new[] { (3.72f, -15f, 10f), (1.08f, -15f, -7f), (1.08f, 3.5f, 10f) })
                Build.Box(root, new Vector3((x0 + x1) / 2, 0.9f, z), new Vector3(x1 - x0 - 0.2f, 0.05f, 0.05f), Palette.Trim * 0.9f);
            // hand gel by the doors
            foreach (var p in new[] { new Vector3(-11.9f, 1.3f, 3.71f), new Vector3(-3.4f, 1.3f, 3.71f), new Vector3(-0.95f, 1.3f, 3.71f), new Vector3(3.2f, 1.3f, 3.71f), new Vector3(7.8f, 1.3f, 3.71f), new Vector3(9.9f, 1.3f, 3.6f) })
            {
                Build.Box(root, p, new Vector3(0.12f, 0.22f, 0.1f), Palette.Linen);
                Glow(root, p + new Vector3(0, 0.05f, -0.055f), new Vector3(0.05f, 0.02f, 0.01f), Palette.Cyan, 1.5f);
            }
            // night-light strips beside doors at skirting height
            foreach (var x in new[] { -12.0f, -3.4f, -0.9f, 3.25f, 7.75f })
                Glow(root, new Vector3(x, 0.3f, 3.715f), new Vector3(0.4f, 0.06f, 0.01f), Palette.Calm, 1.4f);
            foreach (var x in new[] { -12.1f, -8.0f, 5.4f })
                Glow(root, new Vector3(x - 0.3f, 0.3f, 1.085f), new Vector3(0.4f, 0.06f, 0.01f), Palette.Calm, 1.4f, new Vector3(0, 180, 0));
            // linen skip
            Solid(Build.Box(root, new Vector3(8.5f, 0.5f, 1.35f), new Vector3(0.9f, 0.9f, 0.45f), Palette.Calm * 0.7f));
            Build.Box(root, new Vector3(8.5f, 0.97f, 1.35f), new Vector3(0.85f, 0.06f, 0.4f), Palette.Linen);
            // over-door call lights
            CallDome("Side room 1", new Vector3(-12.8f, 2.35f, 3.70f));
            CallDome("Bay A", new Vector3(-4.6f, 2.55f, 3.70f) + Vector3.up * 0.0f);
            CallDome("Side room 2", new Vector3(0f, 2.35f, 3.70f));
            CallDome("Bathroom", new Vector3(-8.6f, 2.35f, 1.09f));
            CallDome("Corridor bay", new Vector3(-5.25f, 2.35f, -1.51f));
            // exit signs
            Glow(root, new Vector3(9.84f, 2.38f, 2.4f), new Vector3(0.02f, 0.16f, 0.5f), Palette.Good, 2.5f);
            Label(root, "EXIT", new Vector3(9.82f, 2.38f, 2.4f), Vector3.left, 1.1f, Palette.Panel, 0.5f);
            Glow(root, new Vector3(-14.84f, 2.38f, 2.4f), new Vector3(0.02f, 0.16f, 0.6f), Palette.Good, 2.5f);
            Label(root, "FIRE EXIT", new Vector3(-14.82f, 2.38f, 2.4f), Vector3.right, 0.9f, Palette.Panel, 0.6f);
            // push bar on the fire door
            Build.Box(root, new Vector3(-14.82f, 1.0f, 2.4f), new Vector3(0.08f, 0.06f, 1.0f), Palette.Metal);
            // a wheelchair parked by the entrance for life
            var wc = new GameObject("Wheelchair").transform;
            wc.SetParent(root, false);
            wc.localPosition = new Vector3(9.3f, 0, 3.45f);
            wc.localEulerAngles = new Vector3(0, 200, 0);
            Build.Box(wc, new Vector3(0, 0.5f, 0), new Vector3(0.45f, 0.05f, 0.45f), Palette.Shadow);
            Build.Box(wc, new Vector3(0, 0.75f, -0.22f), new Vector3(0.45f, 0.45f, 0.04f), Palette.Shadow);
            foreach (var sx in new[] { -0.26f, 0.26f })
                Build.Cyl(wc, new Vector3(sx, 0.3f, -0.05f), new Vector3(0.58f, 0.015f, 0.58f), Palette.Metal, new Vector3(0, 0, 90));
            Blocker(new Vector3(9.3f, 0.5f, 3.45f), new Vector3(0.6f, 1f, 0.6f));
        }

        void CallDome(string room, Vector3 pos)
        {
            Build.Box(root, pos + new Vector3(0, 0, 0), new Vector3(0.18f, 0.08f, 0.06f), Palette.Metal);
            var m = Mats.Glow(Palette.Accent, 0f);
            var d = Build.Prim(PrimitiveType.Sphere, root, pos + new Vector3(0, -0.06f, 0), new Vector3(0.12f, 0.08f, 0.12f), m);
            d.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            callDomes[room] = m;
        }

        // ================================================================== signs

        void BuildSigns()
        {
            Sign("SIDE ROOM 1  ·  BED 6", new Vector3(-12.8f, 2.25f, 3.70f), Vector3.back);
            Sign("BAY A  ·  BEDS 1 2 4 5", new Vector3(-4.6f, 2.62f, 3.70f), Vector3.back, 1.2f);
            Sign("SIDE ROOM 2  ·  BED 3", new Vector3(0f, 2.25f, 3.70f), Vector3.back);
            Sign("MEDICATION ROOM", new Vector3(3.9f, 2.25f, 3.70f), Vector3.back);
            Sign("SLUICE / LINEN", new Vector3(7.1f, 2.25f, 3.70f), Vector3.back);
            Sign("FAMILY ROOM", new Vector3(-12.8f, 2.25f, 1.10f), Vector3.forward);
            Sign("BATHROOM", new Vector3(-8.6f, 2.25f, 1.10f), Vector3.forward);
            Sign("STAFF ROOM", new Vector3(4.7f, 2.25f, 1.10f), Vector3.forward);
            Sign("WARD 4B  ·  ACUTE MEDICINE", new Vector3(10.17f, 2.45f, 2.4f), Vector3.right, 1.5f);
            Sign("BED 7", new Vector3(-6.91f, 2.25f, -0.3f), Vector3.right, 0.5f);
        }

        // ================================================================== lights

        void BuildLights()
        {
            var moonGo = new GameObject("Moon");
            moonGo.transform.SetParent(root, false);
            moonGo.transform.rotation = Quaternion.Euler(32f, 200f, 0f);
            moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = Palette.MoonLight;
            moon.intensity = 0.7f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Palette.NightHorizon, new Color(0.5f, 0.52f, 0.6f), 0.55f) * 0.95f;
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.NightHorizon, new Color(0.42f, 0.4f, 0.42f), 0.55f) * 0.95f;
            RenderSettings.ambientGroundColor = Palette.Shadow;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            // moon shafts through the north windows
            var shaftMat = Mats.Additive(Tex.Shaft(), Palette.A(Palette.MoonLight, 0.13f));
            foreach (var wx in new[] { -12.8f, -7.9f, -5.0f, 0f })
                Build.Quad(root, new Vector3(wx, 1.15f, 9.6f), new Vector2(1.6f, 3.4f), shaftMat, new Vector3(48f, 200f, 0));
            var moonMat = Mats.Additive(Tex.MoonDisc(), Palette.Moon * 1.6f);
            Build.Quad(root, new Vector3(-4.6f, 2.5f, 11.15f), new Vector2(0.55f, 0.55f), moonMat);

            // corridor downlights with ceiling panels
            foreach (var x in new[] { -13f, -9f, -5f, 0f, 5f, 9f })
            {
                Build.PointLight(root, new Vector3(x, 2.5f, 2.4f), Color.Lerp(Palette.Calm, Palette.LampWarm, 0.45f), 1.45f, 5.5f);
                Panel(new Vector3(x, 2.68f, 2.4f), 0.9f);
            }
            // station
            var lamp = new GameObject("Desk lamp").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = new Vector3(-1.0f, 1.55f, 0.05f);
            lamp.transform.localEulerAngles = new Vector3(70, 180, 0);
            lamp.type = LightType.Spot; lamp.spotAngle = 85; lamp.range = 4.5f; lamp.intensity = 4f; lamp.color = Palette.LampWarm; lamp.shadows = LightShadows.Soft;
            Build.PointLight(root, new Vector3(0, 2.4f, -1.6f), Palette.LampWarm, 1.6f, 5.5f);
            Panel(new Vector3(0, 2.68f, -1.6f), 0.6f);
            Build.PointLight(root, new Vector3(0, 1.3f, -0.6f), Palette.Screen, 0.5f, 2.2f);
            // bay and side-room night lights
            Build.PointLight(root, new Vector3(-4.6f, 0.4f, 4.2f), Palette.Calm, 0.6f, 3.5f);
            Build.PointLight(root, new Vector3(-8.4f, 0.4f, 4.2f), Palette.Calm, 0.4f, 3f);
            Build.PointLight(root, new Vector3(1.6f, 0.3f, 4.2f), Palette.Accent, 0.6f, 3f);
            var henk = new GameObject("Henk lamp").AddComponent<Light>();
            henk.transform.SetParent(root, false);
            henk.transform.localPosition = new Vector3(-13.6f, 2.0f, 9.6f);
            henk.transform.LookAt(root.TransformPoint(new Vector3(-12.3f, 0.6f, 8.6f)));
            henk.type = LightType.Spot; henk.spotAngle = 80; henk.range = 4.5f; henk.intensity = 2.6f; henk.color = Palette.LampWarm; henk.shadows = LightShadows.Soft;
            var fat = new GameObject("Fatima lamp").AddComponent<Light>();
            fat.transform.SetParent(root, false);
            fat.transform.localPosition = new Vector3(-10.2f, 2.0f, 5.7f);
            fat.transform.LookAt(root.TransformPoint(new Vector3(-9.6f, 0.6f, 5.7f)));
            fat.type = LightType.Spot; fat.spotAngle = 75; fat.range = 4f; fat.intensity = 2.6f; fat.color = Palette.LampWarm; fat.shadows = LightShadows.None;
            // exit spill, vestibule
            Build.PointLight(root, new Vector3(-14.6f, 2.3f, 2.4f), Palette.Good, 0.6f, 2.5f);
            Build.PointLight(root, new Vector3(9.6f, 2.4f, 2.4f), Palette.Good, 0.5f, 2.5f);
            Build.PointLight(root, new Vector3(11.0f, 2.4f, 2.4f), Palette.Calm, 1.0f, 4f);
            Build.PointLight(root, new Vector3(9.5f, 1.4f, -1.8f), Palette.LampWarm, 0.8f, 2.5f); // under-cabinet

            // switchable room lights (off at night)
            RoomLight("Side room 1", new Vector3(-12.8f, 2.5f, 7.2f), 2.4f, 7f);
            RoomLight("Bay A", new Vector3(-6.4f, 2.5f, 7.2f), 2.8f, 8f);
            RoomLight("Side room 2", new Vector3(0f, 2.5f, 7.2f), 2.4f, 7f);
            RoomLight("Medication room", new Vector3(3.9f, 2.5f, 7.2f), 2.6f, 6f);
            RoomLight("Sluice", new Vector3(7.8f, 2.5f, 7.2f), 2.2f, 6f);
            RoomLight("Family room", new Vector3(-12.8f, 2.5f, -1.3f), 2.0f, 5f);
            RoomLight("Bathroom", new Vector3(-8.8f, 2.5f, -1.3f), 1.8f, 4.5f);
            RoomLight("Staff room", new Vector3(6.75f, 2.5f, -1.3f), 2.2f, 6.5f);
        }

        Material Panel(Vector3 pos, float glow)
        {
            var m = Mats.Glow(Palette.Linen, glow);
            var p = Build.Prim(PrimitiveType.Cube, root, pos, new Vector3(0.6f, 0.03f, 0.6f), m);
            p.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return m;
        }

        void RoomLight(string room, Vector3 pos, float on, float range)
        {
            var l = Build.PointLight(root, pos, Color.Lerp(Palette.Text, Palette.LampWarm, 0.2f), 0f, range);
            l.enabled = false;
            var m = Panel(pos + new Vector3(0, 0.18f, 0), 0.15f);
            roomLights[room] = (l, m, on);
        }

        public void SetRoomLight(string room, bool on)
        {
            if (!roomLights.TryGetValue(room, out var r)) return;
            r.light.enabled = on;
            r.light.intensity = on ? r.on : 0f;
            Mats.SetGlow(r.panel, Palette.Linen, on ? 2.5f : 0.15f);
        }

        public bool RoomLightOn(string room) => roomLights.TryGetValue(room, out var r) && r.light.enabled;
    }
}
