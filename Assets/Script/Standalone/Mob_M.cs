using System;
using System.Collections.Generic;
using UnityEngine;

public class AdaptiveMutationManager : MonoBehaviour
{
    public static AdaptiveMutationManager Instance { get; private set; }

    public event Action<S_Ability, MobSpecialization> OnNewMutationExtracted;

    private readonly Dictionary<MobSpecialization, List<Func<S_Ability>>> _specializedPools =
        new Dictionary<MobSpecialization, List<Func<S_Ability>>>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InitializeSpecializationPools();
    }

    private void InitializeSpecializationPools()
    {
        _specializedPools.Clear();

        _specializedPools[MobSpecialization.General] = new List<Func<S_Ability>>
        {
            () => new AdaptFleshAbility(),
            () => new SkeletonArmorAbility()
        };

        _specializedPools[MobSpecialization.ReptileBrute] = new List<Func<S_Ability>>
        {
            () => new SerratedBoneSlashAbility(),
            () => new ReptilianRegenAbility()
        };

        _specializedPools[MobSpecialization.AquaticLeech] = new List<Func<S_Ability>>
        {
            () => new ParasiticSiphonAbility(),
            () => new GammaPurgeAbility()
        };

        _specializedPools[MobSpecialization.SonicBat] = new List<Func<S_Ability>>
        {
            () => new SonicDashAbility(),
            () => new SonarScreechAbility()
        };

        _specializedPools[MobSpecialization.CrystalFlora] = new List<Func<S_Ability>>
        {
            () => new SporeCloudBurstAbility(),
            () => new CrystalCarapaceAbility()
        };
    }

    /// <summary>
    /// Mengekstrak ability acak sesuai spesialisasi mob yang dikalahkan pemain.
    /// </summary>
    public void ExtractMutationBySpecialization(GameObject player, MobSpecialization specialization)
    {
        if (SamsaraCycleManager.Instance == null) return;
        if (!_specializedPools.TryGetValue(specialization, out var pool) || pool.Count == 0) return;

        var playerData = SamsaraCycleManager.Instance.CurrentPlayerData;
        List<S_Ability> candidates = new List<S_Ability>();

        foreach (var factory in pool)
        {
            S_Ability candidate = factory.Invoke();
            bool alreadyUnlocked = playerData.UnlockedAbilities.Exists(a => a.AbilityId == candidate.AbilityId);
            if (!alreadyUnlocked)
            {
                candidates.Add(candidate);
            }
        }

        if (candidates.Count == 0) return;

        int randomIndex = UnityEngine.Random.Range(0, candidates.Count);
        S_Ability extracted = candidates[randomIndex];

        playerData.UnlockedAbilities.Add(extracted);
        if (playerData.ActiveAbilitySlots.Count < 4)
        {
            playerData.ActiveAbilitySlots.Add(extracted);
            if (player != null) extracted.OnEquip(player);
        }

        OnNewMutationExtracted?.Invoke(extracted, specialization);
    }
}
