using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SurvivalHUDController : MonoBehaviour
{
    [Header("Komponen UI Status")]
    [SerializeField] private Slider _hpSlider;
    [SerializeField] private Slider _radiationSlider;
    [SerializeField] private TextMeshProUGUI _hpText;
    [SerializeField] private TextMeshProUGUI _radiationText;
    [SerializeField] private TextMeshProUGUI[] _abilitySlotLabels;

    [Header("Referensi Pemain")]
    [SerializeField] private PlayerStatusController _playerStatus;

    private void Update()
    {
        if (_playerStatus == null || SamsaraCycleManager.Instance == null) return;

        var cycleData = SamsaraCycleManager.Instance.CurrentPlayerData;

        if (_hpSlider != null)
        {
            _hpSlider.maxValue = _playerStatus.MaxHP;
            _hpSlider.value = _playerStatus.CurrentHP;
        }
        if (_hpText != null)
        {
            _hpText.text = $"{Mathf.CeilToInt(_playerStatus.CurrentHP)} / {Mathf.CeilToInt(_playerStatus.MaxHP)}";
        }

        if (_radiationSlider != null)
        {
            _radiationSlider.maxValue = cycleData.MaxRadiation;
            _radiationSlider.value = _playerStatus.RadiationLevel;
        }
        if (_radiationText != null)
        {
            _radiationText.text = $"RAD: {Mathf.FloorToInt(_playerStatus.RadiationLevel)}%";
        }

        UpdateAbilitySlotsUI();
    }

    private void UpdateAbilitySlotsUI()
    {
        if (_abilitySlotLabels == null) return;
        var slots = SamsaraCycleManager.Instance.CurrentPlayerData.ActiveAbilitySlots;

        for (int i = 0; i < _abilitySlotLabels.Length; i++)
        {
            if (_abilitySlotLabels[i] == null) continue;

            if (i < slots.Count && slots[i] != null)
            {
                string status = slots[i].IsReady ? "READY" : "CD";
                _abilitySlotLabels[i].text = $"[{i + 1}] {slots[i].AbilityName} ({status})";
            }
            else
            {
                _abilitySlotLabels[i].text = $"[{i + 1}] -";
            }
        }
    }
}
