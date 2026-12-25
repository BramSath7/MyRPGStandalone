using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class S_Combat : MonoBehaviour {
    public static S_Combat instance;
    public List<Unit> RegisteredPlayer = new();
    public List<Unit> Player => RegisteredPlayer.Where(u => u.IsPlayer == true).ToList();
    public List<MobRuntime> Mobs = new();
    public List<IDValue> ItemDrops = new();
    private void Awake()  {
        instance = this;
        NotifyCombat.OnUnitBaked += Register;
        NotifyCombat.OnUnitKilled += Unregister;
        NotifyCombat.OnEnemyKilled += OnEnemyKilled;
    }
    private void OnDestroy() {
        NotifyCombat.OnUnitBaked -= Register;
        NotifyCombat.OnUnitKilled -= Unregister;
        NotifyCombat.OnEnemyKilled -= OnEnemyKilled;
    }
    //
    private void OnCombatStart() { }
    private void OnCombatEnd() { }

    //
    private void Register(Unit unit) {
        if (!RegisteredPlayer.Contains(unit))
            RegisteredPlayer.Add(unit);
    }
    private void Unregister(Unit unit) {
        if (RegisteredPlayer.Contains(unit))
            RegisteredPlayer.Remove(unit);
    }
    private void OnEnemyKilled(MobRuntime mob)
    {
        if (mob == null) return;

        // 1. Proses Drop Item (jika daftar tidak kosong)
        if (ItemDrops != null && ItemDrops.Count > 0)
        {
            // Pilih index secara acak dari list ItemDrops
            int randomIndex = UnityEngine.Random.Range(0, ItemDrops.Count);
            IDValue selectedDrop = ItemDrops[randomIndex];

            if (selectedDrop != null && !string.IsNullOrEmpty(selectedDrop.ID))
            {
                // Ambil Data_Item dari GameCatalog berdasarkan ID terpilih
                var data = GameCatalog.Instance.GetAsset<Data_Item>(selectedDrop.ID);

                // Acak jumlah antara 0 hingga Value (inklusif)
                // Gunakan Random.Range(1, selectedDrop.Value + 1) jika minimal harus drop 1
                int amount = UnityEngine.Random.Range(0, selectedDrop.Value + 1);

                if (data != null && amount > 0)
                {
                    A_Inventory.Instance?.Add(data, amount);
                }
            }
        }

        // 2. Proses EXP
        Standalone_Manager.Instance.LoadedRuntime?.LevelProgress.AddExp(mob.Level.CurrentLevel * 5f);
    }
}

public static class NotifyCombat {
    public static event System.Action OnCombatStarted;
    public static event System.Action OnCombatPaused;
    public static event System.Action OnCombatEnded;
    public static void StartCombat() => OnCombatStarted?.Invoke();
    public static void PauseCombat() => OnCombatPaused?.Invoke();
    public static void EndCombat() => OnCombatEnded?.Invoke();
    //
    public static event System.Action<Unit> OnUnitBaked;
    public static event System.Action<Unit> OnUnitPrepared;
    public static event System.Action<Unit> OnUnitKilled;
    public static event System.Action<MobRuntime> OnEnemyKilled;
    public static event System.Action<string> OnNPCDied;
    public static event System.Action<string, int> OnPropHit;
    public static void UnitPrepared(this Unit unit) => OnUnitPrepared?.Invoke(unit);
    public static void UnitBaked(this Unit unit) => OnUnitBaked?.Invoke(unit);
    public static void UnitDied(this Unit unit) => OnUnitKilled?.Invoke(unit);
    public static void EnemyKilled(this MobRuntime mob) => OnEnemyKilled?.Invoke(mob);
    public static void NPCDied(string npc) => OnNPCDied?.Invoke(npc);
    public static void PropHit(this Obj_Prop prop, string id, int value)
        => OnPropHit?.Invoke(id, value);

    //
    // Before Dmg 
    // After Hit
    // Take Damaged 
    // Crit Hit
    // OnDodge 
    // OnParry 
    // OnBlock 
    // OnHeal - OnOverHeal
    //
    // OnBuff Added, Removed
    // OnCC Applied 
    //
    // Ability : Cast, Release 
    // Resources : Spent, Full 
    //
    // OnWaveStart 
}