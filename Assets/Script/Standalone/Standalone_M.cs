using System;
using UnityEngine;

public class SamsaraCycleManager : MonoBehaviour
{
    public static SamsaraCycleManager Instance { get; private set; }

    [Header("Konfigurasi Siklus & Spawn")]
    [SerializeField] private Transform _baseSpawnPoint;
    [SerializeField] private GameObject _memoryTracePrefab;
    [SerializeField] private GameObject _playerObject;

    public PlayerCycleData CurrentPlayerData { get; private set; } = new PlayerCycleData();
    public MemoryTraceData LastMemoryTrace { get; private set; } = new MemoryTraceData();

    public event Action OnWorldReset;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        InitializeDefaultAbilities();
    }

    private void InitializeDefaultAbilities()
    {
        if (CurrentPlayerData.UnlockedAbilities.Count == 0)
        {
            var adaptFlesh = new AdaptFleshAbility();
            var skeletonArmor = new SkeletonArmorAbility();

            CurrentPlayerData.UnlockedAbilities.Add(adaptFlesh);
            CurrentPlayerData.UnlockedAbilities.Add(skeletonArmor);

            CurrentPlayerData.ActiveAbilitySlots.Add(adaptFlesh);
            CurrentPlayerData.ActiveAbilitySlots.Add(skeletonArmor);
        }
    }

    public void TriggerPlayerDeath(Vector2 deathPosition)
    {
        // 1. Simpan lokasi kematian dan daftar ability ke MemoryTraceData
        LastMemoryTrace.RecordDeath(deathPosition, CurrentPlayerData.UnlockedAbilities);

        // 2. Reset data pemain untuk siklus baru
        CurrentPlayerData.ResetForNewCycle();

        // 3. Kembalikan pemain ke titik aman markas
        if (_playerObject != null && _baseSpawnPoint != null)
        {
            _playerObject.transform.position = _baseSpawnPoint.position;
            var status = _playerObject.GetComponent<PlayerSurvivalStatus>();
            if (status != null) status.SyncFromCycleData();
        }

        // 4. Spawn objek Memory Trace di lokasi kematian sebelumnya
        SpawnMemoryTrace();

        // 5. Beri sinyal ke seluruh sistem dunia (musuh/rintangan) untuk reset
        OnWorldReset?.Invoke();
    }

    private void SpawnMemoryTrace()
    {
        if (!LastMemoryTrace.HasActiveTrace || _memoryTracePrefab == null) return;

        GameObject traceObj = Instantiate(_memoryTracePrefab, LastMemoryTrace.DeathPosition, Quaternion.identity);
        var interactable = traceObj.GetComponent<MemoryTraceInteractable>();
        if (interactable != null)
        {
            interactable.Initialize(LastMemoryTrace);
        }
    }

    public void RecoverMemoryTrace(GameObject player)
    {
        if (!LastMemoryTrace.HasActiveTrace) return;

        foreach (var savedAbility in LastMemoryTrace.SavedAbilities)
        {
            bool alreadyUnlocked = CurrentPlayerData.UnlockedAbilities.Exists(a => a.AbilityId == savedAbility.AbilityId);
            if (!alreadyUnlocked)
            {
                S_Ability restored = savedAbility.Clone();
                CurrentPlayerData.UnlockedAbilities.Add(restored);
                if (CurrentPlayerData.ActiveAbilitySlots.Count < 4)
                {
                    CurrentPlayerData.ActiveAbilitySlots.Add(restored);
                    restored.OnEquip(player);
                }
            }
        }

        LastMemoryTrace.ClearTrace();
    }
}

