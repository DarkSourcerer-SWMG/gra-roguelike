using UnityEngine;

// Plays one-shot sound effects from a small pool of AudioSources, so any script can fire a sound
// without needing its own AudioSource:
//   SoundFX.Play(clips)                 2D: player weapons, pickups, UI
//   SoundFX.Play(clips, position)       3D: enemies, explosions, doors
// A random clip from the array is picked and its pitch is varied a little so repeats don't sound identical.
public static class SoundFX
{
    const int PoolSize = 32;

    static AudioSource[] pool;
    static int next;

    public static AudioSource Play(AudioClip[] clips, float volume = 1f, float pitchJitter = 0.06f)
        => Play(Pick(clips), null, volume, pitchJitter);

    public static AudioSource Play(AudioClip[] clips, Vector3 position, float volume = 1f, float pitchJitter = 0.06f, float maxDistance = 40f)
        => Play(Pick(clips), position, volume, pitchJitter, maxDistance);

    public static AudioSource Play(AudioClip clip, Vector3? position, float volume = 1f, float pitchJitter = 0.06f, float maxDistance = 40f, float pitch = 1f)
    {
        if (!clip) return null;
        AudioSource source = NextSource();
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
        source.spatialBlend = position.HasValue ? 1f : 0f;
        source.maxDistance = maxDistance;
        if (position.HasValue) source.transform.position = position.Value;
        source.Play();
        return source;
    }

    public static AudioClip Pick(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }

    static AudioSource NextSource()
    {
        if (pool == null || pool[0] == null) CreatePool();

        // Prefer a free source; if all are busy, reuse the oldest one
        for (int i = 0; i < PoolSize; i++)
        {
            AudioSource s = pool[(next + i) % PoolSize];
            if (!s.isPlaying)
            {
                next = (next + i + 1) % PoolSize;
                return s;
            }
        }
        AudioSource oldest = pool[next];
        next = (next + 1) % PoolSize;
        return oldest;
    }

    static void CreatePool()
    {
        var root = new GameObject("SoundFX");
        Object.DontDestroyOnLoad(root);
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject("Source " + i);
            go.transform.SetParent(root.transform);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            // Natural falloff: full volume within 2.5 m, then fading with distance like real sound
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 2.5f;
            s.dopplerLevel = 0f;
            pool[i] = s;
        }
    }
}
