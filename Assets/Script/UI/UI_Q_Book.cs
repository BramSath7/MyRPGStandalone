using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Q_UI_Book : MonoBehaviour {
    public Button BtnExit;
    [Header("References")]
    public Transform parent;
    public Q_UI_Paper prefabPaper;
    //
    private Dictionary<string, Q_UI_Paper> spawnedPapers = new();
    private void Awake()
    {
        BtnExit = transform.Find("Btn_Exit").GetComponent<Button>();
        BtnExit.onClick.RemoveAllListeners();
        BtnExit.onClick.AddListener(() => { Game_UI.instance.Back(); });
    }
    private void Start() {
        // Bersihkan placeholder di editor
        foreach (Transform child in parent) {
            Destroy(child.gameObject);
        }
        // Berlangganan event dari Game_Quest
        if (Game_Quest.Instance != null) {
            Game_Quest.Instance.OnQuestStarted += AddQuestToUI;
            Game_Quest.Instance.OnQuestCompleted += UpdateQuestStatus;
            Game_Quest.Instance.OnQuestFailed += UpdateQuestStatus;
            // Sinkronisasi jika ada quest yang sudah aktif saat UI dibuka
            SyncAllQuests();
        }
    }

    private void OnDestroy()
    {
        if (Game_Quest.Instance != null)
        {
            Game_Quest.Instance.OnQuestStarted -= AddQuestToUI;
            Game_Quest.Instance.OnQuestCompleted -= UpdateQuestStatus;
            Game_Quest.Instance.OnQuestFailed -= UpdateQuestStatus;
        }
    }

    public void SyncAllQuests()
    {
        foreach (var q in Game_Quest.Instance.Quests)
        {
            if (q != null && q.State != ObjectiveState.Inactive)
            {
                AddQuestToUI(q);
            }
        }
    }

    private void AddQuestToUI(Quest quest)
    {
        if (spawnedPapers.ContainsKey(quest.ID))
        {
            spawnedPapers[quest.ID].RefreshUI();
            return;
        }

        Q_UI_Paper paper = Instantiate(prefabPaper, parent);
        paper.Setup(quest);
        spawnedPapers.Add(quest.ID, paper);
    }

    private void UpdateQuestStatus(Quest quest)
    {
        if (spawnedPapers.TryGetValue(quest.ID, out Q_UI_Paper paper))
        {
            paper.RefreshUI();
        }
    }
}
