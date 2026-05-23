using UnityEngine;

public class Ladder : MonoBehaviour
{
    [Header("Points")]
    [SerializeField] private Transform bottomPoint;
    [SerializeField] private Transform topPoint;

    [Header("Prompt")]
    [SerializeField] private Transform bottomPromptAnchor;
    [SerializeField] private Transform topPromptAnchor;
    [SerializeField] private Vector3 bottomPromptOffset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private Vector3 topPromptOffset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private string climbUpPromptText = "Climb Up";
    [SerializeField] private string climbDownPromptText = "Climb Down";
    [SerializeField] private string exitPromptText = "Stop Climbing";

    private Collider cachedCollider;

    public string GetPromptText(KeyCode interactKey, bool isClimbing, Vector3 playerPosition)
    {
        string actionText;

        if (isClimbing)
        {
            actionText = exitPromptText;
        }
        else
        {
            actionText = IsPlayerNearTop(playerPosition) ? climbDownPromptText : climbUpPromptText;
        }

        return $"Press [{interactKey}] to {actionText}";
    }

    public Vector3 GetPromptWorldPosition(Vector3 playerPosition)
    {
        bool nearTop = IsPlayerNearTop(playerPosition);
        Transform promptAnchor = nearTop ? topPromptAnchor : bottomPromptAnchor;
        Vector3 promptOffset = nearTop ? topPromptOffset : bottomPromptOffset;

        if (promptAnchor != null)
        {
            return promptAnchor.position;
        }

        return (nearTop ? GetTopPoint() : GetBottomPoint()) + promptOffset;
    }

    public Vector3 GetBottomPoint()
    {
        if (bottomPoint != null)
        {
            return bottomPoint.position;
        }

        Bounds bounds = GetBounds();
        return new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    public Vector3 GetTopPoint()
    {
        if (topPoint != null)
        {
            return topPoint.position;
        }

        Bounds bounds = GetBounds();
        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }

    public Vector3 GetAlignedPosition(Vector3 currentPosition)
    {
        Vector3 bottom = GetBottomPoint();
        Vector3 top = GetTopPoint();
        Vector3 climbVector = top - bottom;

        if (climbVector.sqrMagnitude <= 0.001f)
        {
            return currentPosition;
        }

        Vector3 climbDirection = climbVector.normalized;
        float ladderLength = climbVector.magnitude;
        float distanceAlongLadder = Mathf.Clamp(Vector3.Dot(currentPosition - bottom, climbDirection), 0f, ladderLength);

        return bottom + climbDirection * distanceAlongLadder;
    }

    public Vector3 GetMountPosition(Vector3 playerPosition, float enterOffset)
    {
        Vector3 bottom = GetBottomPoint();
        Vector3 top = GetTopPoint();
        Vector3 climbVector = top - bottom;

        if (climbVector.sqrMagnitude <= 0.001f)
        {
            return playerPosition;
        }

        Vector3 climbDirection = climbVector.normalized;
        float ladderLength = climbVector.magnitude;
        float mountDistance = IsPlayerNearTop(playerPosition)
            ? Mathf.Max(0f, ladderLength - enterOffset)
            : Mathf.Min(ladderLength, enterOffset);

        return bottom + climbDirection * mountDistance;
    }

    public Vector3 GetClimbDelta(Vector3 currentPosition, float inputAmount, float climbSpeed, float deltaTime)
    {
        Vector3 bottom = GetBottomPoint();
        Vector3 top = GetTopPoint();
        Vector3 climbVector = top - bottom;

        if (climbVector.sqrMagnitude <= 0.001f)
        {
            return Vector3.zero;
        }

        Vector3 climbDirection = climbVector.normalized;
        float ladderLength = climbVector.magnitude;
        float distanceAlongLadder = Mathf.Clamp(Vector3.Dot(currentPosition - bottom, climbDirection), 0f, ladderLength);
        float nextDistance = Mathf.Clamp(distanceAlongLadder + inputAmount * climbSpeed * deltaTime, 0f, ladderLength);
        Vector3 targetPosition = bottom + climbDirection * nextDistance;

        return targetPosition - currentPosition;
    }

    public bool IsAtTop(Vector3 currentPosition, float threshold = 0.05f)
    {
        return Vector3.Distance(currentPosition, GetTopPoint()) <= threshold;
    }

    public bool IsAtBottom(Vector3 currentPosition, float threshold = 0.05f)
    {
        return Vector3.Distance(currentPosition, GetBottomPoint()) <= threshold;
    }

    public Quaternion GetClimbRotation()
    {
        Vector3 facingDirection = -transform.forward;
        facingDirection.y = 0f;

        if (facingDirection.sqrMagnitude <= 0.001f)
        {
            facingDirection = Vector3.forward;
        }

        return Quaternion.LookRotation(facingDirection.normalized);
    }

    public bool IsPlayerNearTop(Vector3 playerPosition)
    {
        Vector3 flattenedPlayer = new Vector3(playerPosition.x, 0f, playerPosition.z);
        Vector3 flattenedTop = new Vector3(GetTopPoint().x, 0f, GetTopPoint().z);
        Vector3 flattenedBottom = new Vector3(GetBottomPoint().x, 0f, GetBottomPoint().z);

        float topDistance = Vector3.Distance(flattenedPlayer, flattenedTop);
        float bottomDistance = Vector3.Distance(flattenedPlayer, flattenedBottom);

        return topDistance < bottomDistance;
    }

    private Bounds GetBounds()
    {
        if (cachedCollider == null)
        {
            cachedCollider = GetComponent<Collider>();
        }

        if (cachedCollider != null)
        {
            return cachedCollider.bounds;
        }

        return new Bounds(transform.position, Vector3.one);
    }
}
