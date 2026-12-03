using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Dresses the Spaceship scene with detail: pipes, wall lights, beams, consoles, machinery, cargo,
// a bridge viewscreen, decals and steam. Everything goes under a "--- Detail ---" root that is
// rebuilt each run, so the hand-built level underneath is never touched.
// Rooms are measured from their own wall/floor/ceiling meshes, and every prop is placed by its
// bounds (standing on the floor, flush against a wall, clear of doorways).
// Tools > Sharp Shooter > Build Spaceship Detail
public static class SpaceshipDetailer
{
    const string RootName = "--- Detail ---";
    const string Kit = "Assets/Prefabs/Rooms/Kit_DeadWorld/";
    const string GDTV = "Assets/Imported Assets/GDTV Sharp Shooter Assets/Models/Environment/";
    const string Plumbing = "Assets/Imported Assets/3D Retro Plumbing & Wiring/";
    const string Steam = "Assets/Imported Assets/3rd Party Assets/SimpleFX/Prefabs/FX_Steam.prefab";

    static Scene scene;
    static System.Random rng;

    // ------------------------------------------------------------------ room measurement

    enum Side { North, South, East, West }

    class Door { public Side side; public float centre, halfWidth, height; }

    class RoomInfo
    {
        public string name;
        public Transform transform;
        public float xMin, xMax, zMin, zMax, floor, ceiling;
        public List<Door> doors = new();
        public Vector3 Centre => new Vector3((xMin + xMax) / 2f, floor, (zMin + zMax) / 2f);
        public float Height => ceiling - floor;

        // Inside face of a wall and the direction pointing into the room
        public float Plane(Side s) => s switch { Side.North => zMax, Side.South => zMin, Side.East => xMax, _ => xMin };
        public static Vector3 Inward(Side s) => s switch { Side.North => Vector3.back, Side.South => Vector3.forward, Side.East => Vector3.left, _ => Vector3.right };
        public static float Yaw(Side s) => s switch { Side.North => 0f, Side.South => 180f, Side.East => 90f, _ => -90f };
        // Run of a wall as (start, end) along x for N/S walls, along z for E/W walls
        public (float, float) Span(Side s) => s is Side.North or Side.South ? (xMin, xMax) : (zMin, zMax);

        public Vector3 OnWall(Side s, float along, float y) => s is Side.North or Side.South
            ? new Vector3(along, y, Plane(s)) : new Vector3(Plane(s), y, along);

        public bool NearDoor(Side s, float along, float margin) =>
            doors.Any(d => d.side == s && Mathf.Abs(along - d.centre) < d.halfWidth + margin);
    }

    static RoomInfo Measure(Transform room)
    {
        var info = new RoomInfo { name = room.name, transform = room };
        Renderer Find(string n) => room.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == n && r.transform.parent && (r.transform.parent == room || r.transform.parent.name == "Walls"));
        Bounds floor = Find("Floor").bounds, ceiling = Find("Ceiling").bounds;
        info.floor = floor.max.y;
        info.ceiling = ceiling.min.y;

        Renderer[] walls = room.GetComponentsInChildren<Renderer>(true)
            .Where(r => r.name.StartsWith("Wall") && r.transform.parent && (r.transform.parent.name == "Walls" || r.transform.parent == room)).ToArray();
        Vector3 c = floor.center;
        info.xMin = walls.Where(w => w.bounds.size.x < w.bounds.size.z && w.bounds.center.x < c.x).Select(w => w.bounds.max.x).DefaultIfEmpty(floor.min.x).Max();
        info.xMax = walls.Where(w => w.bounds.size.x < w.bounds.size.z && w.bounds.center.x > c.x).Select(w => w.bounds.min.x).DefaultIfEmpty(floor.max.x).Min();
        info.zMin = walls.Where(w => w.bounds.size.z < w.bounds.size.x && w.bounds.center.z < c.z).Select(w => w.bounds.max.z).DefaultIfEmpty(floor.min.z).Max();
        info.zMax = walls.Where(w => w.bounds.size.z < w.bounds.size.x && w.bounds.center.z > c.z).Select(w => w.bounds.min.z).DefaultIfEmpty(floor.max.z).Min();

