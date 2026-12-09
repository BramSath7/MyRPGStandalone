using TMPro;
using UnityEngine;

public class TextStat : MonoBehaviour
{
    public TextMeshProUGUI Label;
    public TextMeshProUGUI Value;

    public void SetData(string statName, GameStat stat)
    {
        Label.text = statName;
        UpdateValue(stat);
    }

    public void UpdateValue(GameStat stat)
    {
        // Cek apakah stat ini adalah GamePoint (misal: Health / Mana)
        if (stat is GamePoint point)
        {
            // Sesuaikan properti 'Current' dan 'Value' dengan nama variabel di GamePoint Anda
            Value.text = $"{point.Current:0}/{point.Value:0}";
        }
        else
        {
            Value.text = stat.Value.ToString("0.##");
        }
    }
}
