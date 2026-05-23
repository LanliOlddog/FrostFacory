using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FreezableObject : MonoBehaviour, IDamageable
{
    public static int BrokenFrozenObjectCount { get; private set; }

    [Header("Prompt")]
    [SerializeField] private string concentrationPromptText = "急速降温";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Visuals")]
    [SerializeField] private GameObject normalVisual;
    [SerializeField] private GameObject frozenVisual;
    [SerializeField] private Renderer[] highlightRenderers;
    [SerializeField] private Color highlightEmissionColor = new Color(0.15f, 0.8f, 1.2f, 1f);
    [SerializeField] private float highlightIntensity = 1.6f;
    [SerializeField] private Color frozenTintColor = new Color(0.65f, 0.9f, 1f, 1f);
    [SerializeField] private float frozenEmissionIntensity = 0.45f;
    [SerializeField] [Range(0.05f, 1f)] private float frozenAlpha = 0.45f;
    [SerializeField] [Range(0f, 1f)] private float frozenSmoothness = 0.92f;

    [Header("Shatter")]
    [SerializeField] private GameObject shatteredPrefab;
    [SerializeField] private float shatterForce = 7f;
    [SerializeField] private float shatterRadius = 2f;
    [SerializeField] private float shatteredLifetime = 3f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
    private static readonly int BlendId = Shader.PropertyToID("_Blend");
    private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
    private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
    private static readonly int SrcBlendAlphaId = Shader.PropertyToID("_SrcBlendAlpha");
    private static readonly int DstBlendAlphaId = Shader.PropertyToID("_DstBlendAlpha");
    private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

    private Collider cachedCollider;
    private MaterialPropertyBlock propertyBlock;
    private Material[][] originalMaterials;
    private Material[][] frozenMaterials;
    private bool isHighlighted;
    private bool isFrozen;
    private bool isBroken;

    public bool IsFrozen => isFrozen;
    public bool IsBroken => isBroken;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        propertyBlock = new MaterialPropertyBlock();

        if ((highlightRenderers == null || highlightRenderers.Length == 0) && normalVisual != null)
        {
            highlightRenderers = normalVisual.GetComponentsInChildren<Renderer>(true);
        }

        if (highlightRenderers == null || highlightRenderers.Length == 0)
        {
            highlightRenderers = GetComponentsInChildren<Renderer>(true);
        }

        CacheMaterialSets();

        RefreshVisualState();
        ApplyHighlight(false);
    }

    public string GetConcentrationPromptText()
    {
        return concentrationPromptText;
    }

    public Vector3 GetPromptWorldPosition()
    {
        if (promptAnchor != null)
        {
            return promptAnchor.position;
        }

        if (cachedCollider == null)
        {
            cachedCollider = GetComponent<Collider>();
        }

        Bounds bounds = cachedCollider.bounds;
        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) + promptOffset;
    }

    public void SetHighlighted(bool highlighted)
    {
        if (isBroken)
        {
            highlighted = false;
        }

        if (isHighlighted == highlighted)
        {
            return;
        }

        isHighlighted = highlighted;
        ApplyHighlight(isHighlighted);
    }

    public void ApplyFreeze()
    {
        if (isBroken || isFrozen)
        {
            return;
        }

        isFrozen = true;
        RefreshVisualState();
        ApplyHighlight(false);
        Debug.Log($"{name} is now frozen.", this);
    }

    public void ReceiveHit(int damage, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (!isFrozen || isBroken)
        {
            return;
        }

        BreakFrozenObject(hitPoint, hitDirection);
    }

    private void RefreshVisualState()
    {
        if (normalVisual != null)
        {
            bool shouldShowNormalVisual = !isBroken && (!isFrozen || frozenVisual == null);
            normalVisual.SetActive(shouldShowNormalVisual);
        }

        if (frozenVisual != null)
        {
            frozenVisual.SetActive(isFrozen && !isBroken);
        }

        if (frozenVisual == null)
        {
            ApplyFrozenMaterials(isFrozen && !isBroken);
        }
    }

    private void ApplyHighlight(bool highlighted)
    {
        if (highlightRenderers == null)
        {
            return;
        }

        foreach (Renderer rendererComponent in highlightRenderers)
        {
            if (rendererComponent == null)
            {
                continue;
            }

            propertyBlock.Clear();

            if (isFrozen && frozenVisual == null)
            {
                propertyBlock.SetColor(BaseColorId, frozenTintColor);
                propertyBlock.SetColor(ColorId, frozenTintColor);
            }

            Color emissionColor = Color.black;
            if (highlighted)
            {
                emissionColor = highlightEmissionColor * highlightIntensity;
            }
            else if (isFrozen)
            {
                emissionColor = frozenTintColor * frozenEmissionIntensity;
            }

            propertyBlock.SetColor(EmissionColorId, emissionColor);
            rendererComponent.SetPropertyBlock(propertyBlock);
        }
    }

    private void BreakFrozenObject(Vector3 hitPoint, Vector3 hitDirection)
    {
        isBroken = true;
        BrokenFrozenObjectCount++;
        isHighlighted = false;
        ApplyHighlight(false);
        RefreshVisualState();

        if (cachedCollider != null)
        {
            cachedCollider.enabled = false;
        }

        if (shatteredPrefab != null)
        {
            GameObject shatteredInstance = Instantiate(shatteredPrefab, transform.position, transform.rotation);
            ApplyShatterForce(shatteredInstance, hitPoint, hitDirection);
            Destroy(shatteredInstance, shatteredLifetime);
        }

        gameObject.SetActive(false);
    }

    private void ApplyShatterForce(GameObject shatteredInstance, Vector3 hitPoint, Vector3 hitDirection)
    {
        Rigidbody[] rigidbodies = shatteredInstance.GetComponentsInChildren<Rigidbody>();
        Vector3 explosionOrigin = hitPoint - hitDirection.normalized * 0.35f;

        foreach (Rigidbody body in rigidbodies)
        {
            body.AddExplosionForce(shatterForce, explosionOrigin, shatterRadius, 0.15f, ForceMode.Impulse);
        }
    }

    private void CacheMaterialSets()
    {
        originalMaterials = new Material[highlightRenderers.Length][];
        frozenMaterials = new Material[highlightRenderers.Length][];

        for (int i = 0; i < highlightRenderers.Length; i++)
        {
            Renderer rendererComponent = highlightRenderers[i];
            if (rendererComponent == null)
            {
                continue;
            }

            Material[] sharedMaterials = rendererComponent.sharedMaterials;
            originalMaterials[i] = sharedMaterials;
            frozenMaterials[i] = CreateFrozenMaterialCopies(sharedMaterials);
        }
    }

    private Material[] CreateFrozenMaterialCopies(Material[] sourceMaterials)
    {
        if (sourceMaterials == null)
        {
            return null;
        }

        Material[] copies = new Material[sourceMaterials.Length];
        for (int i = 0; i < sourceMaterials.Length; i++)
        {
            Material sourceMaterial = sourceMaterials[i];
            if (sourceMaterial == null)
            {
                continue;
            }

            Material frozenMaterial = new Material(sourceMaterial)
            {
                name = $"{sourceMaterial.name}_FrozenRuntime"
            };

            ApplyFrozenMaterialSettings(frozenMaterial);
            copies[i] = frozenMaterial;
        }

        return copies;
    }

    private void ApplyFrozenMaterialSettings(Material material)
    {
        Color frozenColor = new Color(frozenTintColor.r, frozenTintColor.g, frozenTintColor.b, frozenAlpha);

        if (material.HasProperty(BaseColorId))
        {
            material.SetColor(BaseColorId, frozenColor);
        }

        if (material.HasProperty(ColorId))
        {
            material.SetColor(ColorId, frozenColor);
        }

        if (material.HasProperty(SmoothnessId))
        {
            material.SetFloat(SmoothnessId, frozenSmoothness);
        }

        if (material.HasProperty(EmissionColorId))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor(EmissionColorId, frozenTintColor * frozenEmissionIntensity);
        }

        if (material.HasProperty(SurfaceId))
        {
            material.SetFloat(SurfaceId, 1f);
        }

        if (material.HasProperty(BlendId))
        {
            material.SetFloat(BlendId, 0f);
        }

        if (material.HasProperty(SrcBlendId))
        {
            material.SetFloat(SrcBlendId, (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        }

        if (material.HasProperty(DstBlendId))
        {
            material.SetFloat(DstBlendId, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        }

        if (material.HasProperty(SrcBlendAlphaId))
        {
            material.SetFloat(SrcBlendAlphaId, (float)UnityEngine.Rendering.BlendMode.One);
        }

        if (material.HasProperty(DstBlendAlphaId))
        {
            material.SetFloat(DstBlendAlphaId, (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        }

        if (material.HasProperty(ZWriteId))
        {
            material.SetFloat(ZWriteId, 0f);
        }

        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
    }

    private void ApplyFrozenMaterials(bool useFrozenMaterials)
    {
        if (highlightRenderers == null || originalMaterials == null || frozenMaterials == null)
        {
            return;
        }

        for (int i = 0; i < highlightRenderers.Length; i++)
        {
            Renderer rendererComponent = highlightRenderers[i];
            if (rendererComponent == null)
            {
                continue;
            }

            Material[] targetMaterials = useFrozenMaterials ? frozenMaterials[i] : originalMaterials[i];
            if (targetMaterials != null)
            {
                rendererComponent.materials = targetMaterials;
            }
        }
    }
}
