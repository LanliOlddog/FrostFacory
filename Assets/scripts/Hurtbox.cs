using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Hurtbox : MonoBehaviour
{
    [SerializeField] private MonoBehaviour damageReceiver;

    public IDamageable DamageReceiver
    {
        get
        {
            if (damageReceiver is IDamageable damageable)
            {
                return damageable;
            }

            return GetComponentInParent<IDamageable>();
        }
    }

    private void Reset()
    {
        if (damageReceiver == null)
        {
            Component parentDamageable = GetComponentInParent(typeof(IDamageable));
            if (parentDamageable is MonoBehaviour behaviour)
            {
                damageReceiver = behaviour;
            }
        }
    }
}
