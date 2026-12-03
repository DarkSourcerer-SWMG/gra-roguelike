using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Editor-only helper so Claude Code can drive this open editor while you work: it watches
// Temp/ClaudeBridge/command.txt and runs the lines in it, writing results to Temp/ClaudeBridge/log.txt.
//   refresh                                     import changed files / recompile scripts
//   menu <Menu/Path>                            run a menu item
//   call <TypeName.Method>                      run a static editor method
//   shot <scene path> <name> px py pz rx ry rz [fov]   render a 1280x720 screenshot of that scene to <name>.png
//   close <scene path>                          close a scene that was opened for screenshots
// Safe to delete once you don't need it; nothing in the game uses it.
[InitializeOnLoad]
public static class ClaudeBridge
{
    const string Folder = "Temp/ClaudeBridge";
    static string CommandFile => Path.Combine(Folder, "command.txt");
    static string LogFile => Path.Combine(Folder, "log.txt");
    static double nextPoll;

    static ClaudeBridge()
    {
        Directory.CreateDirectory(Folder);
        EditorApplication.update += Poll;
        Application.logMessageReceived += (message, stack, type) =>
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                Log($"{type}: {message}\n{stack}");
            else if (message.StartsWith("[")) Log(message);
        };
        Log("bridge ready");
    }

    public static void Log(string text)
    {
        try { File.AppendAllText(LogFile, $"{DateTime.Now:HH:mm:ss} {text}\n"); } catch { }
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 0.5;
        if (!File.Exists(CommandFile) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        string[] lines;
        try { lines = File.ReadAllLines(CommandFile); File.Delete(CommandFile); }
        catch { return; }

        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            try { Run(line); }
            catch (Exception e) { Log($"FAILED '{line}': {e}"); }
        }
    }

    static void Run(string line)
    {
        string verb = line.Split(' ')[0];
        string rest = line.Length > verb.Length ? line.Substring(verb.Length + 1).Trim() : "";
        switch (verb)
        {
            case "refresh":
                AssetDatabase.Refresh();
                Log("refreshed");
                break;
            case "menu":
                Log($"menu '{rest}': {EditorApplication.ExecuteMenuItem(rest)}");
                break;
            case "call":
                int dot = rest.LastIndexOf('.');
                Type type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(rest.Substring(0, dot))).FirstOrDefault(t => t != null);
                MethodInfo method = type?.GetMethod(rest.Substring(dot + 1), BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (method == null) { Log($"call: {rest} not found"); break; }
                method.Invoke(null, null);
                Log($"called {rest}");
                break;
            case "shot":
                Shot(rest);
                break;
            case "close":
                Scene scene = SceneManager.GetSceneByPath(rest);
                if (scene.isLoaded && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scene, true);
                Log($"closed {rest}");
                break;
            default:
                Log($"unknown command '{line}'");
                break;
        }
    }

    // shot <scene path> <name> px py pz rx ry rz [fov]   (scene path may not contain spaces)
    static void Shot(string args)
    {
        string[] a = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string path = a[0], name = a[1];
        Vector3 pos = new Vector3(F(a[2]), F(a[3]), F(a[4]));
        Vector3 euler = new Vector3(F(a[5]), F(a[6]), F(a[7]));
        float fov = a.Length > 8 ? F(a[8]) : 70f;

        Scene scene = OpenForWork(path);
        Scene previous = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(scene);

        var go = new GameObject("ClaudeShotCamera") { hideFlags = HideFlags.DontSave };
        SceneManager.MoveGameObjectToScene(go, scene);
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        try
        {
            Camera cam = go.AddComponent<Camera>();
            cam.scene = scene;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.targetTexture = rt;

            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string file = Path.Combine(Folder, name + ".png");
            File.WriteAllBytes(file, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            Log($"shot {file}");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
            rt.Release();
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    public static Scene OpenForWork(string path)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        return scene;
    }

    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
}
