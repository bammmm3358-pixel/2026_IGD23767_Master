using UnityEngine;

// Put this on every zombie / monster / boss (best on the enemy prefab that SpawnPoint spawns).
// Plays a roar when the enemy appears, and an optional sound when it dies.
// Volume follows the SFX slider of AudioManager.
public class EnemySfx : MonoBehaviour
{
    [Tooltip("Played when the enemy appears (one random clip from the list)")]
    public AudioClip[] spawnRoars;
    [Tooltip("Played when the enemy dies (optional)")]
    public AudioClip deathSound;
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("0 = same volume everywhere, 1 = fully 3D (quieter when far)")]
    [Range(0f, 1f)] public float spatialBlend = 0.8f;
    public float maxDistance = 30f;

    AudioSource src;
    Health health;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        if (src == null) src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = spatialBlend;
        src.maxDistance = maxDistance;
        src.rolloffMode = AudioRolloffMode.Linear;
    }

    void Start()
    {
        health = GetComponent<Health>();
        if (health != null) health.OnDeath += PlayDeath;
        PlaySpawn();   // Start runs the first time the object is active = when it appears
    }

    void OnDestroy()
    {
        if (health != null) health.OnDeath -= PlayDeath;
    }

    float Vol => volume * (AudioManager.Instance != null ? AudioManager.Instance.sfxVolume : 1f);

    public void PlaySpawn()
    {
        if (spawnRoars == null || spawnRoars.Length == 0) return;
        var c = spawnRoars[Random.Range(0, spawnRoars.Length)];
        if (c != null) src.PlayOneShot(c, Vol);
    }

    void PlayDeath()
    {
        if (deathSound == null) return;
        // the object may be destroyed right away, so play at its position
        AudioSource.PlayClipAtPoint(deathSound, transform.position, Vol);
    }
}