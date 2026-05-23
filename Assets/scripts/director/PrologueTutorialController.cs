using System.Collections;
using StarterAssets;
using UnityEngine;

public class PrologueTutorialController : MonoBehaviour
{
    private enum TutorialStep
    {
        WaitingForIntro,
        Move,
        Sprint,
        Jump,
        Backpack,
        EquipCrowbar,
        AttackCrowbar,
        Completed
    }

    [Header("References")]
    [SerializeField] private PrologueIntroController introController;
    [SerializeField] private StarterAssetsInputs playerInputs;
    [SerializeField] private BackpackController backpackController;
    [SerializeField] private SimpleAttackController attackController;

    [Header("Timing")]
    [SerializeField] private float sprintRequirementDuration = 1.5f;
    [SerializeField] private float jumpCompletionDelay = 1f;
    [SerializeField] private float crowbarAttackPromptDelay = 2f;
    [SerializeField] private float fadeSpeed = 4f;

    [Header("Visual")]
    [SerializeField] private Color backgroundColor = new Color(0.04f, 0.06f, 0.09f, 0.72f);
    [SerializeField] private Color textColor = new Color(0.95f, 0.97f, 1f, 1f);

    private TutorialStep currentStep = TutorialStep.WaitingForIntro;
    private TutorialStep displayedStep = TutorialStep.WaitingForIntro;
    private bool pressedW;
    private bool pressedA;
    private bool pressedS;
    private bool pressedD;
    private float sprintTimer;
    private float promptAlpha;
    private float crowbarEquipTimer;
    private int attackCountWhenCrowbarEquipped;
    private bool hasRegisteredCrowbarEquip;
    private Coroutine jumpDelayCoroutine;

    private void Awake()
    {
        if (introController == null)
        {
            introController = FindObjectOfType<PrologueIntroController>();
        }

        if (playerInputs == null)
        {
            playerInputs = FindObjectOfType<StarterAssetsInputs>();
        }

        if (backpackController == null)
        {
            backpackController = FindObjectOfType<BackpackController>();
        }

        if (attackController == null)
        {
            attackController = FindObjectOfType<SimpleAttackController>();
        }
    }

    private void Update()
    {
        if (currentStep == TutorialStep.WaitingForIntro)
        {
            bool introFinished = introController == null || introController.IsIntroCompleted;
            if (introFinished)
            {
                currentStep = TutorialStep.Move;
            }

            return;
        }

        switch (currentStep)
        {
            case TutorialStep.Move:
                UpdateMoveStep();
                break;
            case TutorialStep.Sprint:
                UpdateSprintStep();
                break;
            case TutorialStep.Jump:
                UpdateJumpStep();
                break;
            case TutorialStep.Backpack:
                UpdateBackpackStep();
                break;
            case TutorialStep.EquipCrowbar:
                UpdateEquipCrowbarStep();
                break;
            case TutorialStep.AttackCrowbar:
                UpdateAttackCrowbarStep();
                break;
        }

        UpdatePromptFade();
    }

    private void OnGUI()
    {
        if (displayedStep == TutorialStep.WaitingForIntro || promptAlpha <= 0.001f)
        {
            return;
        }

        string prompt = GetPromptForStep(displayedStep);
        if (string.IsNullOrEmpty(prompt))
        {
            return;
        }

        GUIStyle backgroundStyle = new GUIStyle(GUI.skin.box);
        Texture2D backgroundTexture = Texture2D.whiteTexture;
        Color previousColor = GUI.color;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = new Color(textColor.r, textColor.g, textColor.b, promptAlpha);

        float width = 560f;
        float height = 78f;
        Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.24f, width, height);

        GUI.color = new Color(backgroundColor.r, backgroundColor.g, backgroundColor.b, backgroundColor.a * promptAlpha);
        GUI.Box(rect, GUIContent.none, backgroundStyle);
        GUI.DrawTexture(rect, backgroundTexture);

