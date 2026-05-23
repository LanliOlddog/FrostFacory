using UnityEngine;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SimpleAttackController : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private float attackDuration = 0.7f;
    [SerializeField] private float attackCooldown = 0.71f;
    [SerializeField] private float attackRange = 1.66f;
    [SerializeField] private float attackRadius = 0.67f;
    [SerializeField] private int attackDamage = 1;

    [Header("Bones")]
    [SerializeField] private Transform rightUpperArm;
    [SerializeField] private Transform rightLowerArm;
    [SerializeField] private Transform rightHand;
    [SerializeField] private Transform rightGrab;

    [Header("Pose")]
    [SerializeField] private Vector3 upperArmAttackEuler = new Vector3(-35f, 15f, -45f);
    [SerializeField] private Vector3 lowerArmAttackEuler = new Vector3(-15f, 0f, -75f);
    [SerializeField] private Vector3 handAttackEuler = new Vector3(0f, 0f, -20f);

    [Header("Crowbar")]
    [SerializeField] private GameObject crowbarPrefab;
    [SerializeField] private Vector3 crowbarLocalPosition = new Vector3(0.0575f, -0.1482f, -0.1467f);
    [SerializeField] private Vector3 crowbarLocalEuler = new Vector3(-47.663f, -118.461f, 212.963f);
    [SerializeField] private Vector3 crowbarLocalScale = new Vector3(2f, 2f, 2f);
    [SerializeField] private Vector3 crowbarUpperArmAttackEuler = new Vector3(90f, 90f, 60f);
    [SerializeField] private Vector3 crowbarLowerArmAttackEuler = new Vector3(20f, 20f, 30f);
    [SerializeField] private Vector3 crowbarHandAttackEuler = new Vector3(10f, 0f, -30f);
    [SerializeField] [Range(10f, 180f)] private float crowbarAttackAngle = 100f;

    [Header("Debug")]
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private bool requireHurtbox = true;

    private float attackTimer;
    private float cooldownTimer;
    private bool hasAppliedHit;
    private bool attackLocked;

    private Quaternion upperArmDefaultRotation;
    private Quaternion lowerArmDefaultRotation;
    private Quaternion handDefaultRotation;
    private GameObject equippedCrowbarInstance;
    private int attackCount;

    public bool IsCrowbarEquipped => equippedCrowbarInstance != null;
    public int AttackCount => attackCount;

    private void Awake()
    {
        if (rightUpperArm == null)
        {
            rightUpperArm = FindDeepChild(transform, "Right_UpperArm");
        }

        if (rightLowerArm == null)
        {
            rightLowerArm = FindDeepChild(transform, "Right_LowerArm");
        }

        if (rightHand == null)
        {
            rightHand = FindDeepChild(transform, "Right_Hand");
        }

        if (rightGrab == null)
        {
            rightGrab = FindDeepChild(transform, "Right_Grab");
        }

        CacheDefaultRotations();
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;

            if (!hasAppliedHit && GetAttackNormalizedTime() >= 0.35f)
            {
                hasAppliedHit = true;
                PerformHitCheck();
            }
        }

        if (attackTimer <= 0f)
        {
            attackTimer = 0f;
        }

        if (!attackLocked && cooldownTimer <= 0f && WasAttackPressedThisFrame())
        {
            StartAttack();
        }
    }

    private void LateUpdate()
    {
        if (rightUpperArm == null || rightLowerArm == null || rightHand == null)
        {
            return;
        }

        ApplyAttackPose();
    }

    private void StartAttack()
    {
        attackTimer = attackDuration;
        cooldownTimer = attackCooldown;
        hasAppliedHit = false;
        attackCount++;

        CacheDefaultRotations();
    }

    private void ApplyAttackPose()
    {
        if (attackTimer <= 0f)
        {
            rightUpperArm.localRotation = upperArmDefaultRotation;
            rightLowerArm.localRotation = lowerArmDefaultRotation;
            rightHand.localRotation = handDefaultRotation;
            return;
        }

        float normalizedTime = GetAttackNormalizedTime();
        float poseWeight = Mathf.Sin(normalizedTime * Mathf.PI);

        Vector3 activeUpperArmEuler = IsCrowbarEquipped ? crowbarUpperArmAttackEuler : upperArmAttackEuler;
        Vector3 activeLowerArmEuler = IsCrowbarEquipped ? crowbarLowerArmAttackEuler : lowerArmAttackEuler;
        Vector3 activeHandEuler = IsCrowbarEquipped ? crowbarHandAttackEuler : handAttackEuler;

        rightUpperArm.localRotation = upperArmDefaultRotation * Quaternion.Euler(activeUpperArmEuler * poseWeight);
        rightLowerArm.localRotation = lowerArmDefaultRotation * Quaternion.Euler(activeLowerArmEuler * poseWeight);
        rightHand.localRotation = handDefaultRotation * Quaternion.Euler(activeHandEuler * poseWeight);
    }

    private float GetAttackNormalizedTime()
    {
        if (attackDuration <= 0.001f)
        {
            return 1f;
        }

        return 1f - Mathf.Clamp01(attackTimer / attackDuration);
    }

    private void PerformHitCheck()
    {
        Vector3 origin = transform.position + Vector3.up * 1.1f;
        bool hasHitTarget = IsCrowbarEquipped
            ? PerformCrowbarSectorHitCheck(origin)
            : PerformDefaultHitCheck(origin);

        if (!hasHitTarget)
        {
            Debug.Log($"{name} attack missed.");
        }
    }

    private void CacheDefaultRotations()
    {
        if (rightUpperArm != null)
        {
            upperArmDefaultRotation = rightUpperArm.localRotation;
        }

        if (rightLowerArm != null)
        {
            lowerArmDefaultRotation = rightLowerArm.localRotation;
        }

        if (rightHand != null)
        {
            handDefaultRotation = rightHand.localRotation;
        }
    }

    private bool WasAttackPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            return true;
        }
