using System;
using System.Collections.Generic;
using UnityEngine;

public class SamsaraCycleManager : MonoBehaviour
{
    public static SamsaraCycleManager Instance { get; private set; }

    [Header("Konfigurasi Siklus & Spawn")]
    [SerializeField] private Transform _baseSpawnPoint;
    [SerializeField] private GameObject _memoryTracePrefab;
    [SerializeField] private GameObject _playerObject;
    [SerializeField] private int _maxActiveSlots = 4;

    public PlayerCycleData CurrentPlayerData { get; private set; } = new PlayerCycleData();
    public MemoryTraceData LastMemoryTrace { get; private set; } = new MemoryTraceData();


    public List<string> RandomItem = new();
    public event Action OnWorldReset;
    public event Action OnCycleStarted;
    public event Action OnAbilitiesUpdated;

    private GameObject _activeTraceInstance;

    private void Awake() {
        if (Instance != null && Instance != this)  {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    private void Start()
        => StartNewCycle(recordDeath: false, deathPosition: Vector2.zero);
    public void TriggerPlayerDeath(Vector2 deathPosition)
        => StartNewCycle(recordDeath: true, deathPosition: deathPosition);
    public void StartNewCycle(bool recordDeath, Vector2 deathPosition) {
        // 1. Jika dipicu kematian, rekam Memory Trace terlebih dahulu sebelum data di-reset
        if (recordDeath) {
            LastMemoryTrace.RecordDeath(deathPosition, CurrentPlayerData.UnlockedAbilities);
        }
        // 2. Bersihkan ability lama yang terpasang sebelum reset
        UnequipAllActiveAbilities();
        // 3. Reset HP, Radiasi, dan daftar ability
        CurrentPlayerData.ResetForNewCycle();
        // 4. Berikan ability dasar siklus & pasang otomatis
        InitializeDefaultAbilities();
        // 5. Pindahkan player ke titik spawn & reset buff tempur yang masih aktif
        RespawnPlayerAtBase();
        // 6. Munculkan Memory Trace jika ada rekaman kematian sebelumnya
        if (recordDeath) {
            SpawnMemoryTrace();
        }
        // 7. Kabari dunia dan UI bahwa siklus baru dimulai
        OnAbilitiesUpdated?.Invoke();
        OnWorldReset?.Invoke();
        OnCycleStarted?.Invoke();
    }
    private void InitializeDefaultAbilities() {
        if (CurrentPlayerData.UnlockedAbilities.Count > 0) return;

        UnlockAndAutoEquip(new AdaptFleshAbility());
        UnlockAndAutoEquip(new SkeletonArmorAbility());
        UnlockAndAutoEquip(new SynthesisCraftingAbility());
    }
    public void UnlockAndAutoEquip(S_Ability ability)
    {
        if (ability == null) return;

        bool alreadyUnlocked = CurrentPlayerData.UnlockedAbilities.Exists(a => a.AbilityId == ability.AbilityId);
        if (alreadyUnlocked) return;

        CurrentPlayerData.UnlockedAbilities.Add(ability);

        if (CurrentPlayerData.ActiveAbilitySlots.Count < _maxActiveSlots)
        {
            CurrentPlayerData.ActiveAbilitySlots.Add(ability);
            if (_playerObject != null)
            {
                ability.OnEquip(_playerObject);
            }
        }
    }
    private void UnequipAllActiveAbilities()
    {
        if (_playerObject == null) return;

        for (int i = 0; i < CurrentPlayerData.ActiveAbilitySlots.Count; i++)
        {
            CurrentPlayerData.ActiveAbilitySlots[i]?.OnUnequip(_playerObject);
        }
    }
    private void RespawnPlayerAtBase()
    {
        if (_playerObject == null) return;

        if (_baseSpawnPoint != null)
        {
            _playerObject.transform.position = _baseSpawnPoint.position;
        }


        // Pastikan status terhubung ke CurrentPlayerData
        if (_playerObject.TryGetComponent<PlayerStatusController>(out var status))
        {
            status.ClearAllModifiers();
            status.BindCycleData();
        }
    }
    private void SpawnMemoryTrace()
    {
        if (!LastMemoryTrace.HasActiveTrace || _memoryTracePrefab == null) return;

        // Hancurkan objek trace lama di dunia jika pemain mati lagi sebelum mengambilnya
        if (_activeTraceInstance != null)
        {
            Destroy(_activeTraceInstance);
        }

        _activeTraceInstance = Instantiate(_memoryTracePrefab, LastMemoryTrace.DeathPosition, Quaternion.identity);
        if (_activeTraceInstance.TryGetComponent<MemoryTraceInteractable>(out var interactable))
        {
            interactable.Initialize(LastMemoryTrace);
        }
    }
    public void RecoverMemoryTrace(GameObject player) {
        if (!LastMemoryTrace.HasActiveTrace) return;

        foreach (var savedAbility in LastMemoryTrace.SavedAbilities) {
            S_Ability restored = savedAbility.Clone();
            UnlockAndAutoEquip(restored);
        }

        LastMemoryTrace.ClearTrace();
        _activeTraceInstance = null;
        OnAbilitiesUpdated?.Invoke();
    }
    public void RegisterPlayer(GameObject player)
    {
        _playerObject = player;
    }
    public void GainItem() {
        if (RandomItem == null || RandomItem.Count == 0) return;
        if (InventoryAndSynthesis.instance == null) return;

        int randomIndex = UnityEngine.Random.Range(0, RandomItem.Count);
        string selectedItemId = RandomItem[randomIndex];

        var rngValue = UnityEngine.Random.Range(1, 3); 
        InventoryAndSynthesis.instance.AddItem(selectedItemId, rngValue);
    }
}
