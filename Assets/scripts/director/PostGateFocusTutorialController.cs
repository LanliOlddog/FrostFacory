using UnityEngine;

public class PostGateFocusTutorialController : MonoBehaviour
{
    private enum TutorialStep
    {
        WaitingForGateCutscene,
        ConcentratePrompt,
        FindCurseTarget,
        AwaitFirstFreeze,
        FrozenCurseHint,
        Completed
    }

    [Header("References")]
    [SerializeField] private GateStartupCutsceneDirector gateStartupCutsceneDirector;
    [SerializeField] private PlayerConcentrationController concentrationController;
    [SerializeField] private PlayerFrostAbilityController frostAbilityController;

    [Header("Timing")]
    [SerializeField] private float fadeSpeed = 4f;

    [Header("Visual")]
    [SerializeField] private Color backgroundColor = new Color(0.04f, 0.06f, 0.09f, 0.72f);
    [SerializeField] private Color textColor = new Color(0.95f, 0.97f, 1f, 1f);

    private TutorialStep currentStep = TutorialStep.WaitingForGateCutscene;
    private TutorialStep displayedStep = TutorialStep.WaitingForGateCutscene;
    private float promptAlpha;
    private int freezeCountAtStart;
    private int brokenCountAtStart;
    private bool hasInitializedStep;

    private void Awake()
    {
        if (gateStartupCutsceneDirector == null)
        {
            gateStartupCutsceneDirector = FindObjectOfType<GateStartupCutsceneDirector>();
        }

        if (concentrationController == null)
        {
            concentrationController = FindObjectOfType<PlayerConcentrationController>();
        }

        if (frostAbilityController == null)
        {
            frostAbilityController = FindObjectOfType<PlayerFrostAbilityController>();
        }
    }

    private void Update()
    {
        switch (currentStep)
        {
            case TutorialStep.WaitingForGateCutscene:
                UpdateWaitingForGateCutscene();
                break;
            case TutorialStep.ConcentratePrompt:
                UpdateConcentratePromptStep();
                break;
            case TutorialStep.FindCurseTarget:
                UpdateFindCurseTargetStep();
                break;
            case TutorialStep.AwaitFirstFreeze:
                UpdateAwaitFirstFreezeStep();
                break;
            case TutorialStep.FrozenCurseHint:
                UpdateFrozenCurseHintStep();
                break;
        }

        UpdatePromptFade();
    }

    private void OnGUI()
    {
        if (displayedStep == TutorialStep.WaitingForGateCutscene || promptAlpha <= 0.001f)
        {
            return;
        }

        if (InteractionMessageController.HideWorldPrompts || GateStartupCutsceneDirector.HideWorldPrompts)
        {
            return;
        }

        string prompt = GetPromptForStep(displayedStep);
        if (string.IsNullOrEmpty(prompt))
        {
            return;
        }

        GUIStyle backgroundStyle = new GUIStyle(GUI.skin.box);
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontStyle = FontStyle.Bold
        };

        Color previousColor = GUI.color;
        style.normal.textColor = new Color(textColor.r, textColor.g, textColor.b, promptAlpha);

        float width = 760f;
        float height = 84f;
        Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.24f, width, height);

        GUI.color = new Color(backgroundColor.r, backgroundColor.g, backgroundColor.b, backgroundColor.a * promptAlpha);
        GUI.Box(rect, GUIContent.none, backgroundStyle);

        GUI.color = previousColor;
        GUI.Label(rect, prompt, style);
    }

    private void UpdateWaitingForGateCutscene()
    {
        bool hasCompletedGateCutscene = gateStartupCutsceneDirector != null &&
                                        gateStartupCutsceneDirector.HasCompletedAtLeastOnce &&
                                        !gateStartupCutsceneDirector.IsPlaying;

        if (!hasCompletedGateCutscene)
        {
            return;
        }

        if (!hasInitializedStep)
        {
            hasInitializedStep = true;
            if (concentrationController != null && !concentrationController.IsUnlocked)
            {
                concentrationController.UnlockConcentration();
            }

            freezeCountAtStart = frostAbilityController != null ? frostAbilityController.FreezeCastCount : 0;
            brokenCountAtStart = FreezableObject.BrokenFrozenObjectCount;
        }

        currentStep = TutorialStep.ConcentratePrompt;
    }

    private void UpdateConcentratePromptStep()
    {
        if (concentrationController != null && concentrationController.Concentrate)
        {
            currentStep = TutorialStep.FindCurseTarget;
        }
    }

    private void UpdateFindCurseTargetStep()
    {
        if (HasActiveCurseTarget())
        {
            currentStep = TutorialStep.AwaitFirstFreeze;
        }
    }

    private void UpdateAwaitFirstFreezeStep()
    {
        if (frostAbilityController != null && frostAbilityController.FreezeCastCount > freezeCountAtStart)
        {
            currentStep = TutorialStep.FrozenCurseHint;
        }
    }

    private void UpdateFrozenCurseHintStep()
    {
        if (FreezableObject.BrokenFrozenObjectCount > brokenCountAtStart)
        {
            currentStep = TutorialStep.Completed;
        }
    }

    private bool HasActiveCurseTarget()
    {
        if (frostAbilityController == null)
        {
            return false;
        }

        FreezableObject target = frostAbilityController.CurrentTarget;
        return target != null && !target.IsFrozen && !target.IsBroken;
    }

    private string GetPromptForStep(TutorialStep step)
    {
        switch (step)
        {
            case TutorialStep.ConcentratePrompt:
                return "按住鼠标右键聚焦";
            case TutorialStep.FindCurseTarget:
                return "寻找可施加诅咒的物体";
            case TutorialStep.FrozenCurseHint:
                return "被施加冰冻诅咒的物体急速降温，异常脆弱，也许能轻易被工具破坏。";
            default:
                return string.Empty;
        }
    }

    private void UpdatePromptFade()
    {
        if (currentStep == TutorialStep.Completed || string.IsNullOrEmpty(GetPromptForStep(currentStep)))
        {
            promptAlpha = Mathf.MoveTowards(promptAlpha, 0f, fadeSpeed * Time.deltaTime);
            if (promptAlpha <= 0.001f && currentStep != displayedStep)
            {
                displayedStep = currentStep;
            }

            return;
        }

        if (displayedStep != currentStep && promptAlpha > 0f)
        {
            promptAlpha = Mathf.MoveTowards(promptAlpha, 0f, fadeSpeed * Time.deltaTime);
            return;
        }

        if (displayedStep != currentStep && promptAlpha <= 0.001f)
        {
            displayedStep = currentStep;
        }

        promptAlpha = Mathf.MoveTowards(promptAlpha, 1f, fadeSpeed * Time.deltaTime);
    }
}
