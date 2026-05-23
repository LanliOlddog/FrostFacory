using UnityEngine;

public class FreezableWaterZone : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FreezableObject freezableObject;
    [SerializeField] private MeshCollider frozenMeshCollider;

    private void Awake()
    {
        if (freezableObject == null)
        {
            freezableObject = GetComponent<FreezableObject>();
        }

        if (frozenMeshCollider == null)
        {
            frozenMeshCollider = GetComponent<MeshCollider>();
        }

        if (frozenMeshCollider != null)
        {
            frozenMeshCollider.enabled = false;
        }
    }

    private void Update()
    {
        UpdateFrozenState();
    }

    private void UpdateFrozenState()
    {
        bool isFrozen = freezableObject != null && freezableObject.IsFrozen;

        if (frozenMeshCollider != null)
        {
            frozenMeshCollider.enabled = isFrozen;
        }
    }
}
