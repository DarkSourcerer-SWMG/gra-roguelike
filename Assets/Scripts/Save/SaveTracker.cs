using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps the save file's stats up to date while you play: kills, time spent in levels.
// Saves whenever a scene is left and when the game quits. Created by PauseMenu at startup.
public class SaveTracker : MonoBehaviour
{
    private void OnEnable()
    {
        EnemyHealth.Hit += OnEnemyHit;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDisable()
    {
        EnemyHealth.Hit -= OnEnemyHit;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    void OnEnemyHit(bool killed)
    {
        if (killed) SaveSystem.Data.kills++;
    }

    private void Update()
    {
        if (PauseMenu.InLevel && !PauseMenu.IsPaused) SaveSystem.Data.playTime += Time.unscaledDeltaTime;
    }

    void OnSceneUnloaded(Scene scene)
    {
        if (SaveSystem.HasSave) SaveSystem.Save();
    }

    private void OnApplicationQuit()
    {
        if (SaveSystem.HasSave) SaveSystem.Save();
    }
}
