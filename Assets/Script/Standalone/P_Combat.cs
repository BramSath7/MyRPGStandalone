
using UnityEngine;

public class PlayerCombatHandler : MonoBehaviour
{
    [SerializeField] private PlayerSurvivalStatus _status;

    private float _radResistPercent;
    private float _radResistTimer;

    private float _physReducePercent;
    private float _physReduceTimer;

    private void Update()
    {
        if (_radResistTimer > 0f)
        {
            _radResistTimer -= Time.deltaTime;
            if (_radResistTimer <= 0f) _radResistPercent = 0f;
        }

        if (_physReduceTimer > 0f)
        {
            _physReduceTimer -= Time.deltaTime;
            if (_physReduceTimer <= 0f) _physReducePercent = 0f;
        }
    }

    public void ActivateAdaptFlesh(float resistPercent, float duration)
    {
        _radResistPercent = Mathf.Clamp01(resistPercent);
        _radResistTimer = duration;
    }

    public void ActivateSkeletonArmor(float reducePercent, float duration)
    {
        _physReducePercent = Mathf.Clamp01(reducePercent);
        _physReduceTimer = duration;
    }

    public void HandleDamage(float rawPhysicalDamage, float rawRadiationAmount)
    {
        float finalDamage = rawPhysicalDamage * (1f - _physReducePercent);
        float finalRadiation = rawRadiationAmount * (1f - _radResistPercent);

        if (finalDamage > 0f) _status.ModifyHP(-finalDamage);
        if (finalRadiation > 0f) _status.AddRadiation(finalRadiation);
    }
}
