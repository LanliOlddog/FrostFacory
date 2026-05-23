using StarterAssets;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TeleportOnTopContact : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Collider triggerCollider;
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private ThirdPersonController playerController;

    [Header("Detection")]
    [SerializeField] private float topContactTolerance = 0.2f;
    [SerializeField] private float teleportCooldown = 1f;

    [Header("Debug")]
    [SerializeField] private string teleportMessage = "玩家踩到了危险区域，已传送回安全位置。";

    private float cooldownTimer;

    private void Awake()
    {
        if (triggerCollider == null)
        {
            triggerCollider = GetComponent<Collider>();
        }

        if (playerController == null)
        {
            playerController = FindObjectOfType<ThirdPersonController>();
        }

        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }

        TryTeleportPlayer();
    }

    private void TryTeleportPlayer()
    {
        if (cooldownTimer > 0f || triggerCollider == null)
        {
            return;
        }

        if (playerController == null)
        {
            return;
        }

        CharacterController characterController = playerController.GetComponent<CharacterController>();
        if (characterController == null)
        {
            return;
        }

        Bounds playerBounds = characterController.bounds;
        Bounds triggerBounds = triggerCollider.bounds;

        if (!playerBounds.Intersects(triggerBounds))
        {
            return;
        }

        Debug.Log("TeleportOnTopContact overlapped by player.", this);

        bool isTouchingFromAbove = playerBounds.center.y >= triggerBounds.center.y - topContactTolerance;
        if (!isTouchingFromAbove)
        {
            Debug.Log(
                $"TeleportOnTopContact ignored. Player center y: {playerBounds.center.y:0.00}, Trigger center y: {triggerBounds.center.y:0.00}",
                this);
            return;
        }

        if (respawnPoint == null)
        {
            Debug.LogWarning("TeleportOnTopContact is missing a respawn point.", this);
            return;
        }

        Transform playerTransform = playerController.transform;

        characterController.enabled = false;

        playerTransform.position = respawnPoint.position;
        playerTransform.rotation = respawnPoint.rotation;

        characterController.enabled = true;

        cooldownTimer = teleportCooldown;

        if (!string.IsNullOrWhiteSpace(teleportMessage))
        {
            InteractionMessageController messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
            if (messageController != null)
            {
                messageController.ShowMessage(teleportMessage, 1.8f, false);
            }
            else
            {
                Debug.Log(teleportMessage, this);
            }
        }
    }
}
