using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Sets up the hanging boss model (exported from Blender/Boss.blend):
//  - SK_Boss.fbx import settings (Generic rig, clips named Spawn/Idle/Attack/Summon/Death, Idle loops)
//  - URP materials (steel, blue glowing eye) remapped onto the model
//  - Boss.controller (Spawn -> Idle, Attack/Summon triggers, Any State -> Death on "Die")
//  - Boss.prefab (model + Animator, no gameplay scripts yet)
// Runs once automatically after the FBX is first added, and again any time from
// Tools > Sharp Shooter > Set Up Boss Model.
[InitializeOnLoad]
public static class BossModelSetup
{
    const string ModelPath = "Assets/Models/Boss/SK_Boss.fbx";
    const string MaterialFolder = "Assets/Models/Boss/Materials";
    const string ControllerPath = "Assets/Animations/Boss/Boss.controller";
    const string PrefabPath = "Assets/Prefabs/Enemies/Boss.prefab";

    static readonly string[] ClipNames = { "Spawn", "Idle", "Attack", "Summon", "Death" };

    // name, colour (linear, as in Blender), metallic, smoothness
    static readonly (string name, Color color, float metallic, float smoothness)[] Materials =
    {
        ("Boss_Shell",     new Color(0.56f, 0.57f, 0.59f),    1.0f, 0.66f),
        ("Boss_SteelDark", new Color(0.38f, 0.39f, 0.41f),    1.0f, 0.58f),
        ("Boss_Rivet",     new Color(0.66f, 0.67f, 0.69f),    1.0f, 0.78f),
        ("Boss_Ring",      new Color(0.72f, 0.73f, 0.75f),    1.0f, 0.75f),
        ("Boss_Fins",      new Color(0.40f, 0.41f, 0.43f),    1.0f, 0.60f),
        ("Boss_Dark",      new Color(0.015f, 0.015f, 0.018f), 0.3f, 0.30f),
        ("Boss_Hazard",    new Color(0.85f, 0.55f, 0.05f),    0.3f, 0.50f),
        ("Boss_Plate",     new Color(0.32f, 0.13f, 0.05f),    0.5f, 0.40f),
        ("Boss_Cable",     new Color(0.03f, 0.03f, 0.032f),   0.1f, 0.25f),
        ("Boss_WireRed",   new Color(0.50f, 0.04f, 0.03f),    0.1f, 0.45f),
        ("Boss_Copper",    new Color(0.75f, 0.38f, 0.18f),    1.0f, 0.65f),
        ("Boss_Core",      new Color(0.05f, 0.35f, 1.0f),     0.0f, 0.70f),
    };

    static BossModelSetup() => RunOnceIfNeeded();

    // First time only: once the FBX has been imported, set everything up
    internal static void RunOnceIfNeeded()
    {
        EditorApplication.delayCall += () =>
        {
            if (File.Exists(ControllerPath) || !File.Exists(ModelPath)) return;
            if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter) return;
            Run();
        };
    }

    class ImportWatcher : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Contains(ModelPath)) RunOnceIfNeeded();
        }
    }

    [MenuItem("Tools/Sharp Shooter/Set Up Boss Model")]
    public static void Run()
    {
        if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter)
        {
            Debug.LogError($"[BossSetup] {ModelPath} not found or not imported yet.");
            return;
        }

        ConfigureModel();
        AnimatorController controller = BuildController();
        BuildPrefab(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"[BossSetup] Done: {ModelPath}, {MaterialFolder}, {ControllerPath}, {PrefabPath}");
    }

    static void ConfigureModel()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;

        // Blender exports the takes as "Boss|Idle" etc.
        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            clip.name = clip.takeName.Split('|').Last();
            clip.loopTime = clip.name == "Idle";
        }
        importer.clipAnimations = clips;

        foreach (var m in Materials)
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), GetMaterial(m.name, m.color, m.metallic, m.smoothness));

        importer.SaveAndReimport();
        Debug.Log($"[BossSetup] Model imported with clips: {string.Join(", ", clips.Select(c => c.name))}");
    }

    static Material GetMaterial(string name, Color linear, float metallic, float smoothness)
    {
        EnsureFolder(MaterialFolder);
        string path = $"{MaterialFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = !mat;
        if (isNew) mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));

        mat.SetColor("_BaseColor", linear.gamma);   // inspector colours are sRGB
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);

        if (name == "Boss_Core")   // the blue eye glows
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.05f, 0.4f, 1f).gamma * 4f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        if (isNew) AssetDatabase.CreateAsset(mat, path);
        else EditorUtility.SetDirty(mat);
        return mat;
    }

    static AnimatorController BuildController()
    {
        EnsureFolder(Path.GetDirectoryName(ControllerPath).Replace('\\', '/'));
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Summon", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__"))
            .ToDictionary(c => c.name);
        foreach (string name in ClipNames)
            if (!clips.ContainsKey(name)) Debug.LogError($"[BossSetup] Clip '{name}' missing from {ModelPath}");

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState spawn  = AddState(sm, clips, "Spawn",  new Vector3(300, 0));
        AnimatorState idle   = AddState(sm, clips, "Idle",   new Vector3(300, 120));
        AnimatorState attack = AddState(sm, clips, "Attack", new Vector3(560, 60));
        AnimatorState summon = AddState(sm, clips, "Summon", new Vector3(560, 180));
        AnimatorState death  = AddState(sm, clips, "Death",  new Vector3(40, 240));
        sm.defaultState = spawn;

        AddExitTransition(spawn, idle);
        AddTriggerTransition(idle, attack, "Attack");
        AddExitTransition(attack, idle);
        AddTriggerTransition(idle, summon, "Summon");
        AddExitTransition(summon, idle);

        AnimatorStateTransition toDeath = sm.AddAnyStateTransition(death);
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Die");
        toDeath.hasExitTime = false;
        toDeath.hasFixedDuration = true;
        toDeath.duration = 0.1f;
        toDeath.canTransitionToSelf = false;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static AnimatorState AddState(AnimatorStateMachine sm, System.Collections.Generic.Dictionary<string, AnimationClip> clips, string name, Vector3 position)
    {
        AnimatorState state = sm.AddState(name, position);
        if (clips.TryGetValue(name, out AnimationClip clip)) state.motion = clip;
        return state;
    }

    static void AddExitTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = 0.95f;
        t.hasFixedDuration = true;
        t.duration = 0.2f;
    }

    static void AddTriggerTransition(AnimatorState from, AnimatorState to, string trigger)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        t.hasExitTime = false;
        t.hasFixedDuration = true;
        t.duration = 0.2f;
    }

    static void BuildPrefab(AnimatorController controller)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var root = new GameObject("Boss");
        try
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Model";

            Animator animator = visual.GetComponent<Animator>();
            if (!animator) animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // The boss moves far from its bind pose (drops from the ceiling, falls on death)
            foreach (SkinnedMeshRenderer smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
                smr.updateWhenOffscreen = true;

            EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
