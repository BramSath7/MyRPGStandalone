
using UnityEngine;

public class PlayerSurvivalStatus : MonoBehaviour
{
    public float CurrentHP { get; private set; }
    public float MaxHP { get; private set; }
    public float RadiationLevel { get; private set; }

    private void Start()
    {
        SyncFromCycleData();
    }

    public void SyncFromCycleData()
    {
        var data = SamsaraCycleManager.Instance.CurrentPlayerData;
        MaxHP = data.MaxHP;
        CurrentHP = data.CurrentHP;
        RadiationLevel = data.RadiationLevel;
    }

    public void ModifyHP(float amount)
    {
        CurrentHP = Mathf.Clamp(CurrentHP + amount, 0f, MaxHP);
        SamsaraCycleManager.Instance.CurrentPlayerData.CurrentHP = CurrentHP;

        if (CurrentHP <= 0f)
        {
            SamsaraCycleManager.Instance.TriggerPlayerDeath(transform.position);
        }
    }

    public void AddRadiation(float amount)
    {
        var data = SamsaraCycleManager.Instance.CurrentPlayerData;
        RadiationLevel = Mathf.Clamp(RadiationLevel + amount, 0f, data.MaxRadiation);
        data.RadiationLevel = RadiationLevel;

        if (RadiationLevel >= data.MaxRadiation)
        {
            ModifyHP(-5f * Time.deltaTime); // Over-radiation menguras HP
        }
    }
}

