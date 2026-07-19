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
    [SerializeField] private float lineWidth = 0.05f;
    [SerializeField] private float crosshairLineWidth = 3f;

    [Header("Detection Settings")]
    [SerializeField] private LayerMask detectionLayerMask = ~0;
    [SerializeField] private string[] detectionTags = new string[] { "Enemy", "Target" };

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
    private Vector3 groundPoint;
    private Vector3 hitPoint;
    private float currentAimHeight;
    private bool isAimingAtVerticalSurface;
    private bool isAimActive = false;
    private bool isTargetDetected = false;
    private GameObject detectedTarget;
    private bool isHitDetected = false;

    public enum Stance { Standing, Crouching, Prone }
    private Stance currentStance = Stance.Standing;

    private Camera mainCamera;

    void Start()
    {
        if (muzzlePoint == null)
            muzzlePoint = transform;

        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("No Main Camera found!");
            enabled = false;
            return;
        }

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
        // Toggle aim with right mouse button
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

        // Stance switching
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

        // Update stance height
        switch (currentStance)
        {
            case Stance.Standing: currentAimHeight = standingAimHeight; break;
            case Stance.Crouching: currentAimHeight = crouchingAimHeight; break;
            case Stance.Prone: currentAimHeight = proneAimHeight; break;
        }

        // Single raycast from camera through mouse position
        PerformSingleRaycast();
        UpdateVisuals();
        UpdateCrosshairUI();
    }

    void PerformSingleRaycast()
    {
        // Clear previous detection states
        isTargetDetected = false;
        detectedTarget = null;
        isHitDetected = false;

        // Create ray from camera through mouse position
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxAimDistance, aimLayerMask))
        {
            isHitDetected = true;
            hitPoint = hit.point;

            // Check if we hit a vertical surface
            float dotWithUp = Vector3.Dot(hit.normal, Vector3.up);
            isAimingAtVerticalSurface = Mathf.Abs(dotWithUp) < 0.1f;

            // Set ground point (where the ray hit)
            groundPoint = hit.point;

            // Calculate aim point based on surface type
            if (isAimingAtVerticalSurface)
            {
                // For walls: aim at the wall surface
                aimPoint = hit.point;
            }
            else
            {
                // For ground: aim at stance height above the hit point
                aimPoint = hit.point + Vector3.up * currentAimHeight;
            }

            // Check for target detection (enemies, etc.)
            foreach (string tag in detectionTags)
            {
                if (hit.collider.CompareTag(tag))
                {
                    isTargetDetected = true;
                    detectedTarget = hit.collider.gameObject;
                    break;
                }
            }
        }
        else
        {
            // No hit - calculate point at max distance
            Vector3 farPoint = ray.GetPoint(maxAimDistance);

            // Try to find ground level at this position
            RaycastHit groundHit;
            if (Physics.Raycast(farPoint + Vector3.up * 10f, Vector3.down, out groundHit, 20f, aimLayerMask))
            {
                groundPoint = groundHit.point;
                aimPoint = groundPoint + Vector3.up * currentAimHeight;
                isAimingAtVerticalSurface = false;
            }
            else
            {
                // Default fallback
                groundPoint = farPoint;
                aimPoint = farPoint + Vector3.up * currentAimHeight;
                isAimingAtVerticalSurface = false;
            }

            isHitDetected = false;
        }

        // Draw debug ray
        Debug.DrawRay(ray.origin, ray.direction * (isHitDetected ? hit.distance : maxAimDistance),
                     isTargetDetected ? Color.green : Color.yellow);
    }

    void SetAimActive(bool active)
    {
        isAimActive = active;

        if (verticalLine != null) verticalLine.enabled = active;
        if (horizontalLine != null) horizontalLine.enabled = active;

        if (crosshairUI != null)
            crosshairUI.gameObject.SetActive(active);
    }

    void UpdateVisuals()
    {
        // Horizontal line: from player to aim point
        if (horizontalLine != null && horizontalLine.enabled)
        {
            Vector3 playerPos = muzzlePoint.position;
            horizontalLine.SetPosition(0, playerPos);
            horizontalLine.SetPosition(1, aimPoint);
        }

        // Vertical line: shows the height difference (only for ground surfaces)
        if (verticalLine != null && verticalLine.enabled)
        {
            // Only show vertical line when aiming at ground and not hitting a wall
            if (!isAimingAtVerticalSurface && !isTargetDetected && isHitDetected)
            {
                verticalLine.enabled = true;
                Vector3 lineStart = groundPoint;
                Vector3 lineEnd = groundPoint + Vector3.up * currentAimHeight;
                verticalLine.SetPosition(0, lineStart);
                verticalLine.SetPosition(1, lineEnd);
            }
            else
            {
                verticalLine.enabled = false;
            }
        }
    }

    void UpdateCrosshairUI()
    {
        if (crosshairUI == null)
            return;

        // Convert aim point to screen position
        Vector3 screenPos = mainCamera.WorldToScreenPoint(aimPoint);

        // Hide if behind camera
        if (screenPos.z < 0)
        {
            crosshairUI.gameObject.SetActive(false);
            return;
        }

        // Position crosshair at aim point
        crosshairUI.anchoredPosition = new Vector2(
            screenPos.x - Screen.width / 2f,
            screenPos.y - Screen.height / 2f
        );

        // Update color based on target detection
        Color targetColor = isTargetDetected ? crosshairColorRed : crosshairColor;

        if (crosshairLeft != null) crosshairLeft.color = targetColor;
        if (crosshairRight != null) crosshairRight.color = targetColor;
        if (crosshairTop != null) crosshairTop.color = targetColor;
        if (crosshairBottom != null) crosshairBottom.color = targetColor;

        // Ensure crosshair is visible
        crosshairUI.gameObject.SetActive(true);
    }

    // Public methods
    public Vector3 GetAimPoint() { return aimPoint; }
    public Vector3 GetGroundPoint() { return groundPoint; }
    public Vector3 GetHitPoint() { return hitPoint; }
    public bool IsAimingAtVerticalSurface() { return isAimingAtVerticalSurface; }
    public bool IsAimActive() { return isAimActive; }
    public bool IsTargetDetected() { return isTargetDetected; }
    public GameObject GetDetectedTarget() { return detectedTarget; }
    public bool IsHitDetected() { return isHitDetected; }
    public Stance GetCurrentStance() { return currentStance; }
    public void SetAimActiveManually(bool active) { SetAimActive(active); }
    public void SetStance(Stance stance) { currentStance = stance; }

    void OnDestroy()
    {
        Transform visualsParent = transform.Find("AimVisuals");
        if (visualsParent != null)
            Destroy(visualsParent.gameObject);

        GameObject canvasObj = GameObject.Find("CrosshairCanvas");
        if (canvasObj != null)
            Destroy(canvasObj);
    }
}