using UnityEngine;

public class DebugMissionStatePanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CollectibleInventory collectibleInventory;
    [SerializeField] private BackpackContentsNode backpackContentsNode;
    [SerializeField] private PowerBoxInteractable powerBoxInteractable;
    [SerializeField] private TemporarySwitchInteractable temporarySwitchInteractable;

    [Header("Inventory Item Config")]
    [SerializeField] private string spareMainboardId = "temporary_mainboard";
    [SerializeField] private string spareMainboardDisplayName = "备用主板";
    [SerializeField] private string spareMainboardItemType = "QuestItem";
    [SerializeField] private string spareMainboardDetailTitle = "备用主板";
    [SerializeField] [TextArea(2, 6)] private string spareMainboardDetailText = "一块还能临时替换使用的备用主板，虽然规格不完全匹配，但足够应急。";

    [Header("Debug Toggles")]
    [SerializeField] private bool emergencyPowerActivated;
    [SerializeField] private bool hasSpareMainboard;
    [SerializeField] private bool temporarySwitchLeverInstalled;

    private bool lastEmergencyPowerActivated;
    private bool lastHasSpareMainboard;
    private bool lastTemporarySwitchLeverInstalled;
    private bool hasAppliedInitialState;

    private void Awake()
    {
        if (collectibleInventory == null)
        {
            collectibleInventory = CollectibleInventory.ActiveInstance ?? FindObjectOfType<CollectibleInventory>();
        }

        if (backpackContentsNode == null)
        {
            backpackContentsNode = BackpackContentsNode.ActiveInstance ?? FindObjectOfType<BackpackContentsNode>();
        }
    }

    private void Start()
    {
        ApplyAllStates();
        CacheCurrentStates();
        hasAppliedInitialState = true;
    }

    private void Update()
    {
        if (!hasAppliedInitialState)
        {
            return;
        }

        if (emergencyPowerActivated != lastEmergencyPowerActivated)
        {
            ApplyEmergencyPowerState();
            lastEmergencyPowerActivated = emergencyPowerActivated;
        }

        if (hasSpareMainboard != lastHasSpareMainboard)
        {
            ApplySpareMainboardState();
            lastHasSpareMainboard = hasSpareMainboard;
        }

        if (temporarySwitchLeverInstalled != lastTemporarySwitchLeverInstalled)
        {
            ApplyTemporarySwitchState();
            lastTemporarySwitchLeverInstalled = temporarySwitchLeverInstalled;
        }
    }

    private void ApplyAllStates()
    {
        ApplyEmergencyPowerState();
        ApplySpareMainboardState();
        ApplyTemporarySwitchState();
    }

    private void ApplyEmergencyPowerState()
    {
        if (powerBoxInteractable != null)
        {
            powerBoxInteractable.DebugSetActivated(emergencyPowerActivated);
        }
    }

    private void ApplySpareMainboardState()
    {
        if (collectibleInventory != null)
        {
            collectibleInventory.SetCollectibleCount(spareMainboardId, hasSpareMainboard ? 1 : 0);
        }

        if (backpackContentsNode == null)
        {
            return;
        }

        if (hasSpareMainboard)
        {
            backpackContentsNode.AddRuntimeItem(new BackpackItemConfig
            {
                id = spareMainboardId,
                displayName = spareMainboardDisplayName,
                itemType = spareMainboardItemType,
                detailTitle = string.IsNullOrWhiteSpace(spareMainboardDetailTitle) ? spareMainboardDisplayName : spareMainboardDetailTitle,
                contentText = spareMainboardDetailText
            });
            return;
        }

        backpackContentsNode.RemoveRuntimeItem(spareMainboardId);
    }

    private void ApplyTemporarySwitchState()
    {
        if (temporarySwitchInteractable != null)
        {
            temporarySwitchInteractable.DebugSetLeverInstalled(temporarySwitchLeverInstalled);
        }
    }

    private void CacheCurrentStates()
    {
        lastEmergencyPowerActivated = emergencyPowerActivated;
        lastHasSpareMainboard = hasSpareMainboard;
        lastTemporarySwitchLeverInstalled = temporarySwitchLeverInstalled;
    }
}
