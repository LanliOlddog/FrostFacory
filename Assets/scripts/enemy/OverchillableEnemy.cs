using UnityEngine;

[RequireComponent(typeof(Collider))]
public class OverchillableEnemy : MonoBehaviour
{
    [Header("Prompt")]
    [SerializeField] private string promptText = "过度失温";
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.8f, 0f);

    [Header("Highlight")]
    [SerializeField] private Renderer[] highlightRenderers;
    [SerializeField] private Color highlightEmissionColor = new Color(0.85f, 0.95f, 1.1f, 1f);
    [SerializeField] private float highlightIntensity = 1.8f;

    [Header("Shatter")]
    [SerializeField] private GameObject shatteredPrefab;
    [SerializeField] private float shatterForce = 8f;
    [SerializeField] private float shatterRadius = 2.5f;
    [SerializeField] private float shatteredLifetime = 3f;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Collider cachedCollider;
    private MaterialPropertyBlock propertyBlock;
    private bool isHighlighted;
    private bool isOverchilled;

    public bool IsOverchilled => isOverchilled;

    private void Awake()
    {
        cachedCollider = GetComponent<Collider>();
        propertyBlock = new MaterialPropertyBlock();

        if (highlightRenderers == null || highlightRenderers.Length == 0)
        {
            highlightRenderers = GetComponentsInChildren<Renderer>(true);
        }

        SetHighlighted(false);
    }

    public string GetPromptText()
    {
        return promptText;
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
        if (isOverchilled)
        {
            highlighted = false;
        }

        if (isHighlighted == highlighted)
        {
            return;
        }

        isHighlighted = highlighted;
        ApplyHighlight();
    }

    public void ApplyOverchill()
    {
        if (isOverchilled)
        {
            return;
        }

        isOverchilled = true;
        isHighlighted = false;
        ApplyHighlight();

        SimpleEnemyAI enemyAI = GetComponent<SimpleEnemyAI>();
        if (enemyAI != null)
        {
            enemyAI.enabled = false;
        }

        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        if (shatteredPrefab != null)
        {
            GameObject shatteredInstance = Instantiate(shatteredPrefab, transform.position, transform.rotation);
            Rigidbody[] rigidbodies = shatteredInstance.GetComponentsInChildren<Rigidbody>();
            for (int i = 0; i < rigidbodies.Length; i++)
            {
                rigidbodies[i].AddExplosionForce(shatterForce, transform.position, shatterRadius, 0.15f, ForceMode.Impulse);
            }

            Destroy(shatteredInstance, shatteredLifetime);
        }

        gameObject.SetActive(false);
    }

    private void ApplyHighlight()
    {
        if (highlightRenderers == null)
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

            propertyBlock.Clear();
            propertyBlock.SetColor(EmissionColorId, isHighlighted ? highlightEmissionColor * highlightIntensity : Color.black);
            rendererComponent.SetPropertyBlock(propertyBlock);
        }
    }
}
