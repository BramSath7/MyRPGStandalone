using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UI_Stats : MonoBehaviour {
    public static UI_Stats Instance;
    public TextMeshProUGUI title;
    public TextMeshProUGUI desc;
    public List<TextStat> stats = new();
    public void Awake() {
        Instance = this;
        title = transform.Find("Title").GetComponent<TextMeshProUGUI>();
        desc = transform.Find("Desc").GetComponent<TextMeshProUGUI>();
        var stat = transform.Find("ListStat");
        stats.Clear();
        foreach (Transform child in stat) {
            if (child.TryGetComponent(out TextStat textStat)) {
                stats.Add(textStat);
            }
        }
        gameObject.SetActive(false);
    }
    private Unit data;
    public void Toggle(Unit unit) {
        if (gameObject.activeInHierarchy && data == unit) {
            gameObject.SetActive(false);
            return;
        }
        data = unit;
        if (!gameObject.activeInHierarchy) {
            gameObject.SetActive(true); 
        }
        else {
            RefreshSnapshot();
        }
    }
    private void OnEnable()
    {
        RefreshSnapshot();
    }
    private void OnDisable() {
        // Opsional: Kosongkan data agar tidak menyimpan referensi unit lama di memori
        // Hapus baris di bawah ini jika Anda ingin panel tetap mengingat unit terakhir saat dibuka lagi
        data = null;
    }

    private void RefreshSnapshot() {
        if (data == null || data.Stats == null) {
            ClearUI();
            return;
        }

        int i = 0;
        foreach (var s in data.Stats.Stats)
        {
            if (i >= stats.Count) break;

            stats[i].Label.text = s.Key;

            if (s.Value is GamePoint point)
            {
                stats[i].Value.text = $"{point.Current:0}/{point.Value:0}";
            }
            else
            {
                stats[i].Value.text = s.Value.Value.ToString("0.##");
            }

            stats[i].Label.transform.parent.gameObject.SetActive(true);
            i++;
        }

        // Sembunyikan slot sisa
        for (; i < stats.Count; i++)
        {
            stats[i].Label.transform.parent.gameObject.SetActive(false);
        }
    }

    private void ClearUI()
    {
        for (int i = 0; i < stats.Count; i++)
        {
            stats[i].Label.transform.parent.gameObject.SetActive(false);
        }
    }
}
