using TMPro;
using UnityEngine;

public class Q_UI_ObjectiveItem : MonoBehaviour
{
    public TextMeshProUGUI descriptionText;
    private Quest_Objective targetObjective;

    public void Setup(Quest_Objective objective)
    {
        targetObjective = objective;
        UpdateDisplay();
    }

    private void Update()
    {
        // Memperbarui teks secara berkala jika progres bertambah
        if (targetObjective != null)
        {
            UpdateDisplay();
        }
    }

    private void UpdateDisplay()
    {
        // Sesuaikan properti Description & TargetProgress dengan class Quest_Objective Anda
        string statusPrefix = targetObjective.State == ObjectiveState.Completed ? "<s>" : "";
        string statusSuffix = targetObjective.State == ObjectiveState.Completed ? "</s>" : "";

        descriptionText.text = $"{statusPrefix}- {targetObjective.ID} ({targetObjective.CurrentProgress}){statusSuffix}";
    }
}