        GUI.color = previousColor;
        GUI.Label(rect, prompt, style);
    }

    private void UpdateMoveStep()
    {
        pressedW |= Input.GetKeyDown(KeyCode.W);
        pressedA |= Input.GetKeyDown(KeyCode.A);
        pressedS |= Input.GetKeyDown(KeyCode.S);
        pressedD |= Input.GetKeyDown(KeyCode.D);

        if (pressedW && pressedA && pressedS && pressedD)
        {
            currentStep = TutorialStep.Sprint;
        }
    }

    private void UpdateSprintStep()
    {
        bool isSprinting = playerInputs != null && playerInputs.sprint && playerInputs.move.sqrMagnitude > 0.01f;
        if (isSprinting)
        {
            sprintTimer += Time.deltaTime;
        }
        else
        {
            sprintTimer = 0f;
        }

        if (sprintTimer >= sprintRequirementDuration)
        {
            currentStep = TutorialStep.Jump;
        }
    }

    private void UpdateJumpStep()
    {
        if (jumpDelayCoroutine == null && playerInputs != null && playerInputs.jump)
        {
            jumpDelayCoroutine = StartCoroutine(AdvanceAfterJumpDelay());
        }
    }

    private void UpdateBackpackStep()
    {
        if (backpackController == null)
        {
            return;
        }

        if (backpackController.HasViewedLetterDetail)
        {
            currentStep = backpackController.IsCrowbarEquipped ? TutorialStep.Completed : TutorialStep.EquipCrowbar;
        }
    }

    private void UpdateEquipCrowbarStep()
    {
        if (backpackController != null && backpackController.IsCrowbarEquipped)
        {
            if (!hasRegisteredCrowbarEquip)
            {
                crowbarEquipTimer = 0f;
                hasRegisteredCrowbarEquip = true;
                attackCountWhenCrowbarEquipped = attackController != null ? attackController.AttackCount : 0;
            }

            crowbarEquipTimer += Time.deltaTime;
            if (attackController != null && attackController.AttackCount > attackCountWhenCrowbarEquipped)
            {
                currentStep = TutorialStep.Completed;
                return;
            }

            if (crowbarEquipTimer >= crowbarAttackPromptDelay)
            {
                currentStep = TutorialStep.AttackCrowbar;
            }
            return;
        }

        hasRegisteredCrowbarEquip = false;
        crowbarEquipTimer = 0f;
    }

    private void UpdateAttackCrowbarStep()
    {
        if (backpackController == null || !backpackController.IsCrowbarEquipped)
        {
            hasRegisteredCrowbarEquip = false;
            crowbarEquipTimer = 0f;
            currentStep = TutorialStep.EquipCrowbar;
            return;
        }

        if (attackController != null && attackController.AttackCount > attackCountWhenCrowbarEquipped)
        {
            currentStep = TutorialStep.Completed;
        }
    }

    private IEnumerator AdvanceAfterJumpDelay()
    {
        yield return new WaitForSeconds(jumpCompletionDelay);
        currentStep = TutorialStep.Backpack;
        jumpDelayCoroutine = null;
    }

    private string GetCurrentPrompt()
    {
        switch (currentStep)
        {
            case TutorialStep.Move:
                return "按下 WASD 键移动";
            case TutorialStep.Sprint:
                return $"按住 Shift 奔跑 {sprintRequirementDuration:0.0} 秒";
            case TutorialStep.Jump:
                return "按下空格键跳跃";
            case TutorialStep.Backpack:
                return "按下 Tab 打开背包";
            case TutorialStep.EquipCrowbar:
                return "打开背包装备撬棍";
            case TutorialStep.AttackCrowbar:
                return "按下鼠标左键挥动撬棍";
            default:
                return string.Empty;
        }
    }

    private string GetPromptForStep(TutorialStep step)
    {
        switch (step)
        {
            case TutorialStep.Move:
                return "按下 W/A/S/D 键移动";
            case TutorialStep.Sprint:
                return $"按住 Shift 奔跑";
            case TutorialStep.Jump:
                return "按下空格键跳跃";
            case TutorialStep.Backpack:
                return "按下 Tab 打开背包查看信件";
            case TutorialStep.EquipCrowbar:
                return "打开背包装备撬棍";
            case TutorialStep.AttackCrowbar:
                return "按下鼠标左键挥动撬棍";
            default:
                return string.Empty;
        }
    }

    private void UpdatePromptFade()
    {
        if (currentStep == TutorialStep.Completed)
        {
            promptAlpha = Mathf.MoveTowards(promptAlpha, 0f, fadeSpeed * Time.deltaTime);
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
