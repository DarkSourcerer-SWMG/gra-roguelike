using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the boss fight content:
//  - green teleport-in effect for enemies (textures, materials, "Teleport VFX" prefab) and hooks it into SpawnPoint.prefab
//  - the Boss prefab's gameplay parts (collider, health, aim, laser, eye light, boss AI, health bar)
//  - the boss arena room (shell mesh + Room_DW_BossArena_24x24 prefab) and hooks it into LevelGenerator.prefab
// Runs once automatically when the arena prefab doesn't exist yet, and again any time from
// Tools > Sharp Shooter > Build Boss Fight. Safe to run again: it rebuilds what it made.
[InitializeOnLoad]
public static class BossContentSetup
{
    // existing assets
    const string BossPrefabPath = "Assets/Prefabs/Enemies/Boss.prefab";
    const string SpiderPath = "Assets/Prefabs/Enemies/Spider.prefab";
    const string SpawnPointPath = "Assets/Prefabs/Enemies/SpawnPoint.prefab";
    const string HitVFXPath = "Assets/Prefabs/VFX/Hit VFX.prefab";
    const string LevelGeneratorPath = "Assets/Prefabs/Rooms/LevelGenerator.prefab";
    const string DoorSlotPath = "Assets/Prefabs/Rooms/Room Component Prefabs/DoorSlot.prefab";
    const string KitPath = "Assets/Prefabs/Rooms/Kit_DeadWorld/";
    const string SparkMaterialPath = "Assets/Materials/FX_Spark.mat";

    // created here
    const string VFXTextureFolder = "Assets/Textures/VFX";
    const string ColumnMeshPath = "Assets/Models/VFX/SM_TeleportColumn.asset";
    const string TeleportPrefabPath = "Assets/Prefabs/VFX/Teleport VFX.prefab";
    const string LaserMaterialPath = "Assets/Materials/FX_BossLaser.mat";
    const string ShellMeshPath = "Assets/Models/Environment/Rooms/SM_DW_BossArena_24x24_Shell.asset";
    const string ArenaPrefabPath = "Assets/Prefabs/Rooms/Room_DW_BossArena_24x24.prefab";

    static readonly Color Green = new Color(0.25f, 1f, 0.45f);

