using UnityEngine;
using UnityEngine.UI;

public class FoxholeAimSystem : MonoBehaviour
{
    [Header("Aim Settings")]
    [SerializeField] private LayerMask aimLayerMask = ~0;
    [SerializeField] private float maxAimDistance = 100f;

    [Header("Stance Settings")]
    [SerializeField] private float standingAimHeight = 1.2f;
    [SerializeField] private float crouchingAimHeight = 0.8f;
    [SerializeField] private float proneAimHeight = 0.3f;

    [Header("Visual Settings")]
    [SerializeField] private Color aimLineColor = new Color(1f, 0.5f, 0f, 0.9f);
    [SerializeField] private Color crosshairColor = Color.white;
    [SerializeField] private Color crosshairColorRed = Color.red;
    [SerializeField] private Color horizontalLineColor = new Color(0f, 0.8f, 1f, 0.7f);
    [SerializeField] private float crosshairSize = 20f;
    [SerializeField] private float crosshairGap = 8f;
    [SerializeField] private float verticalLineOffset = 0.05f;
    [SerializeField] private float lineWidth = 0.05f;
    [SerializeField] private float crosshairLineWidth = 3f;

    [Header("Detection Settings")]
    [SerializeField] private LayerMask detectionLayerMask = ~0;
    [SerializeField] private string[] detectionTags = new string[] { "Enemy", "Target" };
    [SerializeField] private float detectionMaxDistance = 50f;

    [Header("Player Reference")]
    [SerializeField] private Transform muzzlePoint;

    // LineRenderer components
    private LineRenderer verticalLine;
    private LineRenderer horizontalLine;

    // UI Crosshair elements
    private RectTransform crosshairUI;
    private Image crosshairLeft;
    private Image crosshairRight;
    private Image crosshairTop;
    private Image crosshairBottom;

    // State
    private Vector3 aimPoint;
    private Vector3 cursorPoint;
    private float currentAimHeight;
    private bool isAimingAtVerticalSurface;
    private bool isAimActive = false;
    private bool isTargetDetected = false;
    private GameObject detectedTarget;
    private Vector3 detectedTargetPoint;
    private bool hasPlayerHitSomething = false;

    public enum Stance { Standing, Crouching, Prone }
    private Stance currentStance = Stance.Standing;

    private Camera mainCamera;

    void Start()
    {
        if (muzzlePoint == null)
            muzzlePoint = transform;

        mainCamera = Camera.main;
        CreateVisualElements();
        CreateCrosshairUI();

        SetAimActive(false);
    }

    void CreateCrosshairUI()
    {
        GameObject canvasObj = new GameObject("CrosshairCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        GameObject crosshairParent = new GameObject("Crosshair");
        crosshairParent.transform.SetParent(canvasObj.transform);
        crosshairUI = crosshairParent.AddComponent<RectTransform>();
        crosshairUI.anchoredPosition = Vector2.zero;
        crosshairUI.sizeDelta = new Vector2(crosshairSize * 2 + crosshairGap * 2 + 10, crosshairSize * 2 + crosshairGap * 2 + 10);

        Texture2D pixelTexture = new Texture2D(1, 1);
        pixelTexture.SetPixel(0, 0, Color.white);
        pixelTexture.Apply();
        Sprite pixelSprite = Sprite.Create(pixelTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));

        float armLength = crosshairSize;
        float armThickness = crosshairLineWidth;
        float gap = crosshairGap;

        // Left arm
        GameObject leftObj = new GameObject("Left");
        leftObj.transform.SetParent(crosshairUI);
        crosshairLeft = leftObj.AddComponent<Image>();
        crosshairLeft.sprite = pixelSprite;
        crosshairLeft.color = crosshairColor;
        RectTransform leftRect = leftObj.GetComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0.5f, 0.5f);
        leftRect.anchorMax = new Vector2(0.5f, 0.5f);
        leftRect.pivot = new Vector2(1f, 0.5f);
        leftRect.anchoredPosition = new Vector2(-gap, 0);
        leftRect.sizeDelta = new Vector2(armLength, armThickness);

