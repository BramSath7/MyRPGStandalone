using TMPro;
using UnityEngine;

public class Q_UI_Paper : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI stageText;
    public Transform objectiveContainer;
    public Q_UI_ObjectiveItem objectivePrefab;

    private Quest targetQuest;

    public void Setup(Quest quest)
    {
        targetQuest = quest;

        // Dengarkan perubahan stage pada quest ini
        targetQuest.OnStageChanged += HandleStageChanged;

        RefreshUI();
    }

    private void OnDestroy()
    {
        if (targetQuest != null)
        {
            targetQuest.OnStageChanged -= HandleStageChanged;
        }
    }

    private void HandleStageChanged(Quest quest, Quest_Stage newStage)
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (targetQuest == null) return;

        titleText.text = targetQuest.Title;

        // Bersihkan list objective lama
        foreach (Transform child in objectiveContainer)
        {
            Destroy(child.gameObject);
        }

        // Cek status keseluruhan quest
        if (targetQuest.State == ObjectiveState.Completed)
        {
            stageText.text = "<color=green>[SELESAI]</color>";
            return;
        }
        if (targetQuest.State == ObjectiveState.Failed)
        {
            stageText.text = "<color=red>[GAGAL]</color>";
            return;
        }

        // Tampilkan Stage & Objectives yang sedang berjalan
        Quest_Stage currentStage = targetQuest.CurrentStage;
        if (currentStage != null)
        {
            stageText.text = currentStage.StageName;

            foreach (var obj in currentStage.Objectives)
            {
                if (obj == null) continue;

                // Jika mode Continue, sembunyikan objective yang belum aktif (Inactive)
                if (currentStage.Mode == ObjectiveMode.Continue && obj.State == ObjectiveState.Inactive)
                    continue;

                var item = Instantiate(objectivePrefab, objectiveContainer);
                item.Setup(obj);
            }
        }
    }
}
