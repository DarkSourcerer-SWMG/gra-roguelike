using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Measures the Spaceship scene and the props that can dress it, so the detail pass can place
// things accurately. Writes a report to Temp/ClaudeBridge/log.txt. Tools > Sharp Shooter > Spaceship Info.
public static class SpaceshipInfo
{
    public const string ScenePath = "Assets/Scenes/Spaceship.unity";

    static readonly string[] Props =
    {
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Beam_4m.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Catwalk_4m.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Ceiling_Light_4x4.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Ceiling_Vent_4x4.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Cover_Low_2m.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Pillar.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Platform_4x4.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Barrel.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Console.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Crate.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Crate_Long.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Debris.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Generator.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Pipe_4m.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_Pipe_Elbow.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Prop_WallLight.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Railing_4m.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Wall_Pipes_4m.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Wall_Vent_4m.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Wall_Hazard_4m.prefab",
        "Assets/Prefabs/Rooms/Kit_DeadWorld/Floor_Grating_4x4.prefab", "Assets/Prefabs/Rooms/Kit_DeadWorld/Stairs_2m.prefab",
        "Assets/Prefabs/Props/Pipe Valve.prefab", "Assets/Prefabs/Props/Transformer.prefab", "Assets/Prefabs/Props/Turbine.prefab",
        "Assets/Imported Assets/GDTV Sharp Shooter Assets/Models/Environment/Container_1.fbx",
        "Assets/Imported Assets/GDTV Sharp Shooter Assets/Models/Environment/Crate_05.fbx",
        "Assets/Imported Assets/GDTV Sharp Shooter Assets/Models/Environment/Generator_Light_02.fbx",
        "Assets/Imported Assets/GDTV Sharp Shooter Assets/Models/Environment/Rover_03_Front_Body.fbx",
        "Assets/Imported Assets/3D Retro Plumbing & Wiring/Pipes.blend", "Assets/Imported Assets/3D Retro Plumbing & Wiring/Pump.blend",
        "Assets/Imported Assets/3D Retro Plumbing & Wiring/Generator.blend", "Assets/Imported Assets/3D Retro Plumbing & Wiring/Wires.blend",
        "Assets/Imported Assets/3D Retro Plumbing & Wiring/Circuit Breaker.blend", "Assets/Imported Assets/3D Retro Plumbing & Wiring/Switch.blend",
        "Assets/Imported Assets/3rd Party Assets/SimpleFX/Prefabs/FX_Steam.prefab",
    };

    [MenuItem("Tools/Sharp Shooter/Spaceship Info")]
    public static void Report()
    {
        var sb = new StringBuilder("[SpaceshipInfo]\n");
        Scene scene = ClaudeBridge.OpenForWork(ScenePath);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                Bounds b = r.bounds;
                string mats = string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name));
                sb.AppendLine($"  {Path(r.transform)} | min {V(b.min)} max {V(b.max)} | {mats}");
            }
            foreach (Light l in root.GetComponentsInChildren<Light>(true))
                sb.AppendLine($"  LIGHT {l.name} {l.type} {V(l.transform.position)} I={l.intensity} R={l.range} C={l.color}");
        }
        sb.AppendLine($"  ambient {RenderSettings.ambientMode} {RenderSettings.ambientLight} sky={RenderSettings.skybox?.name} fog={RenderSettings.fog}");

        sb.AppendLine("[PropSizes] (prefab space: min/max)");
        foreach (string path in Props)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) { sb.AppendLine($"  MISSING {path}"); continue; }
            Renderer[] rs = asset.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) { sb.AppendLine($"  {System.IO.Path.GetFileName(path)} (no renderers)"); continue; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.transform.position = Vector3.zero;
            Bounds b = new Bounds();
            bool first = true;
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            sb.AppendLine($"  {System.IO.Path.GetFileName(path)} | min {V(b.min)} max {V(b.max)} | size {V(b.size)} | colliders {inst.GetComponentsInChildren<Collider>().Length}");
            Object.DestroyImmediate(inst);
        }
        ClaudeBridge.Log(sb.ToString());
    }

    static string Path(Transform t) => t.parent ? Path(t.parent) + "/" + t.name : t.name;
    static string V(Vector3 v) => $"({v.x:0.##},{v.y:0.##},{v.z:0.##})";
}