        // Right arm
        GameObject rightObj = new GameObject("Right");
        rightObj.transform.SetParent(crosshairUI);
        crosshairRight = rightObj.AddComponent<Image>();
        crosshairRight.sprite = pixelSprite;
        crosshairRight.color = crosshairColor;
        RectTransform rightRect = rightObj.GetComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.5f, 0.5f);
        rightRect.anchorMax = new Vector2(0.5f, 0.5f);
        rightRect.pivot = new Vector2(0f, 0.5f);
        rightRect.anchoredPosition = new Vector2(gap, 0);
        rightRect.sizeDelta = new Vector2(armLength, armThickness);

        // Top arm
        GameObject topObj = new GameObject("Top");
        topObj.transform.SetParent(crosshairUI);
        crosshairTop = topObj.AddComponent<Image>();
        crosshairTop.sprite = pixelSprite;
        crosshairTop.color = crosshairColor;
        RectTransform topRect = topObj.GetComponent<RectTransform>();
        topRect.anchorMin = new Vector2(0.5f, 0.5f);
        topRect.anchorMax = new Vector2(0.5f, 0.5f);
        topRect.pivot = new Vector2(0.5f, 0f);
        topRect.anchoredPosition = new Vector2(0, gap);
        topRect.sizeDelta = new Vector2(armThickness, armLength);

        // Bottom arm
        GameObject bottomObj = new GameObject("Bottom");
        bottomObj.transform.SetParent(crosshairUI);
        crosshairBottom = bottomObj.AddComponent<Image>();
        crosshairBottom.sprite = pixelSprite;
        crosshairBottom.color = crosshairColor;
        RectTransform bottomRect = bottomObj.GetComponent<RectTransform>();
        bottomRect.anchorMin = new Vector2(0.5f, 0.5f);
        bottomRect.anchorMax = new Vector2(0.5f, 0.5f);
        bottomRect.pivot = new Vector2(0.5f, 1f);
        bottomRect.anchoredPosition = new Vector2(0, -gap);
        bottomRect.sizeDelta = new Vector2(armThickness, armLength);

        crosshairParent.SetActive(false);
    }

    void CreateVisualElements()
    {
        GameObject visualsParent = new GameObject("AimVisuals");
        visualsParent.transform.SetParent(transform);

        verticalLine = CreateLineRenderer("VerticalLine", visualsParent, aimLineColor, lineWidth);
        verticalLine.positionCount = 2;

        horizontalLine = CreateLineRenderer("HorizontalLine", visualsParent, horizontalLineColor, lineWidth * 0.7f);
        horizontalLine.positionCount = 2;
    }

    LineRenderer CreateLineRenderer(string name, GameObject parent, Color color, float width)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform);

        LineRenderer lr = obj.AddComponent<LineRenderer>();
        lr.startWidth = width;
        lr.endWidth = width;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = color;
        lr.endColor = color;
        lr.useWorldSpace = true;

        return lr;
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.Mouse1))
        {
            isAimActive = true;
            SetAimActive(isAimActive);
        }
        else
        {
            isAimActive = false;
            SetAimActive(isAimActive);
        }

        if (!isAimActive)
            return;

        if (Input.GetKeyDown(KeyCode.C))
        {
            if (currentStance == Stance.Crouching)
                currentStance = Stance.Standing;
            else
                currentStance = Stance.Crouching;
        }
        else if (Input.GetKeyDown(KeyCode.X))
        {
            if (currentStance == Stance.Prone)
                currentStance = Stance.Standing;
            else
                currentStance = Stance.Prone;
        }

        switch (currentStance)
        {
            case Stance.Standing: currentAimHeight = standingAimHeight; break;
            case Stance.Crouching: currentAimHeight = crouchingAimHeight; break;
            case Stance.Prone: currentAimHeight = proneAimHeight; break;
        }

        CalculateAim();
        CheckTargetDetection();
        UpdateVisuals();
        UpdateCrosshairUI();
    }

    void CheckTargetDetection()
    {
        isTargetDetected = false;
        detectedTarget = null;
        detectedTargetPoint = Vector3.zero;
        hasPlayerHitSomething = false;

        if (aimPoint == Vector3.zero || muzzlePoint == null)
            return;

        // Raycast from player towards aim point
        Vector3 playerPos = muzzlePoint.position;
        Vector3 directionToAim = (aimPoint - playerPos).normalized;
        float distanceToAim = Vector3.Distance(playerPos, aimPoint);
        float maxCheckDistance = Mathf.Min(distanceToAim + 1f, detectionMaxDistance);

        RaycastHit playerHit;
        if (Physics.Raycast(playerPos, directionToAim, out playerHit, maxCheckDistance, detectionLayerMask))
        {
            hasPlayerHitSomething = true;

            // Snap aimPoint to the hit point
            aimPoint = playerHit.point;

            foreach (string tag in detectionTags)
            {
                if (playerHit.collider.CompareTag(tag))
                {
                    isTargetDetected = true;
                    detectedTarget = playerHit.collider.gameObject;
                    detectedTargetPoint = playerHit.point;

                    Debug.DrawRay(playerPos, directionToAim * playerHit.distance, Color.green, 0.1f);
                    return;
                }
            }

            Debug.DrawRay(playerPos, directionToAim * playerHit.distance, Color.yellow, 0.1f);
            return;
        }

        // If no player hit, fallback to camera raycast
        Ray cameraRay = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit cameraHit;

        if (Physics.Raycast(cameraRay, out cameraHit, maxAimDistance, detectionLayerMask))
        {
            foreach (string tag in detectionTags)
            {
                if (cameraHit.collider.CompareTag(tag))
                {
                    isTargetDetected = true;
                    detectedTarget = cameraHit.collider.gameObject;
                    detectedTargetPoint = cameraHit.point;
                    aimPoint = cameraHit.point;

                    Debug.DrawRay(cameraRay.origin, cameraRay.direction * cameraHit.distance, Color.blue, 0.1f);
                    return;
                }
            }
        }

        Debug.DrawRay(playerPos, directionToAim * maxCheckDistance, Color.red, 0.1f);
    }

    void SetAimActive(bool active)
    {
        isAimActive = active;

        if (verticalLine != null) verticalLine.enabled = active;
        if (horizontalLine != null) horizontalLine.enabled = active;

        if (crosshairUI != null)
            crosshairUI.gameObject.SetActive(active);
    }

    void CalculateAim()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxAimDistance, aimLayerMask))
        {
            cursorPoint = hit.point;

            float dotWithUp = Vector3.Dot(hit.normal, Vector3.up);
            isAimingAtVerticalSurface = Mathf.Abs(dotWithUp) < 0.1f;

            if (isAimingAtVerticalSurface)
            {
                aimPoint = cursorPoint;
            }
            else
            {
                aimPoint = cursorPoint + Vector3.up * currentAimHeight;
            }
        }
        else
        {
            Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(
                new Vector3(Input.mousePosition.x, Input.mousePosition.y, mainCamera.farClipPlane)
            );
            Vector3 direction = (mouseWorldPos - mainCamera.transform.position).normalized;
            cursorPoint = mainCamera.transform.position + direction * maxAimDistance;
            aimPoint = cursorPoint + Vector3.up * currentAimHeight;
            isAimingAtVerticalSurface = false;
        }
    }

    void UpdateVisuals()
    {
        // Always update horizontal line (from player to aim point)
        if (horizontalLine != null)
        {
            horizontalLine.enabled = isAimActive;
            Vector3 playerPos = muzzlePoint.position;
            Vector3 endPos = aimPoint;
            horizontalLine.SetPosition(0, playerPos);
            horizontalLine.SetPosition(1, endPos);
        }

        // Vertical line - only show when NOT hitting anything with player raycast
        if (verticalLine != null)
        {
            // Hide vertical line if we hit something with the player raycast
            // OR if aiming at a vertical surface (wall)
            // OR if a target is detected
            if (hasPlayerHitSomething || isAimingAtVerticalSurface || isTargetDetected)
            {
                verticalLine.enabled = false;
            }
            else
            {
                verticalLine.enabled = true;
                float lineEndHeight = currentAimHeight - verticalLineOffset;
                Vector3 lineEnd = cursorPoint + Vector3.up * Mathf.Max(lineEndHeight, 0.02f);
                verticalLine.SetPosition(0, cursorPoint);
                verticalLine.SetPosition(1, lineEnd);
            }
        }
    }

    void UpdateCrosshairUI()
    {
        if (crosshairUI == null)
            return;

        Vector3 crosshairWorldPos = aimPoint;
        Vector3 screenPos = mainCamera.WorldToScreenPoint(crosshairWorldPos);

        if (screenPos.z < 0)
        {
            crosshairUI.gameObject.SetActive(false);
            return;
        }
        else
        {
            crosshairUI.gameObject.SetActive(true);
        }

        crosshairUI.anchoredPosition = new Vector2(
            screenPos.x - Screen.width / 2f,
            screenPos.y - Screen.height / 2f
        );

        Color targetColor = isTargetDetected ? crosshairColorRed : crosshairColor;

        if (crosshairLeft != null) crosshairLeft.color = targetColor;
        if (crosshairRight != null) crosshairRight.color = targetColor;
        if (crosshairTop != null) crosshairTop.color = targetColor;
        if (crosshairBottom != null) crosshairBottom.color = targetColor;
    }

    // Public methods
    public Vector3 GetAimPoint() { return aimPoint; }
    public Vector3 GetCursorPoint() { return cursorPoint; }
    public bool IsAimingAtVerticalSurface() { return isAimingAtVerticalSurface; }
    public Vector3 GetCrosshairPosition() { return aimPoint; }
    public bool IsAimActive() { return isAimActive; }
    public bool IsTargetDetected() { return isTargetDetected; }
    public GameObject GetDetectedTarget() { return detectedTarget; }
    public Vector3 GetDetectedTargetPoint() { return detectedTargetPoint; }
    public bool HasPlayerHitSomething() { return hasPlayerHitSomething; }
    public void SetAimActiveManually(bool active) { SetAimActive(active); }

    void OnDestroy()
    {
        Transform visualsParent = transform.Find("AimVisuals");
        if (visualsParent != null)
            Destroy(visualsParent.gameObject);

        GameObject canvas = GameObject.Find("CrosshairCanvas");
        if (canvas != null)
            Destroy(canvas);
    }
}