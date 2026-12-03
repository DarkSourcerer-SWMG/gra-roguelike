using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Everything the game remembers between sessions. To save something new (scrap, upgrades...) add a
// field here: older save files simply load it with its default value.
[System.Serializable]
public class SaveData
{
    public int version = 1;
    public List<string> clearedWorlds = new();   // scene names of worlds whose boss has been beaten
    public int runs;
    public int kills;
    public int deaths;
    public int bossesDefeated;
    public float playTime;                        // seconds spent in levels
    public string lastSaved;
}

// Reads and writes the save file as JSON in Application.persistentDataPath
// (on Windows: %USERPROFILE%\AppData\LocalLow\<Company>\<Product>\save.json).
// Settings (volume, sensitivity) are not in here; they live in GameSettings / PlayerPrefs.
public static class SaveSystem
{
    const string FileName = "save.json";
    static SaveData data;

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
    public static bool HasSave => File.Exists(FilePath);

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        data = null;
        if (HasSave)
        {
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (System.Exception e)
            {
                // Keep the broken file next to it instead of silently overwriting it
                Debug.LogWarning($"Save file could not be read, starting a new one ({e.Message})");
                File.Copy(FilePath, FilePath + ".broken", true);
            }
        }
        data ??= new SaveData();
        data.clearedWorlds ??= new List<string>();
    }

    public static void Save()
    {
        SaveData current = Data;
        current.lastSaved = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        // Write to a temp file first so a crash mid-write can't corrupt the save
        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(current, true));
        if (File.Exists(FilePath)) File.Delete(FilePath);
        File.Move(temp, FilePath);
    }

    public static void NewGame()
    {
        data = new SaveData();
        Save();
    }

    public static bool IsCleared(string scene) => !string.IsNullOrEmpty(scene) && Data.clearedWorlds.Contains(scene);

    public static void MarkCleared(string scene)
    {
        if (!IsCleared(scene)) Data.clearedWorlds.Add(scene);
        Data.bossesDefeated++;
        Save();
    }

    public static string FormatPlayTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return $"{s / 3600:00}:{s / 60 % 60:00}:{s % 60:00}";
    }
}