        foreach (Side s in new[] { Side.North, Side.South, Side.East, Side.West })
        {
            string tag = "Wall_" + s.ToString()[0];
            Renderer left = Find(tag + "_Left"), right = Find(tag + "_Right"), lintel = Find(tag + "_Lintel");
            if (!left || !right) continue;
            bool alongX = s is Side.North or Side.South;
            float a = alongX ? Mathf.Min(left.bounds.max.x, right.bounds.max.x) : Mathf.Min(left.bounds.max.z, right.bounds.max.z);
            float b = alongX ? Mathf.Max(left.bounds.min.x, right.bounds.min.x) : Mathf.Max(left.bounds.min.z, right.bounds.min.z);
            info.doors.Add(new Door { side = s, centre = (a + b) / 2f, halfWidth = Mathf.Abs(b - a) / 2f, height = lintel ? lintel.bounds.min.y : info.floor + 3f });
        }
        return info;
    }

    // ------------------------------------------------------------------ placement

    static GameObject Spawn(string path, Transform parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) { ClaudeBridge.Log($"[Detail] missing {path}"); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
        go.transform.SetParent(parent, true);
        return go;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs.Skip(1)) b.Encapsulate(r.bounds);
        return b;
    }

    // Stands the prop with the bottom-centre of its bounds at 'spot'
    static GameObject Stand(string path, Transform parent, Vector3 spot, float yaw, float scale = 1f)
    {
        GameObject go = Spawn(path, parent);
        if (!go) return null;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale *= scale;
        go.transform.position = spot;
        Bounds b = BoundsOf(go);
        go.transform.position += new Vector3(spot.x - b.center.x, spot.y - b.min.y, spot.z - b.center.z);
        return go;
    }

    // Like Stand, then slid so its back is flush with the wall (gap = distance from the wall)
    static GameObject AgainstWall(string path, Transform parent, RoomInfo room, Side side, float along, float y, float yaw, float gap = 0.02f, float scale = 1f, bool hang = false)
    {
        GameObject go = Stand(path, parent, room.OnWall(side, along, y), yaw, scale);
        if (!go) return null;
        Bounds b = BoundsOf(go);
        float plane = room.Plane(side);
        // Move so the face nearest the wall sits 'gap' metres inside the wall's inner face
        Vector3 shift = side switch
        {
            Side.North => new Vector3(0f, 0f, plane - gap - b.max.z),
            Side.South => new Vector3(0f, 0f, plane + gap - b.min.z),
            Side.East => new Vector3(plane - gap - b.max.x, 0f, 0f),
            _ => new Vector3(plane + gap - b.min.x, 0f, 0f),
        };
        go.transform.position += shift;
        if (hang)   // centre vertically on y instead of standing on it
        {
            Bounds h = BoundsOf(go);
            go.transform.position += Vector3.up * (y - h.center.y);
        }
        return go;
    }

    static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    // ------------------------------------------------------------------ build

    [MenuItem("Tools/Sharp Shooter/Build Spaceship Detail")]
    public static void Build()
    {
        scene = ClaudeBridge.OpenForWork(SpaceshipInfo.ScenePath);
        rng = new System.Random(1234);

        foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == RootName).ToArray())
            Object.DestroyImmediate(old);
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);

        Transform level = scene.GetRootGameObjects().First(g => g.name == "--- Level ---").transform;
        var rooms = new Dictionary<string, RoomInfo>();
        foreach (string n in new[] { "Start Bay", "Hub", "Bridge", "Cargo", "Engine" })
        {
            Transform t = level.Find(n);
            if (t) rooms[n] = Measure(t);
        }
        Transform expansion = level.Find("Expansion (Future)");
        if (expansion) rooms["Expansion"] = Measure(expansion);

        foreach (RoomInfo room in rooms.Values)
        {
            Transform g = Group(root.transform, room.name);
            ClaudeBridge.Log($"[Detail] {room.name}: x {room.xMin:0.##}..{room.xMax:0.##} z {room.zMin:0.##}..{room.zMax:0.##} floor {room.floor:0.##} ceil {room.ceiling:0.##} doors {string.Join(",", room.doors.Select(d => $"{d.side}@{d.centre:0.#}±{d.halfWidth:0.#}"))}");
            CommonDressing(room, g);
        }
        if (rooms.TryGetValue("Start Bay", out RoomInfo sb)) StartBay(sb, root.transform.Find(sb.name));
        if (rooms.TryGetValue("Hub", out RoomInfo hub)) Hub(hub, root.transform.Find(hub.name));
        if (rooms.TryGetValue("Bridge", out RoomInfo br)) Bridge(br, root.transform.Find(br.name));
        if (rooms.TryGetValue("Cargo", out RoomInfo cg)) Cargo(cg, root.transform.Find(cg.name));
        if (rooms.TryGetValue("Engine", out RoomInfo en)) Engine(en, root.transform.Find(en.name));
        if (rooms.TryGetValue("Expansion", out RoomInfo ex)) Expansion(ex, root.transform.Find(ex.name));
        Corridors(level.Find("Corridors"), root.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        ClaudeBridge.Log($"[Detail] built {root.GetComponentsInChildren<Transform>().Length} objects, scene saved");
    }

    // Pipes along the top of the long walls, wall lights between doors, a few floor decals
    static void CommonDressing(RoomInfo room, Transform g)
    {
        Transform pipes = Group(g, "Pipes"), lights = Group(g, "Wall Lights"), decals = Group(g, "Decals");
        bool nsLonger = (room.xMax - room.xMin) >= (room.zMax - room.zMin);
        Side[] pipeWalls = nsLonger ? new[] { Side.North, Side.South } : new[] { Side.East, Side.West };
        foreach (Side s in pipeWalls)
        {
            (float a, float b) = room.Span(s);
            int count = Mathf.FloorToInt((b - a) / 4f);
            float start = (a + b) / 2f - count * 2f + 2f;
            for (int i = 0; i < count; i++)
                foreach (float drop in new[] { 0.35f, 0.75f })
                    AgainstWall(Kit + "Prop_Pipe_4m.prefab", pipes, room, s, start + i * 4f, room.ceiling - drop, s is Side.North or Side.South ? 0f : 90f, 0.05f, hang: true);
        }

        float lightY = room.floor + Mathf.Min(2.9f, room.Height - 0.9f);
        foreach (Side s in new[] { Side.North, Side.South, Side.East, Side.West })
        {
            (float a, float b) = room.Span(s);
            for (float t = a + 2f; t <= b - 2f + 0.01f; t += 4f)
            {
                if (room.NearDoor(s, t, 0.9f)) continue;
                AgainstWall(Kit + "Prop_WallLight.prefab", lights, room, s, t, lightY, RoomInfo.Yaw(s), 0.01f, hang: true);
            }
        }

        for (int i = 0; i < 3; i++)
        {
            Vector3 p = new Vector3(Rand(room.xMin + 1.5f, room.xMax - 1.5f), room.floor + 0.012f + i * 0.002f, Rand(room.zMin + 1.5f, room.zMax - 1.5f));
            Decal(decals, i % 2 == 0 ? "M_Decal_Oil" : "M_Decal_Scorch", p, Rand(1.2f, 2.4f), Rand(0f, 360f));
        }
    }

    static void Decal(Transform parent, string material, Vector3 position, float size, float yaw)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Decal " + material;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, yaw, 0f));
        go.transform.localScale = Vector3.one * size;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{material}.mat");
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ rooms

    static void StartBay(RoomInfo r, Transform g)
    {
        // Consoles either side of the pad, lockers (long crates) along the side walls
        AgainstWall(Kit + "Prop_Console.prefab", g, r, Side.East, r.Centre.z - 1.5f, r.floor, RoomInfo.Yaw(Side.East) + 180f);
        AgainstWall(Kit + "Prop_Console.prefab", g, r, Side.West, r.Centre.z - 1.5f, r.floor, RoomInfo.Yaw(Side.West) + 180f);
        AgainstWall(Kit + "Prop_Crate_Long.prefab", g, r, Side.East, r.Centre.z + 2.5f, r.floor, 90f);
        AgainstWall(Kit + "Prop_Crate_Long.prefab", g, r, Side.West, r.Centre.z + 2.5f, r.floor, 90f);
        Stand(Kit + "Prop_Barrel.prefab", g, new Vector3(r.xMax - 0.7f, r.floor, r.zMin + 0.8f), 20f);
        Stand(Kit + "Prop_Barrel.prefab", g, new Vector3(r.xMax - 1.5f, r.floor, r.zMin + 0.7f), 0f);
        Stand(Kit + "Prop_Crate.prefab", g, new Vector3(r.xMin + 0.9f, r.floor, r.zMin + 0.9f), 12f);
    }

    static void Hub(RoomInfo r, Transform g)
    {
        Vector3 c = r.Centre;
        // Four tall columns and roof beams between them
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
            {
                Vector3 p = new Vector3(c.x + x * 6.2f, r.floor, c.z + z * 6.2f);
                Stand(Kit + "Pillar.prefab", g, p, 0f);
                Stand(Kit + "Pillar.prefab", g, p + Vector3.up * 4f, 0f);
            }
        for (int i = -1; i <= 1; i += 2)
            for (float t = -4f; t <= 4f; t += 4f)
            {
                Stand(Kit + "Beam_4m.prefab", g, new Vector3(c.x + t, r.ceiling - 0.45f, c.z + i * 6.2f), 0f);
                Stand(Kit + "Beam_4m.prefab", g, new Vector3(c.x + i * 6.2f, r.ceiling - 0.45f, c.z + t), 90f);
            }
        // Machinery and clutter in the corners
        Stand(Kit + "Prop_Generator.prefab", g, new Vector3(r.xMax - 1.4f, r.floor, r.zMax - 1.4f), 225f);
        Stand(Kit + "Prop_Console.prefab", g, new Vector3(r.xMin + 1.4f, r.floor, r.zMax - 1.4f), 135f);
        Stand(Kit + "Prop_Crate.prefab", g, new Vector3(r.xMin + 1.0f, r.floor, r.zMin + 1.0f), 15f);
        Stand(Kit + "Prop_Crate.prefab", g, new Vector3(r.xMin + 2.2f, r.floor, r.zMin + 0.9f), -8f);
        Stand(Kit + "Prop_Barrel.prefab", g, new Vector3(r.xMax - 1.0f, r.floor, r.zMin + 1.0f), 0f);
        Stand(Kit + "Prop_Barrel.prefab", g, new Vector3(r.xMax - 1.0f, r.floor, r.zMin + 2.0f), 40f);
        Stand(GDTV + "Generator_Light_02.fbx", g, new Vector3(c.x, r.floor + 0.5f, c.z), 45f);
    }

    static void Bridge(RoomInfo r, Transform g)
    {
        // Big viewscreen on the bow wall: starfield and a planet behind a frame
        float w = (r.xMax - r.xMin) - 3f, top = r.ceiling - 0.4f, bottom = r.floor + 1.1f;
        Vector3 screenPos = new Vector3(r.Centre.x, (top + bottom) / 2f, r.zMax - 0.03f);
        Quad(g, "Viewscreen Stars", "Assets/Materials/Hub/M_Hub_Stars.mat", screenPos, new Vector2(w, top - bottom), 180f);
        var planet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        planet.name = "Viewscreen Planet";
        Object.DestroyImmediate(planet.GetComponent<Collider>());
        SceneManager.MoveGameObjectToScene(planet, scene);
        planet.transform.SetParent(g, true);
        planet.transform.position = new Vector3(r.Centre.x + w * 0.22f, bottom + (top - bottom) * 0.4f, r.zMax + 0.6f);
        planet.transform.localScale = Vector3.one * 2.2f;
        planet.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Hub/M_Hub_Planet.mat");
        // frame
        Stand(Kit + "Beam_4m.prefab", g, new Vector3(r.Centre.x - 2f, top, r.zMax - 0.25f), 0f);
        Stand(Kit + "Beam_4m.prefab", g, new Vector3(r.Centre.x + 2f, top, r.zMax - 0.25f), 0f);

        // Consoles along the side walls, screens above them
        foreach (Side s in new[] { Side.East, Side.West })
        {
            for (float t = r.zMin + 1.6f; t <= r.zMax - 1.6f; t += 2.4f)
                AgainstWall(Kit + "Prop_Console.prefab", g, r, s, t, r.floor, RoomInfo.Yaw(s) + 180f);
            Vector3 p = r.OnWall(s, r.Centre.z, r.floor + 2.4f) + RoomInfo.Inward(s) * 0.03f;
            Quad(g, "Wall Screen", "Assets/Materials/M_DW_Screen.mat", p, new Vector2(3f, 1.1f), RoomInfo.Yaw(s) + 180f);
        }
    }

    static void Cargo(RoomInfo r, Transform g)
    {
        // Shipping containers along the back wall, crate stacks, a parked rover and barrels
        AgainstWall(GDTV + "Container_1.fbx", g, r, Side.West, r.Centre.z - 2.6f, r.floor, 90f, 0.1f);
        AgainstWall(GDTV + "Container_1.fbx", g, r, Side.North, r.xMin + 3.2f, r.floor, 0f, 0.1f);
        for (int i = 0; i < 3; i++)
        {
            GameObject a = AgainstWall(Kit + "Prop_Crate.prefab", g, r, Side.South, r.Centre.x + 1.5f + i * 1.15f, r.floor, Rand(-6f, 6f), 0.05f);
            if (i < 2 && a) Stand(Kit + "Prop_Crate.prefab", g, new Vector3(a.transform.position.x + 0.55f, BoundsOf(a).max.y, BoundsOf(a).center.z), Rand(-10f, 10f));
        }
        Stand(GDTV + "Rover_03_Front_Body.fbx", g, new Vector3(r.Centre.x + 3.2f, r.floor, r.Centre.z + 1.0f), 200f);
        foreach (Vector3 o in new[] { new Vector3(-1.2f, 0, 4.8f), new Vector3(-0.3f, 0, 5.4f), new Vector3(0.6f, 0, 5.0f) })
            Stand(Kit + "Prop_Barrel.prefab", g, r.Centre + o, Rand(0f, 90f));
        Quad(g, "Hazard Bay Marking", "Assets/Materials/M_Factory_Hazard.mat", new Vector3(r.Centre.x - 1.5f, r.floor + 0.015f, r.Centre.z - 1.5f), new Vector2(4f, 4f), 0f, flat: true);
    }

    static void Engine(RoomInfo r, Transform g)
    {
        // Turbines and transformers along the outer wall, pumps and valves with steam, a generator
        AgainstWall("Assets/Prefabs/Props/Turbine.prefab", g, r, Side.East, r.Centre.z - 3.5f, r.floor, 90f, 0.2f);
        AgainstWall("Assets/Prefabs/Props/Turbine.prefab", g, r, Side.East, r.Centre.z + 3.5f, r.floor, 90f, 0.2f);
        AgainstWall("Assets/Prefabs/Props/Transformer.prefab", g, r, Side.North, r.Centre.x + 3.5f, r.floor, 0f, 0.15f);
        AgainstWall("Assets/Prefabs/Props/Transformer.prefab", g, r, Side.South, r.Centre.x + 3.5f, r.floor, 180f, 0.15f);
        AgainstWall(Plumbing + "Pump.blend", g, r, Side.North, r.Centre.x - 3.5f, r.floor, 0f, 0.1f);
        AgainstWall(Plumbing + "Generator.blend", g, r, Side.South, r.Centre.x - 3.5f, r.floor, 180f, 0.1f);
        GameObject valve = AgainstWall("Assets/Prefabs/Props/Pipe Valve.prefab", g, r, Side.North, r.Centre.x, r.floor + 1.5f, 0f, 0.05f, hang: true);
        foreach (Side s in new[] { Side.North, Side.South })
        {
            AgainstWall(Plumbing + "Circuit Breaker.blend", g, r, s, r.Centre.x - 1.2f, r.floor + 1.6f, RoomInfo.Yaw(s) + 180f, 0.02f, hang: true);
            AgainstWall(Plumbing + "Switch.blend", g, r, s, r.Centre.x - 0.2f, r.floor + 1.4f, RoomInfo.Yaw(s) + 180f, 0.02f, hang: true);
        }
        // Steam venting near the reactor and the valve
        GameObject steamA = Stand(Steam, g, new Vector3(r.Centre.x + 2.2f, r.floor, r.Centre.z - 2.2f), 0f);
        GameObject steamB = Stand(Steam, g, new Vector3(r.Centre.x - 2.2f, r.floor, r.Centre.z + 2.2f), 0f);
        if (valve) Stand(Steam, g, valve.transform.position + Vector3.back * 0.3f, 0f);
        // Railings on the catwalk edges
        foreach (float z in new[] { -1f, 1f })
            for (float x = -4f; x <= 4f; x += 4f)
                Stand(Kit + "Railing_4m.prefab", g, new Vector3(r.Centre.x + x, r.floor + 1.0f, r.Centre.z + z * 4.75f), 0f);
    }

    static void Expansion(RoomInfo r, Transform g)
    {
        Stand(Kit + "Prop_Debris.prefab", g, r.Centre + new Vector3(-1.5f, 0f, -1f), 30f);
        Stand(Kit + "Prop_Debris.prefab", g, r.Centre + new Vector3(2f, 0f, 1f), 200f);
        Stand(Kit + "Prop_Crate.prefab", g, new Vector3(r.xMin + 0.9f, r.floor, r.zMin + 0.9f), 10f);
        Stand(Kit + "Prop_Crate_Long.prefab", g, new Vector3(r.xMax - 1.2f, r.floor, r.zMin + 0.8f), 0f);
    }

    static void Corridors(Transform corridors, Transform root)
    {
        if (!corridors) return;
        Transform g = Group(root, "Corridors");
        foreach (Transform c in corridors)
        {
            Renderer a = c.Find("Wall_A")?.GetComponent<Renderer>(), b = c.Find("Wall_B")?.GetComponent<Renderer>();
            Renderer ceil = c.Find("Ceiling")?.GetComponent<Renderer>();
            if (!a || !b || !ceil) continue;
            bool alongZ = a.bounds.size.z > a.bounds.size.x;   // corridor runs along z
            Vector3 mid = (a.bounds.center + b.bounds.center) / 2f;
            float length = alongZ ? a.bounds.size.z : a.bounds.size.x;
            float y = ceil.bounds.min.y - 0.3f;
            // A pipe run along each side of the ceiling
            foreach (Renderer wall in new[] { a, b })
            {
                Vector3 toWall = (wall.bounds.center - mid);
                toWall.y = 0f;
                Vector3 offset = toWall.normalized * (toWall.magnitude - (alongZ ? wall.bounds.extents.x : wall.bounds.extents.z) - 0.25f);
                for (float t = -length / 2f + 2f; t <= length / 2f - 1.99f; t += 4f)
                {
                    Vector3 along = alongZ ? new Vector3(0, 0, t) : new Vector3(t, 0, 0);
                    Stand(Kit + "Prop_Pipe_4m.prefab", g, new Vector3(mid.x, y - 0.15f, mid.z) + offset + along, alongZ ? 90f : 0f, 0.8f);
                }
            }
        }
    }

    static void Quad(Transform parent, string name, string materialPath, Vector3 position, Vector2 size, float yaw, bool flat = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(position, flat ? Quaternion.Euler(90f, yaw, 0f) : Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        r.shadowCastingMode = ShadowCastingMode.Off;
    }
}
