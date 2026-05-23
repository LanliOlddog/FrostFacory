using StarterAssets;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BZoneOverchillTutorialTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerOverchillAbilityController overchillAbilityController;
    [SerializeField] private ThirdPersonController playerController;

    [Header("Tutorial")]
    [SerializeField] [TextArea(2, 4)] private string unlockMessage = "能力已解锁：过度失温。聚焦状态下瞄准敌人，按住鼠标左键持续施加极寒，目标会逐渐失温崩解。";
    [SerializeField] private float messageDuration = 3.2f;
    [SerializeField] private bool triggerOnlyOnce = true;

    private bool hasTriggered;

    private void Awake()
    {
        Collider triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;

        if (overchillAbilityController == null)
        {
            overchillAbilityController = FindObjectOfType<PlayerOverchillAbilityController>();
        }

        if (playerController == null)
        {
            playerController = FindObjectOfType<ThirdPersonController>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && triggerOnlyOnce)
        {
            return;
        }

        ThirdPersonController targetPlayer = other.GetComponentInParent<ThirdPersonController>();
        if (targetPlayer == null || (playerController != null && targetPlayer != playerController))
        {
            return;
        }

        if (overchillAbilityController != null)
        {
            overchillAbilityController.UnlockOverchill();
        }

        InteractionMessageController messageController = InteractionMessageController.ActiveInstance ?? FindObjectOfType<InteractionMessageController>();
        if (messageController != null)
        {
            messageController.ShowMessage(unlockMessage, messageDuration, false);
        }
        else
        {
            Debug.Log(unlockMessage, this);
        }

        hasTriggered = true;
        if (triggerOnlyOnce)
        {
            gameObject.SetActive(false);
        }
    }
}
