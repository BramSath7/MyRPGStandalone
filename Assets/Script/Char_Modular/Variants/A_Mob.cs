using System.Collections;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class MobAsist : EffectConfig
{
    [Header("Pool & Catalog")]
    public string PoolKey = "Mob_Partner";
    public string CatalogID;               // ID Prefab di GameCatalog untuk auto-register saat OnAttach
    public int InitPool = 1;
    public int PoolLimit = 5;

    [Header("Summon Settings")]
    public int SpawnCount = 1;
    public int MaxActive = 2;
    public float SpawnRadius = 1.2f;
    public float LifeDuration = 10f;       // <= 0 = permanen sampai mati/combat end

    [Header("Stat Scaling dari Owner")]
    public float BaseHP = 100f;
    public float HPFromOwnerMaxHP = 0.2f;
    public float DamageMultiplier = 0.5f;
    public ActionType AttackActionType = ActionType.Additional;

    public override void BindEvents(Ability ability, ActionPhase setupPhase, int setupIndex)
    {
        if (ability == null) return;

        // Daftarkan pool partner secara otomatis saat ability di-attach
        ability.OnAttach += (ab) =>
        {
            if (!string.IsNullOrEmpty(CatalogID))
                ab.Objs.TryRegisterPartner(PoolKey, CatalogID, InitPool, PoolLimit);
        };

        ability.BindPhase(setupPhase, (ab) =>
        {
            if (ab.Combo != null && ab.Combo.Current != setupIndex) return;
            SummonPartner(ab);
        }, true);
    }

    private void SummonPartner(Ability ab)
    {
        Unit owner = ab.Owner;
        if (owner == null || !owner.IsAlive || owner.LoadedUnit == null) return;

        Vector2 origin = owner.LoadedUnit.rb.position;
        Vector2 center = (ab.Aim != null && ab.Aim.Enabled) ? ab.Aim.GetTargetPos(origin) : origin;

        for (int i = 0; i < SpawnCount; i++)
        {
            // Cek jumlah partner aktif di Ability_Object
            if (MaxActive > 0 && ab.Objs.GetAllActive<S_Obj_Mob>().Count() >= MaxActive)
                break;

            Vector2 offset = Random.insideUnitCircle.normalized * SpawnRadius;
            Vector3 spawnPos = center + offset;

            S_Obj_Mob mob = ab.Objs.SpawnPartner(PoolKey, spawnPos, Quaternion.identity);
            if (mob == null) continue;

            // Setup MobRuntime dengan scaling stat Owner
            float ownerMaxHP = owner.Stats.Get<GamePoint>("Health")?.CurrentTotal ?? 100f;
            float totalHP = BaseHP + (ownerMaxHP * HPFromOwnerMaxHP);

            var runtime = new MobRuntime
            {
                ID = PoolKey,
                Name = PoolKey,
                MaxHealth = totalHP,
                Health = totalHP
            };

            mob.isPlayer = owner.IsPlayer;
            mob.Initialize(runtime);
            mob.OnCombatStarted();

            // Hubungkan event Attack partner ke CalcDmg milik Owner
            mob.Attack += () => HandlePartnerAttack(owner, ab, mob);

            if (LifeDuration > 0f)
                owner.LoadedUnit.StartCoroutine(DespawnAfterDuration(mob, LifeDuration));
        }
    }

    private void HandlePartnerAttack(Unit owner, Ability ab, S_Obj_Mob mob)
    {
        if (owner == null || mob == null || mob.IsDead || mob.LockedTarget == null) return;
        if (!mob.LockedTarget.TryGetComponent<IDamageable>(out var target) || target.IsDead) return;

        float atk = owner.Stats.Get("Attack")?.Value ?? 10f;
        owner.CalcDmg(new Context_Damage
        {
            Attacker = owner,
            Target = target,
            ActionType = AttackActionType,
            HitForm = HitForm.Melee,
            DamageType = DamageType.Direct,
            Element = ab.Data.Element,
            Source = ab.Data.ID,
            BaseDamage = atk * DamageMultiplier,
            Additional = true
        });
    }

    private IEnumerator DespawnAfterDuration(S_Obj_Mob mob, float duration)
    {
        float timer = 0f;
        while (timer < duration)
        {
            if (mob == null || !mob.gameObject.activeInHierarchy || mob.IsDead) yield break;
            timer += Time.deltaTime;
            yield return null;
        }
        if (mob != null && mob.gameObject.activeInHierarchy)
            mob.Despawn();
    }
}
