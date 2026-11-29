using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameSpawner : MonoBehaviour
{
    public static GameSpawner Instance { get; private set; }

    [Header("Wave & Zone Settings")]
    public WaveConfig Config;
    public Transform field; // Titik pusat area roam mob di scene
    public Vector2 fieldSize = new Vector2(12f, 8f); // Lebar & tinggi area spawn/roam
    public float delayBetweenWaves = 2f;

    // Melacak mob yang sedang aktif di arena untuk mendeteksi kapan wave selesai
    private readonly List<Standalone_Mob> activeMobs = new();
    private bool isSpawningWave;

    public event System.Action<int> OnWaveStarted;
    public event System.Action OnAllWavesCleared;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void OnCombatStart()
    {
        if (Config == null || Config.Groups == null || Config.Groups.Count == 0)
        {
            Debug.LogWarning("[GameSpawner] WaveConfig kosong!");
            return;
        }

        // 1. Daftarkan & Prewarm semua jenis mob yang ada di WaveConfig ke GamePool
        PrewarmWavePools();

        // 2. Mulai dari wave pertama
        Config.CurrentWave = 0;
        StartNextWave();
    }

    private void PrewarmWavePools()
    {
        // Hitung kebutuhan maksimal tiap ID mob agar pool pas dan hemat memori
        Dictionary<string, int> maxMobNeeded = new();

        foreach (var group in Config.Groups)
        {
            Dictionary<string, int> waveCount = new();
            foreach (var mobCfg in group.Mobs)
            {
                if (string.IsNullOrEmpty(mobCfg.ID)) continue;
                waveCount[mobCfg.ID] = waveCount.GetValueOrDefault(mobCfg.ID) + Mathf.Max(1, mobCfg.Count);
            }

            foreach (var kvp in waveCount)
            {
                maxMobNeeded[kvp.Key] = Mathf.Max(maxMobNeeded.GetValueOrDefault(kvp.Key), kvp.Value);
            }
        }

        // Daftarkan ke GamePool
        foreach (var kvp in maxMobNeeded) {
            var prefab = GameCatalog.Instance.GetPrefab(kvp.Key);
            Game_Pool.Instance.RegisterPool<Standalone_Mob>(prefab, init: kvp.Value, limit: kvp.Value + 5);
        }
    }

    public void StartNextWave()
    {
        if (isSpawningWave) return;

        if (Config.CurrentWave >= Config.Groups.Count)
        {
            OnAllWavesCleared?.Invoke();
            return;
        }

        StartCoroutine(SpawnWaveRoutine(Config.Groups[Config.CurrentWave]));
    }

    private IEnumerator SpawnWaveRoutine(GroupConfig group)
    {
        isSpawningWave = true;
        OnWaveStarted?.Invoke(Config.CurrentWave + 1);

        foreach (var mobCfg in group.Mobs)
        {
            int spawnCount = Mathf.Max(1, mobCfg.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                SpawnSingleMob(mobCfg);

                if (mobCfg.SpawnInterval > 0f)
                {
                    yield return new WaitForSeconds(mobCfg.SpawnInterval);
                }
            }
        }

        isSpawningWave = false;
    }

    private void SpawnSingleMob(MobConfig mobCfg) {
        var prefab = GameCatalog.Instance.GetPrefab(mobCfg.ID);
        var pool = Game_Pool.Instance.GetPool<Standalone_Mob>(prefab);
        if (pool == null) return;

        // Tentukan posisi spawn acak di dalam area field
        Vector2 spawnPos = GetRandomPositionInField();
        Standalone_Mob mob = pool.Get(spawnPos, Quaternion.identity);

        // Ambil data dasar mob dari GameCatalog (jika ada ScriptableObject MobData)
        // MobData baseData = GameCatalog.Instance.GetAsset<MobData>(mobCfg.ID);

        // Siapkan Runtime Data & Level
        MobRuntime runtime = new MobRuntime
        {
            ID = mobCfg.ID,
            Name = mobCfg.ID,
            MaxHealth = 100f + (mobCfg.Level * 20f), // Contoh scaling stat berdasarkan level
            Health = 100f + (mobCfg.Level * 20f),
            MoveSpeed = 3f
        };
        runtime.Level.SetLevel(mobCfg.Level);

        mob.Initialize(runtime);

        // Atur zona roam menggunakan field Transform & fieldSize
        Transform zoneCenter = (Config.roamZone != null) ? Config.roamZone : field;
        if (zoneCenter != null)
        {
            mob.SetRoamZone(zoneCenter, fieldSize);
        }

        // Hubungkan callback kematian & pool release
        mob.OnRelease = pool.Release;
        mob.Death += () => HandleMobDeath(mob);

        activeMobs.Add(mob);
        mob.OnCombatStarted();
    }

    private void HandleMobDeath(Standalone_Mob deadMob)
    {
        activeMobs.Remove(deadMob);

        // Jika semua mob di wave ini sudah mati dan proses spawn selesai, lanjut wave berikutnya
        if (!isSpawningWave && activeMobs.Count == 0)
        {
            Config.CurrentWave++;
            Invoke(nameof(StartNextWave), delayBetweenWaves);
        }
    }

    private Vector2 GetRandomPositionInField()
    {
        Transform centerTransform = (Config.roamZone != null) ? Config.roamZone : field;
        Vector2 center = centerTransform != null ? (Vector2)centerTransform.position : Vector2.zero;
        Vector2 half = fieldSize * 0.5f;

        return new Vector2(
            Random.Range(center.x - half.x, center.x + half.x),
            Random.Range(center.y - half.y, center.y + half.y)
        );
    }

    // Visualisasi kotak zona roam & spawn di Unity Scene View
    private void OnDrawGizmosSelected()
    {
        Transform centerTransform = (Config != null && Config.roamZone != null) ? Config.roamZone : field;
        if (centerTransform == null) return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(centerTransform.position, fieldSize);
    }
}

// --- Data Konfigurasi Wave ---

[System.Serializable]
public class WaveConfig
{
    public string ZoneID;
    public Transform roamZone;
    public List<GroupConfig> Groups = new();
    public int CurrentWave;
}

[System.Serializable]
public class GroupConfig
{
    public List<MobConfig> Mobs = new();
}

[System.Serializable]
public class MobConfig
{
    public string ID;
    public int Level = 1;
    public int Count = 1;            // Jumlah mob yang di-spawn untuk entry ini
    public float SpawnInterval = 0f; // Jeda detik antar spawn (0 = muncul bersamaan)
}
