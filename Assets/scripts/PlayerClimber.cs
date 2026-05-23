using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using StarterAssets;
using System.Collections.Generic;

[RequireComponent(typeof(CharacterController))]
public class PlayerClimber : MonoBehaviour
{
    [Header("Climbing")]
    [SerializeField] private float climbSpeed = 3f;
    [SerializeField] private float snapSpeed = 8f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float ladderEnterOffset = 0.35f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private CharacterController characterController;
    private ThirdPersonController starterController;
    private StarterAssetsInputs starterInputs;
    private Camera mainCamera;
    private Ladder currentLadder;
    private PlayerInteractor playerInteractor;
    private bool isClimbing;
    private readonly HashSet<Ladder> laddersInRange = new HashSet<Ladder>();

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        starterController = GetComponent<ThirdPersonController>();
        starterInputs = GetComponent<StarterAssetsInputs>();
        playerInteractor = GetComponent<PlayerInteractor>();
        mainCamera = Camera.main;
    }

    private void Update()
    {
        if (mainCamera == null && Camera.main != null)
        {
            mainCamera = Camera.main;
        }

        if (!isClimbing)
        {
            if (!InteractionInputBlocker.IsBlocked &&
                !HasBlockingWorldInteractable() &&
                currentLadder != null &&
                WasInteractPressedThisFrame())
            {
                StartClimbing(currentLadder);
            }

            return;
        }

        HandleClimbing();
    }

    private void HandleClimbing()
    {
        if (currentLadder == null)
        {
            StopClimbing();
            return;
        }

        if (WasInteractPressedThisFrame())
        {
            StopClimbing();
            return;
        }

        float verticalInput = starterInputs != null ? starterInputs.move.y : GetFallbackVerticalInput();
        Vector3 snapDelta = currentLadder.GetAlignedPosition(transform.position) - transform.position;
        Vector3 climbDelta = currentLadder.GetClimbDelta(transform.position, verticalInput, climbSpeed, Time.deltaTime);
        Vector3 correctionDelta = Vector3.ClampMagnitude(snapDelta, snapSpeed * Time.deltaTime);

        characterController.Move(correctionDelta + climbDelta);

        Quaternion targetRotation = currentLadder.GetClimbRotation();
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

        if ((verticalInput > 0f && currentLadder.IsAtTop(transform.position)) ||
            (verticalInput < 0f && currentLadder.IsAtBottom(transform.position)))
        {
            StopClimbing();
        }
    }

    private void StartClimbing(Ladder ladder)
    {
        currentLadder = ladder;
        isClimbing = true;

        if (starterController != null)
        {
            starterController.SetExternalMovementLock(true);
        }

        Vector3 snapDelta = currentLadder.GetMountPosition(transform.position, ladderEnterOffset) - transform.position;
        characterController.Move(snapDelta);
        transform.rotation = currentLadder.GetClimbRotation();
    }

    private void StopClimbing()
    {
        isClimbing = false;

        if (starterController != null)
        {
            starterController.SetExternalMovementLock(false);
        }

        RefreshCurrentLadder();
    }

    private void OnTriggerEnter(Collider other)
    {
        RegisterLadder(other);
    }

    private void OnTriggerStay(Collider other)
    {
        if (isClimbing)
        {
            return;
        }

        RegisterLadder(other);
    }

    private void OnTriggerExit(Collider other)
    {
        Ladder ladder = other.GetComponent<Ladder>() ?? other.GetComponentInParent<Ladder>();
        if (ladder == null)
        {
            return;
        }

        laddersInRange.Remove(ladder);

        if (!isClimbing)
        {
            RefreshCurrentLadder();
        }
    }

    private void RegisterLadder(Collider other)
    {
        Ladder ladder = other.GetComponent<Ladder>() ?? other.GetComponentInParent<Ladder>();
        if (ladder == null)
        {
            return;
        }

        laddersInRange.Add(ladder);

        if (!isClimbing)
        {
            RefreshCurrentLadder();
        }
    }

    private void RefreshCurrentLadder()
    {
        Ladder nearestLadder = null;
        float nearestDistance = float.MaxValue;

        foreach (Ladder ladder in laddersInRange)
        {
            if (ladder == null)
            {
                continue;
            }

            float ladderDistance = Vector3.Distance(transform.position, ladder.GetBottomPoint());
            if (ladderDistance < nearestDistance)
            {
                nearestDistance = ladderDistance;
                nearestLadder = ladder;
            }
        }

        currentLadder = nearestLadder;
    }

    private void OnGUI()
    {
        if (InteractionMessageController.HideWorldPrompts || GateStartupCutsceneDirector.HideWorldPrompts || HasBlockingWorldInteractable() || currentLadder == null || mainCamera == null)
        {
            return;
        }

        Vector3 worldPosition = currentLadder.GetPromptWorldPosition(transform.position);
        Vector3 screenPosition = mainCamera.WorldToScreenPoint(worldPosition);
        if (screenPosition.z <= 0f)
        {
            return;
        }

        string prompt = currentLadder.GetPromptText(interactKey, isClimbing, transform.position);
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter
        };

        float width = 240f;
        float height = 40f;
        float screenX = screenPosition.x - width * 0.5f;
        float screenY = Screen.height - screenPosition.y - height;
        GUI.Box(new Rect(screenX, screenY, width, height), prompt, style);
    }

    private bool WasInteractPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return interactKey switch
            {
                KeyCode.E => Keyboard.current.eKey.wasPressedThisFrame,
                KeyCode.F => Keyboard.current.fKey.wasPressedThisFrame,
                KeyCode.Space => Keyboard.current.spaceKey.wasPressedThisFrame,
                _ => Input.GetKeyDown(interactKey)
            };
        }
#endif

        return Input.GetKeyDown(interactKey);
    }

    private float GetFallbackVerticalInput()
    {
        return Input.GetAxisRaw("Vertical");
    }

    private bool HasBlockingWorldInteractable()
    {
        return !isClimbing && playerInteractor != null && playerInteractor.HasActiveInteractable;
    }
}