    static BossContentSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (File.Exists(ArenaPrefabPath) || !File.Exists(BossPrefabPath)) return;
            Build();
        };
    }

    [MenuItem("Tools/Sharp Shooter/Build Boss Fight")]
    public static void Build()
    {
        EnemyTeleport teleport = BuildTeleportEffect();
        SetupSpawnPoint(teleport);
        SetupBossPrefab(teleport);
        GameObject arena = BuildArena();
        SetupLevelGenerator(arena);
        AssetDatabase.SaveAssets();
        Debug.Log($"[BossSetup] Boss fight built: {TeleportPrefabPath}, {BossPrefabPath}, {ArenaPrefabPath}");
    }

    // =====================================================================
    // Teleport effect
    // =====================================================================

    static EnemyTeleport BuildTeleportEffect()
    {
        EnsureFolder(VFXTextureFolder);

        // Glowing ring with "tech" dashes for the floor
        Texture2D ringTex = MakeTexture($"{VFXTextureFolder}/T_TeleportRing.png", 128, 128, TextureWrapMode.Clamp, (u, v) =>
        {
            float x = u * 2f - 1f, y = v * 2f - 1f;
            float r = Mathf.Sqrt(x * x + y * y);
            float angle = Mathf.Atan2(y, x);
            float outer = Band(r, 0.86f, 0.05f);
            float inner = Band(r, 0.62f, 0.025f) * (Mathf.Sin(angle * 12f) > 0f ? 1f : 0f);
            float fill = r < 0.86f ? 0.12f * r : 0f;
            return outer + inner * 0.8f + fill;
        });
        // Column: bright at the floor, fading upward, with scan lines
        Texture2D columnTex = MakeTexture($"{VFXTextureFolder}/T_TeleportColumn.png", 32, 128, TextureWrapMode.Clamp, (u, v) =>
        {
            float fade = Mathf.Pow(1f - v, 1.6f);
            float scan = 0.65f + 0.35f * (Mathf.Sin(v * 90f) > 0f ? 1f : 0f);
            return fade * scan;
        });
        // Laser: hot core with a soft glow, across the width of the line
        Texture2D laserTex = MakeTexture($"{VFXTextureFolder}/T_LaserBeam.png", 8, 64, TextureWrapMode.Clamp, (u, v) =>
        {
            float d = v - 0.5f;
            return Mathf.Exp(-(d * d) / 0.006f) + 0.45f * Mathf.Exp(-(d * d) / 0.05f);
        });

        Material hologram = AdditiveUnlit("Assets/Materials/FX_TeleportHologram.mat", null, Green * 2f, twoSided: false);
        Material column = AdditiveUnlit("Assets/Materials/FX_TeleportColumn.mat", columnTex, Green * 2.5f, twoSided: true);
        Material ring = AdditiveUnlit("Assets/Materials/FX_TeleportRing.mat", ringTex, Green * 3f, twoSided: true);
        Material bits = CopyOf(SparkMaterialPath, "Assets/Materials/FX_TeleportBits.mat");
        bits.SetColor("_BaseColor", new Color(2f, 2f, 2f, 1f));
        Material laser = CopyOf(SparkMaterialPath, LaserMaterialPath);
        laser.SetTexture("_BaseMap", laserTex);
        laser.SetColor("_BaseColor", new Color(2f, 2f, 2f, 1f));
        EditorUtility.SetDirty(bits);
        EditorUtility.SetDirty(laser);

        Mesh columnMesh = BuildColumnMesh();
        Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        var root = new GameObject("Teleport VFX");
        try
        {
            var fx = root.AddComponent<EnemyTeleport>();

            GameObject columnGO = NewChild("Column", root.transform, Vector3.zero, Quaternion.identity);
            columnGO.AddComponent<MeshFilter>().sharedMesh = columnMesh;
            MeshRenderer columnRenderer = NoShadows(columnGO.AddComponent<MeshRenderer>(), column);

            var ringRenderers = new List<Renderer>();
            for (int i = 0; i < 2; i++)
            {
                GameObject ringGO = NewChild($"Ring {i + 1}", root.transform, new Vector3(0f, 0.04f + i * 0.01f, 0f), Quaternion.Euler(90f, 0f, 0f));
                ringGO.AddComponent<MeshFilter>().sharedMesh = quad;
                ringRenderers.Add(NoShadows(ringGO.AddComponent<MeshRenderer>(), ring));
            }

            GameObject flashGO = NewChild("Flash", root.transform, new Vector3(0f, 1f, 0f), Quaternion.identity);
            Light flash = flashGO.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = Green;
            flash.range = 6f;
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;

            BuildBits(NewChild("Bits", root.transform, Vector3.zero, Quaternion.identity), bits);

            SetRef(fx, "hologramMaterial", hologram);
            SetRef(fx, "beam", columnRenderer);
            SetArray(fx, "rings", ringRenderers.ToArray());
            SetRef(fx, "flash", flash);

            EnsureFolder(Path.GetDirectoryName(TeleportPrefabPath).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, TeleportPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
        return AssetDatabase.LoadAssetAtPath<EnemyTeleport>(TeleportPrefabPath);
    }

    static void BuildBits(GameObject go, Material material)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        main.startColor = Green;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 35), new ParticleSystem.Burst(0.3f, 20) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 4f;
        shape.radius = 0.7f;
        shape.rotation = new Vector3(-90f, 0f, 0f);   // emit upward

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    // Open tube (no caps), 2 m tall like Unity's cylinder, UV v going up
    static Mesh BuildColumnMesh()
    {
        const int sides = 24;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int i = 0; i <= sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            var p = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
            verts.Add(p + Vector3.down); uvs.Add(new Vector2((float)i / sides, 0f));
            verts.Add(p + Vector3.up); uvs.Add(new Vector2((float)i / sides, 1f));
        }
        for (int i = 0; i < sides; i++)
        {
            int b = i * 2;
            tris.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 });
        }
        var mesh = new Mesh { name = "SM_TeleportColumn" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return SaveMesh(mesh, ColumnMeshPath);
    }

    static void SetupSpawnPoint(EnemyTeleport teleport)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(SpawnPointPath);
        try
        {
            SetRef(root.GetComponent<SpawnPoint>(), "teleportEffect", teleport);
            PrefabUtility.SaveAsPrefabAsset(root, SpawnPointPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =====================================================================
    // Boss prefab
    // =====================================================================

    static void SetupBossPrefab(EnemyTeleport teleport)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
        try
        {
            Transform model = root.transform.Find("Model");
            Transform body = FindDeep(model, "Body");
            Transform muzzle = FindDeep(model, "Muzzle");
            Transform[] hatches = { FindDeep(model, "SpawnPoint_1"), FindDeep(model, "SpawnPoint_2"), FindDeep(model, "SpawnPoint_3") };

            // Shots hit this; it sits where the sphere hangs once it has come down
            SphereCollider collider = GetOrAdd<SphereCollider>(root);
            collider.center = new Vector3(0f, 5.5f, 0f);
            collider.radius = 2.2f;

            EnemyHealth health = GetOrAdd<EnemyHealth>(root);
            SetInt(health, "startinghealth", 60);

            BossAim aim = GetOrAdd<BossAim>(root);
            SetRef(aim, "body", body);
            SetRef(aim, "muzzle", muzzle);

            // Blue light in the eye (flares up when charging, dies with the boss)
            Transform lightT = muzzle.Find("Eye Light");
            if (!lightT) lightT = NewChild("Eye Light", muzzle, Vector3.zero, Quaternion.identity).transform;
            Light eyeLight = GetOrAdd<Light>(lightT.gameObject);
            eyeLight.type = LightType.Point;
            eyeLight.color = new Color(0.3f, 0.65f, 1f);
            eyeLight.range = 10f;
            eyeLight.intensity = 3f;
            eyeLight.shadows = LightShadows.None;

            Transform laserT = root.transform.Find("Laser");
            if (!laserT) laserT = NewChild("Laser", root.transform, Vector3.zero, Quaternion.identity).transform;
            LineRenderer laser = GetOrAdd<LineRenderer>(laserT.gameObject);
            laser.useWorldSpace = true;
            laser.positionCount = 2;
            laser.numCapVertices = 4;
            laser.textureMode = LineTextureMode.Stretch;
            laser.alignment = LineAlignment.View;
            laser.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LaserMaterialPath);
            laser.shadowCastingMode = ShadowCastingMode.Off;
            laser.receiveShadows = false;
            laser.enabled = false;

            Boss boss = GetOrAdd<Boss>(root);
            SetRef(boss, "aim", aim);
            SetArray(boss, "hatchPoints", hatches);
            SetRef(boss, "eyeLight", eyeLight);
            SetRef(boss, "laser", laser);
            SetRef(boss, "impactVFX", AssetDatabase.LoadAssetAtPath<GameObject>(HitVFXPath));
            SetArray(boss, "minionPrefabs", new Object[] { AssetDatabase.LoadAssetAtPath<GameObject>(SpiderPath) });
            SetRef(boss, "teleportEffect", teleport);

            GetOrAdd<BossHealthBar>(root);

            PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =====================================================================
    // Boss arena
    // =====================================================================

    const float Half = 12.1f;       // room edge (where the door slots sit)
    const float Inner = 11.95f;     // inside face of the walls
    const float Height = 10f;       // ceiling: the boss's cables are mounted at 10 m
    const float Hole = 2.4f;        // half-size of the ceiling opening the boss drops through
    const float ShaftTop = 16f;
    const float DoorHalf = 2f, DoorHeight = 4f;

    static GameObject BuildArena()
    {
        Mesh shell = BuildArenaShell();
        var root = new GameObject("Room_DW_BossArena_24x24");
        try
        {
            Room room = root.AddComponent<Room>();
            Set(room, "size", p => p.vector3Value = new Vector3(Half * 2f, Height, Half * 2f));

            GameObject shellGO = NewChild("Shell", root.transform, Vector3.zero, Quaternion.identity);
            shellGO.AddComponent<MeshFilter>().sharedMesh = shell;
            shellGO.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                Mat("M_DW_FloorPlate"), Mat("M_DW_WallPanel"), Mat("M_DW_Ceiling"), Mat("M_DW_RustMetal"), Mat("M_DW_HazardTrim"),
            };
            shellGO.AddComponent<MeshCollider>().sharedMesh = shell;

            // One door in the middle of every wall; the generator opens the one it connects
            Transform doors = NewChild("Doorways", root.transform, Vector3.zero, Quaternion.identity).transform;
            Place(DoorSlotPath, doors, new Vector3(0f, 0f, Half), 0f, "DoorSlot_North_0");
            Place(DoorSlotPath, doors, new Vector3(Half, 0f, 0f), 90f, "DoorSlot_East_1");
            Place(DoorSlotPath, doors, new Vector3(0f, 0f, -Half), 180f, "DoorSlot_South_2");
            Place(DoorSlotPath, doors, new Vector3(-Half, 0f, 0f), -90f, "DoorSlot_West_3");

            // The boss spawns in the middle when the player walks in
            Transform spawns = NewChild("Spawnpoints", root.transform, Vector3.zero, Quaternion.identity).transform;
            GameObject bossSpawn = Place(SpawnPointPath, spawns, Vector3.zero, 0f, "SpawnPoint_Boss");
            SetArray(bossSpawn.GetComponent<SpawnPoint>(), "enemyPrefabs", new Object[] { AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath) });

            BuildArenaProps(NewChild("Props", root.transform, Vector3.zero, Quaternion.identity).transform);
            BuildArenaLights(NewChild("Lights", root.transform, Vector3.zero, Quaternion.identity).transform);

            PrefabUtility.SaveAsPrefabAsset(root, ArenaPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
        return AssetDatabase.LoadAssetAtPath<GameObject>(ArenaPrefabPath);
    }

    static void BuildArenaProps(Transform props)
    {
        // Tall corner columns (stacked pillars, the top one disappears into the ceiling)
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
                for (int level = 0; level < 3; level++)
                    Place(KitPath + "Pillar.prefab", props, new Vector3(x * 11.4f - 0.3f, level * 4f, z * 11.4f - 0.3f), 0f);

        // Low cover to dodge the laser behind
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
                Place(KitPath + "Cover_Low_2m.prefab", props, new Vector3(x * 5.5f, 0f, z * 5.5f), x * z > 0 ? -45f : 45f);
        Place(KitPath + "Cover_Low_2m.prefab", props, new Vector3(9f, 0f, 4f), 90f);
        Place(KitPath + "Cover_Low_2m.prefab", props, new Vector3(-9f, 0f, -4f), 90f);
        Place(KitPath + "Cover_Low_2m.prefab", props, new Vector3(4f, 0f, -9f), 0f);
        Place(KitPath + "Cover_Low_2m.prefab", props, new Vector3(-4f, 0f, 9f), 0f);

        // Clutter in the corners
        Place(KitPath + "Prop_Crate.prefab", props, new Vector3(-9.6f, 0f, 10.2f), 8f);
        Place(KitPath + "Prop_Crate.prefab", props, new Vector3(-10.2f, 0f, 8.9f), -12f);
        Place(KitPath + "Prop_Crate_Long.prefab", props, new Vector3(9.4f, 0f, 10.6f), 0f);
        Place(KitPath + "Prop_Barrel.prefab", props, new Vector3(10.4f, 0f, 8.6f), 30f);
        Place(KitPath + "Prop_Barrel.prefab", props, new Vector3(-10.4f, 0f, -8.4f), 0f);
        Place(KitPath + "Prop_Crate.prefab", props, new Vector3(-9.4f, 0f, -10.3f), 5f);
        Place(KitPath + "Prop_Generator.prefab", props, new Vector3(9.4f, 0f, -9.8f), 180f);
        Place(KitPath + "Prop_Debris.prefab", props, new Vector3(3.5f, 0f, 2.5f), 40f);
        Place(KitPath + "Prop_Debris.prefab", props, new Vector3(-2.8f, 0f, -3.5f), 160f);

        // Consoles along the north and south walls
        foreach (float x in new[] { -7f, 7f })
        {
            Place(KitPath + "Prop_Console.prefab", props, new Vector3(x, 0f, 11.35f), 0f);
            Place(KitPath + "Prop_Console.prefab", props, new Vector3(x, 0f, -11.35f), 180f);
        }

        // Pipes high up on every wall, and wall lights between the doors
        for (float t = -10f; t <= 10f; t += 4f)
        {
            Place(KitPath + "Prop_Pipe_4m.prefab", props, new Vector3(t, 7.5f, 11.75f), 0f);
            Place(KitPath + "Prop_Pipe_4m.prefab", props, new Vector3(t, 7.5f, -11.75f), 0f);
            Place(KitPath + "Prop_Pipe_4m.prefab", props, new Vector3(11.75f, 7.5f, t), 90f);
            Place(KitPath + "Prop_Pipe_4m.prefab", props, new Vector3(-11.75f, 7.5f, t), 90f);
        }
        foreach (float t in new[] { -9f, -5f, 5f, 9f })
        {
            Place(KitPath + "Prop_WallLight.prefab", props, new Vector3(t, 4.5f, 11.94f), 0f);
            Place(KitPath + "Prop_WallLight.prefab", props, new Vector3(t, 4.5f, -11.94f), 180f);
            Place(KitPath + "Prop_WallLight.prefab", props, new Vector3(11.94f, 4.5f, t), 90f);
            Place(KitPath + "Prop_WallLight.prefab", props, new Vector3(-11.94f, 4.5f, t), -90f);
        }
    }

    static void BuildArenaLights(Transform lights)
    {
        foreach (float x in new[] { -6.5f, 6.5f })
            foreach (float z in new[] { -6.5f, 6.5f })
                AddLight(lights, "CeilingLight", new Vector3(x, 9f, z), new Color(1f, 0.85f, 0.65f), 3f, 14f);
        AddLight(lights, "ShaftLight", new Vector3(0f, 13f, 0f), new Color(0.35f, 0.6f, 1f), 4f, 10f);
    }

    static void AddLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        Light light = NewChild(name, parent, position, Quaternion.identity).AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    // Floor, 10 m walls with a 4x4 m door opening in each, a ceiling with an opening in the middle
    // and a short shaft above it that the boss drops out of.
    // Submeshes: 0 floor, 1 walls, 2 ceiling, 3 shaft, 4 hazard trim
    static Mesh BuildArenaShell()
    {
        var b = new MeshBuilder(5);
        Vector3 up = Vector3.up;

        b.Quad(0, new Vector3(-Half, 0f, -Half), new Vector3(Half, 0f, -Half), new Vector3(Half, 0f, Half), new Vector3(-Half, 0f, Half), up);

        foreach (Vector3 n in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
        {
            Vector3 t = Vector3.Cross(up, n);
            // inside faces
            WallRect(b, 1, n, t, Inner, -Inner, -DoorHalf, 0f, Height, -n);
            WallRect(b, 1, n, t, Inner, DoorHalf, Inner, 0f, Height, -n);
            WallRect(b, 1, n, t, Inner, -DoorHalf, DoorHalf, DoorHeight, Height, -n);
            // outside faces
            WallRect(b, 1, n, t, Half, -Half, -DoorHalf, 0f, Height, n);
            WallRect(b, 1, n, t, Half, DoorHalf, Half, 0f, Height, n);
            WallRect(b, 1, n, t, Half, -DoorHalf, DoorHalf, DoorHeight, Height, n);
            // door jambs and lintel
            foreach (float side in new[] { -1f, 1f })
                b.Quad(1, n * Inner + t * DoorHalf * side, n * Half + t * DoorHalf * side,
                          n * Half + t * DoorHalf * side + up * DoorHeight, n * Inner + t * DoorHalf * side + up * DoorHeight, -t * side);
            b.Quad(1, n * Inner + t * -DoorHalf + up * DoorHeight, n * Half + t * -DoorHalf + up * DoorHeight,
                      n * Half + t * DoorHalf + up * DoorHeight, n * Inner + t * DoorHalf + up * DoorHeight, -up);
            // hazard skirting either side of the door
            WallRect(b, 4, n, t, Inner - 0.01f, -Inner, -DoorHalf, 0f, 0.35f, -n);
            WallRect(b, 4, n, t, Inner - 0.01f, DoorHalf, Inner, 0f, 0.35f, -n);
        }

        // Ceiling around the opening
        CeilingRect(b, 2, -Inner, Inner, Hole, Inner, Height);
        CeilingRect(b, 2, -Inner, Inner, -Inner, -Hole, Height);
        CeilingRect(b, 2, -Inner, -Hole, -Hole, Hole, Height);
        CeilingRect(b, 2, Hole, Inner, -Hole, Hole, Height);
        // Hazard frame around the opening
        CeilingRect(b, 4, -Hole - 0.4f, Hole + 0.4f, Hole, Hole + 0.4f, Height - 0.01f);
        CeilingRect(b, 4, -Hole - 0.4f, Hole + 0.4f, -Hole - 0.4f, -Hole, Height - 0.01f);
        CeilingRect(b, 4, -Hole - 0.4f, -Hole, -Hole, Hole, Height - 0.01f);
        CeilingRect(b, 4, Hole, Hole + 0.4f, -Hole, Hole, Height - 0.01f);

        // Shaft above the opening
        foreach (Vector3 n in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
            WallRect(b, 3, n, Vector3.Cross(up, n), Hole, -Hole, Hole, Height, ShaftTop, -n);
        CeilingRect(b, 3, -Hole, Hole, -Hole, Hole, ShaftTop);

        Mesh mesh = b.ToMesh("SM_DW_BossArena_24x24_Shell");
        return SaveMesh(mesh, ShellMeshPath);
    }

    static void WallRect(MeshBuilder b, int sub, Vector3 n, Vector3 t, float depth, float t0, float t1, float y0, float y1, Vector3 facing)
    {
        Vector3 up = Vector3.up;
        b.Quad(sub, n * depth + t * t0 + up * y0, n * depth + t * t1 + up * y0, n * depth + t * t1 + up * y1, n * depth + t * t0 + up * y1, facing);
    }

    static void CeilingRect(MeshBuilder b, int sub, float x0, float x1, float z0, float z1, float y)
    {
        b.Quad(sub, new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), Vector3.down);
    }

    class MeshBuilder
    {
        readonly List<Vector3> verts = new();
        readonly List<Vector2> uvs = new();
        readonly List<int>[] tris;

        public MeshBuilder(int submeshes)
        {
            tris = new List<int>[submeshes];
            for (int i = 0; i < submeshes; i++) tris[i] = new List<int>();
        }

        // Adds a quad facing the given direction; UVs are world-planar at one repeat per 4 m kit module
        public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f) (b, d) = (d, b);
            int i = verts.Count;
            foreach (Vector3 p in new[] { a, b, c, d })
            {
                verts.Add(p);
                uvs.Add(Planar(p, facing));
            }
            tris[sub].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        static Vector2 Planar(Vector3 p, Vector3 facing)
        {
            if (Mathf.Abs(facing.y) > 0.5f) return new Vector2(p.x, p.z) / 4f;
            Vector3 tangent = Vector3.Cross(Vector3.up, facing).normalized;
            return new Vector2(Vector3.Dot(p, tangent), p.y) / 4f;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = tris.Length;
            for (int i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    static void SetupLevelGenerator(GameObject arena)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(LevelGeneratorPath);
        try
        {
            SetRef(root.GetComponent<LevelGenerator>(), "bossRoomPrefab", arena.GetComponent<Room>());
            PrefabUtility.SaveAsPrefabAsset(root, LevelGeneratorPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    static GameObject Place(string prefabPath, Transform parent, Vector3 position, float yaw, string name = null)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (!prefab)
        {
            Debug.LogWarning($"[BossSetup] Missing prefab {prefabPath}");
            return new GameObject(name ?? Path.GetFileNameWithoutExtension(prefabPath));
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (name != null) go.name = name;
        return go;
    }

    static GameObject NewChild(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        return go;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

    static MeshRenderer NoShadows(MeshRenderer renderer, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        Debug.LogError($"[BossSetup] '{name}' not found under {parent.name}");
        return null;
    }

    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{name}.mat");

    static void Set(Object target, string field, System.Action<SerializedProperty> apply)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogError($"[BossSetup] {target.GetType().Name}.{field} not found");
            return;
        }
        apply(p);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetRef(Object target, string field, Object value) => Set(target, field, p => p.objectReferenceValue = value);
    static void SetInt(Object target, string field, int value) => Set(target, field, p => p.intValue = value);

    static void SetArray(Object target, string field, Object[] values) => Set(target, field, p =>
    {
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    });

    // URP/Unlit set up as transparent + additive (glows, no depth write)
    static Material AdditiveUnlit(string path, Texture texture, Color color, bool twoSided)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = !mat;
        if (isNew) mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));

        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f);   // additive
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.One);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", twoSided ? (float)CullMode.Off : (float)CullMode.Back);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetShaderPassEnabled("DepthOnly", false);
        mat.SetShaderPassEnabled("ShadowCaster", false);
        mat.SetTexture("_BaseMap", texture);
        mat.SetColor("_BaseColor", color);

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material CopyOf(string source, string path)
    {
        if (!File.Exists(path)) AssetDatabase.CopyAsset(source, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Texture2D MakeTexture(string path, int width, int height, TextureWrapMode wrap, System.Func<float, float, float> intensity)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float i = Mathf.Clamp01(intensity((x + 0.5f) / width, (y + 0.5f) / height));
                tex.SetPixel(x, y, new Color(i, i, i, i));
            }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = wrap;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Band(float r, float centre, float halfWidth)
    {
        float d = Mathf.Abs(r - centre) / halfWidth;
        return d >= 1f ? 0f : 1f - d * d;
    }

    static Mesh SaveMesh(Mesh mesh, string path)
    {
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
