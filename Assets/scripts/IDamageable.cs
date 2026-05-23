using UnityEngine;

public interface IDamageable
{
    void ReceiveHit(int damage, Vector3 hitPoint, Vector3 hitDirection);
}
