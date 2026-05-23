using Cinemachine;
using StarterAssets;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerConcentrationController : MonoBehaviour
{
    [Header("State")]
    [SerializeField] private bool concentrate;
    [SerializeField] private bool isUnlocked;

    [Header("Camera")]
    [SerializeField] private CinemachineVirtualCamera virtualCamera;
    [SerializeField] private float transitionSpeed = 8f;
    [SerializeField] private float normalFieldOfView = 40f;
    [SerializeField] private float concentrateFieldOfView = 32f;
    [SerializeField] private Vector3 normalShoulderOffset = new Vector3(1f, 0f, 0f);
    [SerializeField] private Vector3 concentrateShoulderOffset = new Vector3(0.6f, 0.2f, 0f);
    [SerializeField] private float normalCameraSide = 0.6f;
    [SerializeField] private float concentrateCameraSide = 1f;
    [SerializeField] private float normalCameraDistance = 4f;
    [SerializeField] private float concentrateCameraDistance = 2.2f;

    [Header("Filter")]
    [SerializeField] private Color filterColor = new Color(0.35f, 0.85f, 1f, 0.14f);
    [SerializeField] private float filterBlendSpeed = 10f;

    [Header("Crosshair")]
    [SerializeField] private bool showCrosshairWhileConcentrating = true;
    [SerializeField] private float crosshairSize = 18f;
    [SerializeField] private float crosshairThickness = 2f;
    [SerializeField] private float crosshairGap = 5f;
    [SerializeField] private Color crosshairColor = new Color(0.95f, 0.98f, 1f, 0.95f);

    private ThirdPersonController thirdPersonController;
    private Cinemachine3rdPersonFollow thirdPersonFollow;
    private float currentFilterAlpha;

    public bool Concentrate => concentrate;
    public bool IsUnlocked => isUnlocked;

    private void Awake()
    {
        thirdPersonController = GetComponent<ThirdPersonController>();

        if (virtualCamera == null)
        {
            virtualCamera = FindVirtualCamera();
        }

        if (virtualCamera != null)
        {
            thirdPersonFollow = virtualCamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
            CacheNormalCameraValues();
        }
    }

    private void Update()
    {
        concentrate = isUnlocked && IsConcentratePressed();

        UpdateCamera();
        UpdateFilter();
    }

    private void UpdateCamera()
    {
        if (virtualCamera == null || thirdPersonFollow == null)
        {
            return;
        }

        float targetFov = concentrate ? concentrateFieldOfView : normalFieldOfView;
        Vector3 targetShoulderOffset = concentrate ? concentrateShoulderOffset : normalShoulderOffset;
        float targetCameraSide = concentrate ? concentrateCameraSide : normalCameraSide;
        float targetCameraDistance = concentrate ? concentrateCameraDistance : normalCameraDistance;

        float lerpFactor = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);

        LensSettings lens = virtualCamera.m_Lens;
        lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFov, lerpFactor);
        virtualCamera.m_Lens = lens;

        thirdPersonFollow.ShoulderOffset = Vector3.Lerp(thirdPersonFollow.ShoulderOffset, targetShoulderOffset, lerpFactor);
        thirdPersonFollow.CameraSide = Mathf.Lerp(thirdPersonFollow.CameraSide, targetCameraSide, lerpFactor);
        thirdPersonFollow.CameraDistance = Mathf.Lerp(thirdPersonFollow.CameraDistance, targetCameraDistance, lerpFactor);
    }

    private void UpdateFilter()
    {
        float targetAlpha = concentrate ? filterColor.a : 0f;
        currentFilterAlpha = Mathf.MoveTowards(currentFilterAlpha, targetAlpha, filterBlendSpeed * Time.deltaTime);
    }

    private void OnGUI()
    {
        if (currentFilterAlpha <= 0.001f)
        {
            return;
        }

        Color previousColor = GUI.color;
        GUI.color = new Color(filterColor.r, filterColor.g, filterColor.b, currentFilterAlpha);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;

        if (concentrate && showCrosshairWhileConcentrating)
        {
            DrawCrosshair();
        }
    }

    private bool IsConcentratePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            return true;
        }
#endif

        return Input.GetMouseButton(1);
    }

    public void UnlockConcentration()
    {
        isUnlocked = true;
    }

    public void SetConcentrationUnlocked(bool unlocked)
    {
        isUnlocked = unlocked;

        if (!isUnlocked)
        {
            concentrate = false;
        }
    }

    private void CacheNormalCameraValues()
    {
        normalFieldOfView = virtualCamera.m_Lens.FieldOfView;
        normalShoulderOffset = thirdPersonFollow.ShoulderOffset;
        normalCameraSide = thirdPersonFollow.CameraSide;
        normalCameraDistance = thirdPersonFollow.CameraDistance;
    }

    private CinemachineVirtualCamera FindVirtualCamera()
    {
        if (thirdPersonController == null || thirdPersonController.CinemachineCameraTarget == null)
        {
            return FindObjectOfType<CinemachineVirtualCamera>();
        }

        CinemachineVirtualCamera[] cameras = FindObjectsOfType<CinemachineVirtualCamera>(true);
        foreach (CinemachineVirtualCamera cameraCandidate in cameras)
        {
            if (cameraCandidate.Follow == thirdPersonController.CinemachineCameraTarget.transform)
            {
                return cameraCandidate;
            }
        }

        return FindObjectOfType<CinemachineVirtualCamera>();
    }

    private void DrawCrosshair()
    {
        float centerX = Screen.width * 0.5f;
        float centerY = Screen.height * 0.5f;
        float halfSize = crosshairSize * 0.5f;

        Color previousColor = GUI.color;
        GUI.color = crosshairColor;

        GUI.DrawTexture(new Rect(centerX - crosshairThickness * 0.5f, centerY - crosshairGap - halfSize, crosshairThickness, halfSize), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(centerX - crosshairThickness * 0.5f, centerY + crosshairGap, crosshairThickness, halfSize), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(centerX - crosshairGap - halfSize, centerY - crosshairThickness * 0.5f, halfSize, crosshairThickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(centerX + crosshairGap, centerY - crosshairThickness * 0.5f, halfSize, crosshairThickness), Texture2D.whiteTexture);

        GUI.color = previousColor;
    }
}