#endif

        return Input.GetMouseButtonDown(0);
    }

    public void SetAttackLocked(bool locked)
    {
        attackLocked = locked;
    }

    public void EquipCrowbar()
    {
        Transform weaponParent = rightGrab != null ? rightGrab : rightHand;
        if (IsCrowbarEquipped || crowbarPrefab == null || weaponParent == null)
        {
            return;
        }

        equippedCrowbarInstance = Instantiate(crowbarPrefab, weaponParent);
        equippedCrowbarInstance.name = $"{crowbarPrefab.name}_Equipped";
        Transform crowbarTransform = equippedCrowbarInstance.transform;
        crowbarTransform.localPosition = crowbarLocalPosition;
        crowbarTransform.localRotation = Quaternion.Euler(crowbarLocalEuler);
        crowbarTransform.localScale = crowbarLocalScale;
    }

    public void UnequipCrowbar()
    {
        if (equippedCrowbarInstance != null)
        {
            Destroy(equippedCrowbarInstance);
            equippedCrowbarInstance = null;
        }
    }

    private bool PerformDefaultHitCheck(Vector3 origin)
    {
        Vector3 hitCenter = origin + transform.forward * attackRange;
        Collider[] hits = Physics.OverlapSphere(hitCenter, attackRadius, hitLayers, QueryTriggerInteraction.Collide);
        bool hasHitTarget = false;

        foreach (Collider hit in hits)
        {
            if (TryDamageCollider(hit, origin))
            {
                hasHitTarget = true;
            }
        }

        return hasHitTarget;
    }

    private bool PerformCrowbarSectorHitCheck(Vector3 origin)
    {
        Collider[] hits = Physics.OverlapSphere(origin, attackRange, hitLayers, QueryTriggerInteraction.Collide);
        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();
        bool hasHitTarget = false;
        Vector3 forwardOnPlane = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (forwardOnPlane.sqrMagnitude < 0.001f)
        {
            forwardOnPlane = transform.forward.normalized;
        }

        foreach (Collider hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                continue;
            }

            Vector3 closestPoint = hit.ClosestPoint(origin);
            Vector3 directionToTarget = closestPoint - origin;
            Vector3 planarDirection = Vector3.ProjectOnPlane(directionToTarget, Vector3.up);
            if (planarDirection.sqrMagnitude < 0.0001f)
            {
                planarDirection = directionToTarget;
            }

            float angleToTarget = Vector3.Angle(forwardOnPlane, planarDirection.normalized);
            if (angleToTarget > crowbarAttackAngle * 0.5f)
            {
                continue;
            }

            IDamageable damageable = ResolveDamageable(hit);
            if (damageable == null || damagedTargets.Contains(damageable))
            {
                continue;
            }

            damagedTargets.Add(damageable);
            hasHitTarget = true;
            damageable.ReceiveHit(attackDamage, closestPoint, transform.forward);
            Debug.Log($"{name} hit {hit.name} for {attackDamage} damage.", hit);
        }

        return hasHitTarget;
    }

    private bool TryDamageCollider(Collider hit, Vector3 origin)
    {
        if (hit.transform == transform || hit.transform.IsChildOf(transform))
        {
            return false;
        }

        IDamageable damageable = ResolveDamageable(hit);
        if (damageable == null)
        {
            return false;
        }

        damageable.ReceiveHit(attackDamage, hit.ClosestPoint(origin), transform.forward);
        Debug.Log($"{name} hit {hit.name} for {attackDamage} damage.", hit);
        return true;
    }

    private IDamageable ResolveDamageable(Collider hit)
    {
        Hurtbox hurtbox = hit.GetComponent<Hurtbox>() ?? hit.GetComponentInParent<Hurtbox>();
        if (hurtbox != null)
        {
            return hurtbox.DamageReceiver;
        }

        if (requireHurtbox)
        {
            return null;
        }

        MonoBehaviour[] components = hit.GetComponentsInParent<MonoBehaviour>();
        foreach (MonoBehaviour component in components)
        {
            if (component is IDamageable damageable)
            {
                return damageable;
            }
        }

        return null;
    }

    private Transform FindDeepChild(Transform parent, string childName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == childName)
            {
                return child;
            }

            Transform result = FindDeepChild(child, childName);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 origin = transform.position + Vector3.up * 1.1f;
        if (Application.isPlaying && IsCrowbarEquipped)
        {
            Gizmos.DrawWireSphere(origin, attackRange);

            Vector3 leftBoundary = Quaternion.AngleAxis(-crowbarAttackAngle * 0.5f, Vector3.up) * transform.forward;
            Vector3 rightBoundary = Quaternion.AngleAxis(crowbarAttackAngle * 0.5f, Vector3.up) * transform.forward;
            Gizmos.DrawLine(origin, origin + leftBoundary.normalized * attackRange);
            Gizmos.DrawLine(origin, origin + rightBoundary.normalized * attackRange);
            return;
        }

        Vector3 hitCenter = origin + transform.forward * attackRange;
        Gizmos.DrawWireSphere(hitCenter, attackRadius);
    }
}
