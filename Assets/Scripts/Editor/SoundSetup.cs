using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Hooks the sound effects in Assets/Audio/SFX up to the weapons, player, HUD, enemies, boss,
// pickups and doors, and sets up the enemies' ammo drops.
//  - SFX/    : your own pistol gunshot, pistol reload and walking recordings (used for those)
//  - Guns/   : CC0 gun recordings for the machine gun and sniper (Guns/License.txt)
//  - Synth/  : gunshots, melee swings, spider screech, boss laser (made for this project)
//  - Kenney/ : CC0 sounds from kenney.nl (Sci-Fi, Impact and Interface packs, see License.txt)
// Runs once automatically (when the pistol has no shoot sounds yet) and again any time from
// Tools > Sharp Shooter > Set Up Sounds And Drops. Running it again overwrites the clip choices.
[InitializeOnLoad]
public static class SoundSetup
{
    const string Synth = "Assets/Audio/SFX/Synth/";
    const string Guns = "Assets/Audio/SFX/Guns/";
    const string Kenney = "Assets/Audio/SFX/Kenney/";
    const string Custom = "Assets/Audio/SFX/";
    const string PistolShot = Custom + "pistol-gunshot.wav";
    const string PistolReload = Custom + "pistol-reload.mp3";
    const string Walking = Custom + "walking.wav";
    const string AmmoPickupPath = "Assets/Prefabs/Pickups/AmmoPickup.prefab";

    static SoundSetup()
    {
        EditorApplication.delayCall += RunIfNeeded;
    }

