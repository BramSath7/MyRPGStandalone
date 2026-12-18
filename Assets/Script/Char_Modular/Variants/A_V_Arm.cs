
using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ArmamentSpawn : EffectConfig
{
    [Header("Pool Setup")]
    public string ArmamentKey = "mainArmament";
    public string ArmamentPrefab;
    public int Init = 2;
    public int Limit = 5;

    [Header("Spawn Rules")]
    public int MaxActive = 2;
    public bool ReplaceOldest = true;
    public bool SpawnAtOwner = false;

    [Header("Stats")]
    public float BaseHP = 50f;
    public float HPRatioFromOwner = 0.2f;

    private readonly Dictionary<Ability, List<(S_Obj_Armanent arm, Action<S_Obj_Armanent> handler)>> _activeMap = new();
    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex)
    {
        ability.OnAttach += (a) => {
            a.Objs.TryRegisterArmament(ArmamentKey, ArmamentPrefab, Init, Limit);
            if (!_activeMap.ContainsKey(a))
                _activeMap[a] = new List<(S_Obj_Armanent, Action<S_Obj_Armanent>)>();
        };

        // Bersihkan saat pertarungan selesai agar tidak terputus di tengah kombo Override
        ability.OnCombatEnd += (a) => {
            if (_activeMap.TryGetValue(a, out var activeList))
            {
                for (int i = activeList.Count - 1; i >= 0; i--)
                {
                    var entry = activeList[i];
                    if (entry.arm != null)
                    {
                        entry.arm.OnDestroyed -= entry.handler;
                        a.Objs.Release(entry.arm);
                    }
                }
                activeList.Clear();
                _activeMap.Remove(a);
            }
        };

        ability.BindPhase(phase, (a) => {
            if (a.Combo != null && a.Combo.Current != comboIndex) return;
            SpawnArmament(a);
        }, true);
    }

    private void SpawnArmament(Ability ability)
    {
        if (ability.Owner == null) return;
        if (!_activeMap.TryGetValue(ability, out var activeList)) return;

        for (int i = activeList.Count - 1; i >= 0; i--)
        {
            var entry = activeList[i];
            if (entry.arm == null || entry.arm.IsDead)
            {
                if (entry.arm != null) entry.arm.OnDestroyed -= entry.handler;
                activeList.RemoveAt(i);
            }
        }

        if (MaxActive > 0 && activeList.Count >= MaxActive)
        {
            if (!ReplaceOldest) return;
            var oldest = activeList[0];
            activeList.RemoveAt(0);
            oldest.arm.OnDestroyed -= oldest.handler;
            ability.Objs.Release(oldest.arm);
        }

        Vector3 spawnPos = SpawnAtOwner
            ? (Vector3)ability.Owner.CurrentPos
            : (Vector3)ability.Aim.Handle.LockedPos;

        var armament = ability.Objs.SpawnArmament(ArmamentKey, spawnPos, Quaternion.identity);
        if (armament == null) return;

        float ownerMaxHP = ability.Owner.Stats.Get("MaxHP")?.Value ?? 100f;
        float totalHP = BaseHP + (ownerMaxHP * HPRatioFromOwner);
        armament.Init(ability.Owner, totalHP);

        Action<S_Obj_Armanent> onDestroyedHandler = null;
        onDestroyedHandler = (arm) => {
            arm.OnDestroyed -= onDestroyedHandler;
            activeList.RemoveAll(x => ReferenceEquals(x.arm, arm));
            ability.Objs.Release(arm);
        };

        armament.OnDestroyed += onDestroyedHandler;
        activeList.Add((armament, onDestroyedHandler));
    }
}
[Serializable]
public class ArmamentCommand : EffectConfig
{
    [Header("Target Filter")]
    [Tooltip("Kosongkan untuk memerintahkan SEMUA armament aktif milik Owner, atau isi Key tertentu (misal: 'mainArmament').")]
    public string TargetArmamentKey = "";
    public bool OnlyFromThisAbility = false;

    [Header("Command Settings")]
    public ArmamentCommandType Command = ArmamentCommandType.AttackTarget;
    public float DamageMultiplier = 1.5f;
    public float Radius = 3f;
    public float Duration = 3f;

