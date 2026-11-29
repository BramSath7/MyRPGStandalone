using UnityEngine;

public static class GameNotify {
    public static event System.Action OnGameLoaded;
    public static void LoadGame() => OnGameLoaded?.Invoke();
    public static event System.Action<string> SystemAct;
    public static void TriggerSystemAct(string act) => SystemAct?.Invoke(act);
    public static event System.Action<string> OnCutsceneRequested;
    public static void RequestPlayCutscene(string id)=> OnCutsceneRequested?.Invoke(id);
    public static event System.Action<string> OnCutsceneFinished;
    public static void EndCutscene(string id) => OnCutsceneFinished?.Invoke(id);
    public static event System.Action<string> OnDialogEnded;
    public static void EndDialog(string dialog) => OnDialogEnded?.Invoke(dialog);
    //
    public static event System.Action<string> OnZoneDiscover;
    public static void DiscoverZone(string newZone) => OnZoneDiscover?.Invoke(newZone);
    public static event System.Action OnPlayerDetected;
    public static void PlayerDetected() => OnPlayerDetected?.Invoke();
    public static event System.Action<Vector2> OnMove;
    public static void UpdateMove(Vector2 dir) => OnMove?.Invoke(dir);
    public static event System.Action OnPlayerWiped;
    public static void PlayerDied() => OnPlayerWiped?.Invoke();
    public static event System.Action<MobRuntime> OnEnemyKilled;
    public static void EnemyKilled(MobRuntime mob) => OnEnemyKilled?.Invoke(mob);
    public static event System.Action<string> OnNPCDied;
    public static void NPCDied(string npc) => OnNPCDied?.Invoke(npc);
    public static event System.Action<string> OnPropDestroyed;
    public static void PropDestroyed(string pop) => OnPropDestroyed?.Invoke(pop);
    //
    public static event System.Action<string> OnOpenUI;
    public static void OpenUI(string id) => OnOpenUI?.Invoke(id);
    //
    // 
    public static event System.Action<Shop_Item> OnShopBuy;
    public static void BuyItem(Shop_Item item) => OnShopBuy?.Invoke(item);
    public static event System.Action<ItemCollection, int> OnItemGain;
    public static void GainItem(ItemCollection collection, int amount) => OnItemGain?.Invoke(collection, amount);
}
public static class NotifyCombat {
    public static event System.Action OnCombatStarted;
    public static event System.Action OnCombatPaused;
    public static event System.Action OnCombatEnded;
    public static void StartCombat() => OnCombatStarted?.Invoke();
    public static void PauseCombat() => OnCombatPaused?.Invoke();
    public static void EndCombat() => OnCombatEnded?.Invoke();
    //
    public static event System.Action OnPlayerWiped;
    public static event System.Action<MobRuntime> OnEnemyKilled;
    public static event System.Action<string> OnNPCDied;
    public static event System.Action<string, int> OnPropHit;
    public static void PlayerDied() => OnPlayerWiped?.Invoke();
    public static void EnemyKilled(MobRuntime mob) => OnEnemyKilled?.Invoke(mob);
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