    class ImportWatcher : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Any(p => p.StartsWith("Assets/Audio/SFX/"))) EditorApplication.delayCall += RunIfNeeded;
        }
    }

    // Runs when the pistol isn't using your gunshot recording yet (first setup, or after an update)
    static void RunIfNeeded()
    {
        var pistol = AssetDatabase.LoadAssetAtPath<WeaponSO>("Assets/Scriptable Objects/Pistol.asset");
        if (!pistol) return;
        bool upToDate = pistol.ShootSounds != null && pistol.ShootSounds.Length > 0 && pistol.ShootSounds[0]
            && AssetDatabase.GetAssetPath(pistol.ShootSounds[0]) == PistolShot;
        if (upToDate) return;
        if (!CustomClip(PistolShot) || !CustomClip(PistolReload) || !CustomClip(Walking)) return;   // not imported yet
        if (GunGroup("MachineGun").Length == 0 || Group("footstep_concrete").Length == 0 || !SynthClip("Servo_01")) return;   // not imported yet
        Run();
    }

    [MenuItem("Tools/Sharp Shooter/Set Up Sounds And Drops")]
    public static void Run()
    {
        SetupWeapons();
        SetupPlayer();
        SetupHUD();
        SetupEnemies();
        SetupBoss();
        SetupMisc();
        AssetDatabase.SaveAssets();
        Debug.Log("[SoundSetup] Sounds and ammo drops set up");
    }

    // ---------------------------------------------------------------------

    static void SetupWeapons()
    {
        // Your pistol recordings: one reload clip covering the whole 2.1 s reload, so no separate end sound
        Weapon("Pistol", new[] { CustomClip(PistolShot) }, 0.5f, CustomClip(PistolReload), null);
        // Real recordings (Guns/License.txt)
        Weapon("Machine Gun", GunGroup("MachineGun"), 0.6f, Group("impactMetal_light")[1], Group("switch")[3]);
        Weapon("Sniper Rifle", GunGroup("Sniper"), 0.95f, Group("impactMetal_light")[2], Group("switch")[4]);
        Weapon("Melee", SynthGroup("Melee_Swing"), 0.7f, null, null);
    }

    static void Weapon(string name, AudioClip[] shoot, float volume, AudioClip reloadStart, AudioClip reloadEnd)
    {
        var so = AssetDatabase.LoadAssetAtPath<WeaponSO>($"Assets/Scriptable Objects/{name}.asset");
        if (!so) { Debug.LogWarning($"[SoundSetup] WeaponSO '{name}' not found"); return; }
        so.ShootSounds = shoot;
        so.ShootVolume = volume;
        so.ReloadStartSound = reloadStart;
        so.ReloadEndSound = reloadEnd;
        EditorUtility.SetDirty(so);
    }

    static void SetupPlayer()
    {
        EditPrefab("Assets/Prefabs/Player/Player.prefab", root =>
        {
            ActiveWeapon weapons = root.GetComponentInChildren<ActiveWeapon>(true);
            SetArray(weapons, "emptySounds", Group("click"));
            SetArray(weapons, "switchSounds", Group("switch"));
            SetArray(root.GetComponentInChildren<PlayerHealth>(true), "hurtSounds", Group("impactPunch_heavy"));

            // Your walking recording, looped while the player moves on the ground (in 2D)
            var none = new AudioClip[0];
            Walker(root, stepDistance: 1.9f, volume: 0.35f, servoVolume: 0f, pitch: 1f, hiss: 0f, flat2D: true,
                none, none, none, CustomClip(Walking));
        });
    }

    static void SetupHUD()
    {
        EditPrefab("Assets/Prefabs/Player/Overlay Canvas.prefab", root =>
        {
            RobotHUD hud = root.GetComponentInChildren<RobotHUD>(true);
            SetArray(hud, "hitSounds", Group("tick"));
            SetArray(hud, "killSounds", Group("impactPlate_medium"));
        });
    }

    static void SetupEnemies()
    {
        var ammo = AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPickupPath);

        EditPrefab("Assets/Prefabs/Enemies/Spider.prefab", root =>
        {
            EnemySounds(root, ammo, 0.3f);
            SetArray(root.GetComponentInChildren<Spider>(true), "leapSounds", SynthGroup("Spider_Leap"));
            // Many small metal legs: quick, light, high-pitched ticks
            Walker(root, stepDistance: 0.45f, volume: 0.3f, servoVolume: 0.18f, pitch: 1.5f, hiss: 0f, flat2D: false,
                new AudioClip[0], Group("impactMetal_light"), SynthGroup("ServoSmall"));
        });
        EditPrefab("Assets/Prefabs/Enemies/RobotGunner.prefab", root =>
        {
            EnemySounds(root, ammo, 0.3f);
            SetArray(root.GetComponentInChildren<RobotGunner>(true), "shootSounds", Group("laserSmall"));
            // Heavy humanoid robot: low clanking steps with servo whirr and hydraulic hiss
            Walker(root, stepDistance: 1.1f, volume: 0.75f, servoVolume: 0.35f, pitch: 0.8f, hiss: 0.25f, flat2D: false,
                Group("footstep_concrete"), Group("impactPlate_light"), SynthGroup("Servo"));
        });
        EditPrefab("Assets/Prefabs/Enemies/Robot.prefab", root =>
        {
            EnemySounds(root, ammo, 0.3f);
            SetArray(root.GetComponentInChildren<Robot>(true), "explodeSounds", Group("lowFrequency_explosion"));

            // Floats instead of walking: looping hover hum
            AudioSource hum = root.GetComponent<AudioSource>();
            if (!hum) hum = root.AddComponent<AudioSource>();
            hum.clip = SynthClip("Hover_Loop");
            hum.loop = true;
            hum.playOnAwake = true;
            hum.volume = 0.35f;
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Logarithmic;
            hum.minDistance = 1.5f;
            hum.maxDistance = 25f;
            hum.dopplerLevel = 0.5f;
            RobotMovementSounds sounds = GetOrAdd<RobotMovementSounds>(root);
            Set(sounds, "hoverLoop", p => p.objectReferenceValue = hum);
        });
    }

    static void Walker(GameObject root, float stepDistance, float volume, float servoVolume, float pitch, float hiss, bool flat2D,
        AudioClip[] footfalls, AudioClip[] clanks, AudioClip[] servos, AudioClip walkLoop = null)
    {
        RobotMovementSounds sounds = GetOrAdd<RobotMovementSounds>(root);
        SetArray(sounds, "footfallSounds", footfalls);
        SetArray(sounds, "clankSounds", clanks);
        SetArray(sounds, "servoSounds", servos);
        SetArray(sounds, "hissSounds", SynthGroup("Hydraulic"));
        Set(sounds, "stepDistance", p => p.floatValue = stepDistance);
        Set(sounds, "volume", p => p.floatValue = volume);
        Set(sounds, "servoVolume", p => p.floatValue = servoVolume);
        Set(sounds, "pitch", p => p.floatValue = pitch);
        Set(sounds, "hissChance", p => p.floatValue = hiss);
        Set(sounds, "flat2D", p => p.boolValue = flat2D);
        Set(sounds, "walkLoop", p => p.objectReferenceValue = walkLoop);
    }

    static T GetOrAdd<T>(GameObject go) where T : Component => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

    static void EnemySounds(GameObject root, GameObject drop, float dropChance)
    {
        EnemyHealth health = root.GetComponentInChildren<EnemyHealth>(true);
        SetArray(health, "hitSounds", Group("impactMetal_medium"));
        SetArray(health, "deathSounds", Group("explosionCrunch"));
        Set(health, "dropPrefab", p => p.objectReferenceValue = drop);
        Set(health, "dropChance", p => p.floatValue = dropChance);
    }

    static void SetupBoss()
    {
        var ammo = AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPickupPath);
        EditPrefab("Assets/Prefabs/Enemies/Boss.prefab", root =>
        {
            EnemyHealth health = root.GetComponent<EnemyHealth>();
            SetArray(health, "hitSounds", Group("impactMetal_medium"));
            SetArray(health, "deathSounds", new AudioClip[0]);   // the Boss script plays its own
            Set(health, "dropPrefab", p => p.objectReferenceValue = ammo);
            Set(health, "dropChance", p => p.floatValue = 1f);   // always leaves ammo behind

            // Looping beam hum, on the eye light so it moves with the eye
            Boss boss = root.GetComponent<Boss>();
            Light eyeLight = root.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.name == "Eye Light");
            AudioSource loop = null;
            if (eyeLight)
            {
                loop = eyeLight.GetComponent<AudioSource>();
                if (!loop) loop = eyeLight.gameObject.AddComponent<AudioSource>();
                loop.clip = SynthClip("Boss_LaserBeamLoop");
                loop.loop = true;
                loop.playOnAwake = false;
                loop.volume = 0.6f;
                loop.spatialBlend = 1f;
                loop.rolloffMode = AudioRolloffMode.Linear;
                loop.minDistance = 4f;
                loop.maxDistance = 60f;
                loop.dopplerLevel = 0f;
            }

            SetArray(boss, "spawnSounds", Group("thrusterFire"));
            Set(boss, "chargeSound", p => p.objectReferenceValue = SynthClip("Boss_LaserCharge"));
            SetArray(boss, "fireSounds", Group("laserLarge"));
            Set(boss, "beamLoop", p => p.objectReferenceValue = loop);
            SetArray(boss, "summonSounds", Group("doorOpen"));
            SetArray(boss, "deathSounds", Group("lowFrequency_explosion"));
            SetArray(boss, "crashSounds", Group("impactMetal_heavy"));
        });
    }

    static void SetupMisc()
    {
        EditPrefab("Assets/Prefabs/VFX/Teleport VFX.prefab", root =>
            SetArray(root.GetComponent<EnemyTeleport>(), "sounds", Group("forceField")));

        // Ammo boxes refill whatever gun needs it (no fixed weapon) so enemy drops are always useful
        EditPrefab(AmmoPickupPath, root =>
        {
            AmmoPickup pickup = root.GetComponentInChildren<AmmoPickup>(true);
            Set(pickup, "weaponSO", p => p.objectReferenceValue = null);
            SetArray(pickup, "pickupSounds", Group("confirmation"));
        });

        EditPrefab("Assets/Prefabs/Pickups/Base Weapon Pickup.prefab", root =>
            SetArray(root.GetComponentInChildren<WeaponPickup>(true), "pickupSounds", Group("maximize")));

        EditPrefab("Assets/Prefabs/Rooms/Room Component Prefabs/DoorSlot.prefab", root =>
        {
            DoorSlot slot = root.GetComponent<DoorSlot>();
            SetArray(slot, "closeSounds", Group("doorClose"));
            SetArray(slot, "openSounds", Group("doorOpen"));
        });
    }

    // ---------------------------------------------------------------------

    static AudioClip[] GunGroup(string prefix) => Directory.GetFiles(Guns, prefix + "_??.wav")
        .OrderBy(p => p).Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p.Replace('\\', '/'))).Where(c => c).ToArray();

    static AudioClip CustomClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

    static AudioClip SynthClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Synth}{name}.wav");

    static AudioClip[] SynthGroup(string prefix) => Directory.GetFiles(Synth, prefix + "_??.wav")
        .OrderBy(p => p).Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p.Replace('\\', '/'))).Where(c => c).ToArray();

    // Kenney files are named like laserSmall_000.ogg
    static AudioClip[] Group(string prefix) => Directory.GetFiles(Kenney, prefix + "_???.ogg")
        .OrderBy(p => p).Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p.Replace('\\', '/'))).Where(c => c).ToArray();

    static void EditPrefab(string path, System.Action<GameObject> edit)
    {
        if (!File.Exists(path)) { Debug.LogWarning($"[SoundSetup] {path} not found"); return; }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void Set(Object target, string field, System.Action<SerializedProperty> apply)
    {
        if (!target) { Debug.LogWarning($"[SoundSetup] Missing component for '{field}'"); return; }
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[SoundSetup] {target.GetType().Name}.{field} not found"); return; }
        apply(p);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(Object target, string field, AudioClip[] clips) => Set(target, field, p =>
    {
        p.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
    });
}
