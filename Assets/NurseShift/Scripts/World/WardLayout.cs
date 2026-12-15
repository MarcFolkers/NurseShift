using UnityEngine;

namespace NurseShift
{
    /// <summary>Ward 4B data from design/level.md. Origin = station counter, +X east, +Z north.</summary>
    public static class WardLayout
    {
        public const float H = 2.7f;

        public struct BedSlot { public Vector3 pos; public float yaw; public string approach; public string room; }

        public static readonly BedSlot[] Beds =
        {
            new BedSlot { pos = new Vector3(-3.4f, 0, 5.7f),  yaw = 270, approach = "arch",  room = "Bay A" },
            new BedSlot { pos = new Vector3(-3.4f, 0, 8.8f),  yaw = 270, approach = "bayNE", room = "Bay A" },
            new BedSlot { pos = new Vector3(0f, 0, 9.35f),    yaw = 180, approach = "sr2In", room = "Side room 2" },
            new BedSlot { pos = new Vector3(-9.4f, 0, 8.8f),  yaw = 90,  approach = "bayN",  room = "Bay A" },
            new BedSlot { pos = new Vector3(-9.4f, 0, 5.7f),  yaw = 90,  approach = "bayMid", room = "Bay A" },
            new BedSlot { pos = new Vector3(-12.8f, 0, 9.35f), yaw = 180, approach = "sr1In", room = "Side room 1" },
            new BedSlot { pos = new Vector3(-5.8f, 0, -0.3f), yaw = 90,  approach = "alcove", room = "Corridor bay" },
        };

        /// <summary>Bedhead call-bell panels (centre, facing normal).</summary>
        public static readonly (Vector3 pos, Vector3 face)[] BedPanels =
        {
            (new Vector3(-2.29f, 1.45f, 5.70f), Vector3.left),
            (new Vector3(-2.29f, 1.45f, 8.80f), Vector3.left),
            (new Vector3(0.00f, 1.45f, 10.44f), Vector3.back),
            (new Vector3(-10.51f, 1.45f, 8.80f), Vector3.right),
            (new Vector3(-10.51f, 1.45f, 5.70f), Vector3.right),
            (new Vector3(-12.80f, 1.45f, 10.44f), Vector3.back),
            (new Vector3(-6.91f, 1.45f, -0.30f), Vector3.right),
        };

        public static readonly Vector3[] StationSlots =
        {
            new Vector3(0f, 0, -0.95f), new Vector3(-1.6f, 0, -0.95f), new Vector3(1.6f, 0, -0.95f),
            new Vector3(-2.2f, 0, -2.2f), new Vector3(2.2f, 0, -2.2f), new Vector3(0.9f, 0, -2.6f)
        };

        public static readonly Vector3 Spawn = new Vector3(0, 0, 2.0f);
        public static readonly Vector3 Outside = new Vector3(11.6f, 0, 2.4f);

        public struct Room { public string name; public float x0, x1, z0, z1; public bool small; }

        public static readonly Room[] Rooms =
        {
            new Room { name = "Corridor", x0 = -15, x1 = 10, z0 = 1.0f, z1 = 3.8f },
            new Room { name = "Nurses' station", x0 = -3.5f, x1 = 3.5f, z0 = -3.6f, z1 = 1.0f },
            new Room { name = "Corridor bay", x0 = -7, x1 = -3.5f, z0 = -1.6f, z1 = 1.0f },
            new Room { name = "Side room 1", x0 = -15, x1 = -10.6f, z0 = 3.8f, z1 = 10.6f, small = true },
            new Room { name = "Bay A", x0 = -10.6f, x1 = -2.2f, z0 = 3.8f, z1 = 10.6f },
            new Room { name = "Side room 2", x0 = -2.2f, x1 = 2.2f, z0 = 3.8f, z1 = 10.6f, small = true },
            new Room { name = "Medication room", x0 = 2.2f, x1 = 5.6f, z0 = 3.8f, z1 = 10.6f, small = true },
            new Room { name = "Sluice", x0 = 5.6f, x1 = 10f, z0 = 3.8f, z1 = 10.6f, small = true },
            new Room { name = "Family room", x0 = -15, x1 = -10.6f, z0 = -3.6f, z1 = 1.0f, small = true },
            new Room { name = "Bathroom", x0 = -10.6f, x1 = -7f, z0 = -3.6f, z1 = 1.0f, small = true },
            new Room { name = "Staff room", x0 = 3.5f, x1 = 10f, z0 = -3.6f, z1 = 1.0f },
        };

        public static Room? RoomAt(Vector3 p)
        {
            foreach (var r in Rooms) if (p.x >= r.x0 && p.x <= r.x1 && p.z >= r.z0 && p.z <= r.z1) return r;
            return null;
        }

        public static string RoomName(Vector3 p) => RoomAt(p)?.name ?? "Ward 4B";
    }
}
