using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class WorkerSlotModule : FacilityModule
{
    public int maxWorkers = 2;
    public List<string> assignedWorkerIDs = new List<string>();
    public bool HasEmptySlot => assignedWorkerIDs.Count < maxWorkers;
    public bool TryAssignWorker(string workerID)
    {
        if (!HasEmptySlot || assignedWorkerIDs.Contains(workerID)) return false;
        assignedWorkerIDs.Add(workerID);
        return true;
    }

    public void RemoveWorker(string workerID)
    {
        assignedWorkerIDs.Remove(workerID);
    }

    public override void OnRemoved()
    {
        assignedWorkerIDs.Clear();
    }
}
[System.Serializable]
public class SocializeModule : FacilityModule
{
    private WorkerSlotModule workerSlots;
    public float staminaRecoveryPerSecond = 5f;
    public float moodRecoveryPerSecond = 2f;

    public override void Initialize(FacilityObject facility)
    {
        base.Initialize(facility);
        workerSlots = owner.GetModule<WorkerSlotModule>();
    }

    public override void OnTick(float deltaTime)
    {
        if (workerSlots == null || workerSlots.assignedWorkerIDs.Count == 0) return;

        // Kirim sinyal pemulihan stamina untuk setiap worker yang sedang bersosialisasi
        foreach (string workerID in workerSlots.assignedWorkerIDs)
        {
            // Bisa dihubungkan ke WorkerManager atau Facility_Notify
            // Contoh: Worker_Notify.RecoverStats(workerID, staminaRecoveryPerSecond * deltaTime, moodRecoveryPerSecond * deltaTime);
        }
    }
}