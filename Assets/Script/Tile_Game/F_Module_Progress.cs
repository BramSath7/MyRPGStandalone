using System;
using UnityEngine;
[System.Serializable]
public class ProgressModule : FacilityModule
{
    public float currentProgress = 0f;
    public float targetDuration = 2f;
    public bool isWorking = false;

    public float NormalizedProgress => targetDuration > 0f ? (currentProgress / targetDuration) : 0f;

    public bool Advance(float deltaTime, float speedMultiplier = 1f)
    {
        if (!isWorking) return false;

        currentProgress += deltaTime * speedMultiplier;
        if (currentProgress >= targetDuration)
        {
            ResetProgress();
            return true;
        }
        return false;
    }

    public void ResetProgress()
    {
        currentProgress = 0f;
        isWorking = false;
    }
}
[Serializable]
public class MixerModule : FacilityModule {
    private StoreModule store;
    private ProgressModule progress;

    public FacilityBlueprint activeBlueprint;
    public float craftDuration = 3f;
    private bool waitingOutput = false;

    public override void Initialize(FacilityObject facility) {
        base.Initialize(facility);
        ResolveModules();
        if (progress != null)
            progress.targetDuration = activeBlueprint != null ? activeBlueprint.craftDuration : craftDuration;
    }

    public void SetBlueprint(FacilityBlueprint blueprint) {
        activeBlueprint = blueprint;
        waitingOutput = false;
        craftDuration = blueprint != null ? blueprint.craftDuration : 0f;

        ResolveModules();
        if (progress != null) {
            progress.targetDuration = craftDuration;
            progress.isWorking = false;
            progress.ResetProgress();
        }
    }

    public override void OnTick(float deltaTime)
    {
        ResolveModules();
        if (store == null || progress == null || activeBlueprint == null) return;

        // 1. Jika hasil siklus sebelumnya tertahan karena output penuh, coba masukkan lagi
        if (waitingOutput)
        {
            if (TryDeliverOutputs())
            {
                waitingOutput = false;
                owner?.Indicator?.SetActive(IndicatorType.StorageFull, false);
            }
            else
            {
                owner?.Indicator?.SetActive(IndicatorType.StorageFull, true);
            }
            return;
        }

        // 2. Jika belum bekerja, cek semua input pada activeBlueprint
        if (!progress.isWorking)
        {
            if (!HasAllInputs())
            {
                owner?.Indicator?.SetActive(IndicatorType.NoInput, true);
                return;
            }

            owner?.Indicator?.SetActive(IndicatorType.NoInput, false);
            ConsumeAllInputs();
            progress.isWorking = true;
            return;
        }

        // 3. Jika sedang bekerja, majukan progress
        if (progress.Advance(deltaTime))
        {
            if (TryDeliverOutputs())
            {
                owner?.Indicator?.SetActive(IndicatorType.StorageFull, false);
            }
            else
            {
                waitingOutput = true;
                owner?.Indicator?.SetActive(IndicatorType.StorageFull, true);
            }
        }
    }

    private void ResolveModules()
    {
        if (owner == null) return;
        if (store == null) store = owner.GetModule<StoreModule>();
        if (progress == null) progress = owner.GetModule<ProgressModule>();
    }

    private bool HasAllInputs()
    {
        for (int i = 0; i < activeBlueprint.inputs.Count; i++)
        {
            ItemStack req = activeBlueprint.inputs[i];
            if (!store.HasItems(req.itemID, req.amount))
                return false;
        }
        return true;
    }

    private void ConsumeAllInputs()
    {
        for (int i = 0; i < activeBlueprint.inputs.Count; i++)
        {
            ItemStack req = activeBlueprint.inputs[i];
            store.TryConsumeInput(req.itemID, req.amount);
        }
    }

    private bool TryDeliverOutputs()
    {
        for (int i = 0; i < activeBlueprint.outputs.Count; i++)
        {
            ItemStack res = activeBlueprint.outputs[i];
            if (!store.TryAddOutput(res.itemID, res.amount))
                return false;
        }
        return true;
    }
}