    public override void BindEvents(Ability ability, ActionPhase phase, int comboIndex)
    {
        ability.BindPhase(phase, (ab) => {
            if (ab.Combo != null && ab.Combo.Current != comboIndex) return;
            ExecuteCommand(ab);
        }, true);
    }

    private void ExecuteCommand(Ability ability)
    {
        var owner = ability.Owner;
        if (owner == null) return;

        // 1. Kumpulkan semua Armament aktif yang sesuai filter
        List<S_Obj_Armanent> armaments = CollectActiveArmaments(ability);
        if (armaments.Count == 0) return;

        Vector2 aimPos = ability.Aim.Handle != null ? ability.Aim.Handle.LockedPos : owner.CurrentPos;
        Vector2 aimDir = ability.AIMDir;
        var lockedTarget = ability.Aim.Handle?.LockedTarget;

        // 2. Eksekusi perintah ke setiap armament
        for (int i = armaments.Count - 1; i >= 0; i--)
        {
            var arm = armaments[i];
            if (arm == null || arm.IsDead) continue;

            switch (Command)
            {
                case ArmamentCommandType.AttackTarget:
                    // Panggil fungsi serangan pada S_Obj_Armanent (sesuaikan nama method di skripmu)
                    arm.CommandAttack(aimPos, aimDir, lockedTarget, DamageMultiplier);
                    break;

                case ArmamentCommandType.MoveToAim:
                    // Pindahkan ke posisi Aim (bisa disebar sedikit agar tidak menumpuk)
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.5f;
                    arm.CommandMove(aimPos + offset);
                    break;

                case ArmamentCommandType.Overcharge:
                    arm.CommandOvercharge(Duration, DamageMultiplier);
                    break;

                case ArmamentCommandType.Detonate:
                    TriggerDetonation(owner, ability, arm);
                    break;
            }
        }
    }
    private void TriggerDetonation(Unit owner, Ability ability, S_Obj_Armanent arm)
    {
        if (owner == null || arm == null || arm.IsDead) return;

        float atk = owner.Stats.Get("Attack")?.Value ?? 10f;
        Vector2 pos = arm.transform.position;
        float radiusSqr = Radius * Radius;

        foreach (var candidate in owner.GetTargets(SelectType.Enemy, SelectGroup.All))
        {
            // 1. Pastikan objek mengimplementasikan IDamageable dan masih hidup
            if (candidate is not IDamageable dmgTarget || dmgTarget.IsDead) continue;

            // 2. Ambil posisi lewat ITargetable (jika ada) atau Component
            Vector2 targetPos;
            if (candidate is ITargetable targetable)
            {
                if (!targetable.IsValid) continue;
                targetPos = targetable.Position;
            }
            else if (candidate is Component comp)
            {
                targetPos = comp.transform.position;
            }
            else
            {
                continue;
            }

            // 3. Cek radius & kirim Context_Damage dengan Target = dmgTarget (IDamageable)
            if ((pos - targetPos).sqrMagnitude <= radiusSqr)
            {
                owner.CalcDmg(new Context_Damage
                {
                    Attacker = owner,
                    Target = dmgTarget, // Bertipe IDamageable sesuai Context_Damage
                    ActionType = ActionType.Skill,
                    HitForm = HitForm.Area,
                    DamageType = DamageType.Direct,
                    Element = ability != null ? ability.Data.Element : owner.Element,
                    Source = ability?.Data.ID,
                    BaseDamage = atk * DamageMultiplier
                });
            }
        }

        arm.ForceDestroy();
    }
    private List<S_Obj_Armanent> CollectActiveArmaments(Ability sourceAbility)
    {
        var result = new List<S_Obj_Armanent>();
        if (sourceAbility?.Owner == null) return result;

        if (OnlyFromThisAbility)
        {
            result.AddRange(sourceAbility.Objs.GetAllActive<S_Obj_Armanent>());
        }
        else
        {
            foreach (var ab in sourceAbility.Owner.Abilities.GetAllAbilities())
            {
                if (ab?.Objs != null)
                    result.AddRange(ab.Objs.GetAllActive<S_Obj_Armanent>());
            }
        }

        return result;
    }
}

