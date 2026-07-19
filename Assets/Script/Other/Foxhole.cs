using UnityEngine;
using UnityEngine.UI;

public class Foxhole : MonoBehaviour
{
    public LayerMask aimLayer = ~0;
    public LayerMask enemyLayer; // Enemy layer assign korte hobe Inspector e
    public float maxDistance = 100f;
    public float heightOffset = 1.2f;

    // Line colors
    public Color verticalLineColor = Color.blue;
    public Color muzzleLineColor = Color.yellow;
    public float lineWidth = 0.05f;

    // Crosshair settings
    [Header("Crosshair Settings")]
    public float crosshairSize = 20f;
    public float crosshairGap = 8f;
    public float crosshairLineWidth = 3f;
    public Color crosshairColor = Color.white;
    public Color crosshairColorRed = Color.red;

    private Camera cam;
    private Vector3 groundPos;
    private Vector3 aimPos;
    public Vector3 universalAim;
    public Transform muzzle;

    private LineRenderer verticalLine;
    private LineRenderer muzzleLine;

    // Crosshair UI elements
    private RectTransform crosshairUI;
    private Image crosshairLeft;
    private Image crosshairRight;
    private Image crosshairTop;
    private Image crosshairBottom;

    void Start()
    {
        cam = Camera.main;

        // Create lines
        CreateVerticalLine();
        CreateMuzzleLine();

        // Create crosshair
        CreateCrosshairUI();
    }

    void CreateVerticalLine()
    {
        GameObject lineObj = new GameObject("VerticalLine");
        lineObj.transform.SetParent(transform);

        verticalLine = lineObj.AddComponent<LineRenderer>();
        verticalLine.startWidth = lineWidth;
        verticalLine.endWidth = lineWidth;
        verticalLine.material = new Material(Shader.Find("Sprites/Default"));
        verticalLine.startColor = verticalLineColor;
        verticalLine.endColor = verticalLineColor;
        verticalLine.useWorldSpace = true;
        verticalLine.positionCount = 2;
        verticalLine.enabled = false;
    }

    void CreateMuzzleLine()
    {
        GameObject lineObj = new GameObject("MuzzleLine");
        lineObj.transform.SetParent(transform);

        muzzleLine = lineObj.AddComponent<LineRenderer>();
        muzzleLine.startWidth = lineWidth;
        muzzleLine.endWidth = lineWidth;
        muzzleLine.material = new Material(Shader.Find("Sprites/Default"));
        muzzleLine.startColor = muzzleLineColor;
        muzzleLine.endColor = muzzleLineColor;
        muzzleLine.useWorldSpace = true;
        muzzleLine.positionCount = 2;
        muzzleLine.enabled = false;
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

    void UpdateCrosshairUI()
    {
        if (crosshairUI == null || universalAim == null)
            return;

        // Convert universalAim position to screen position
        Vector3 screenPos = cam.WorldToScreenPoint(universalAim);

        // Hide if behind camera
        if (screenPos.z < 0)
        {
            crosshairUI.gameObject.SetActive(false);
            return;
        }

        // Position crosshair at universalAim point
        crosshairUI.anchoredPosition = new Vector2(
            screenPos.x - Screen.width / 2f,
            screenPos.y - Screen.height / 2f
        );

        // Check if enemy is detected
        bool isEnemy = false;
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, aimLayer))
        {
            isEnemy = (enemyLayer & (1 << hit.collider.gameObject.layer)) != 0;
        }

        // Update color based on target detection
        Color targetColor = isEnemy ? crosshairColorRed : crosshairColor;

        if (crosshairLeft != null) crosshairLeft.color = targetColor;
        if (crosshairRight != null) crosshairRight.color = targetColor;
        if (crosshairTop != null) crosshairTop.color = targetColor;
        if (crosshairBottom != null) crosshairBottom.color = targetColor;

        // Ensure crosshair is visible
        crosshairUI.gameObject.SetActive(true);
    }

    void Update()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, aimLayer))
        {
            groundPos = hit.point;
            aimPos = groundPos + Vector3.up * heightOffset;

            // Layer check - faster than tag comparison
            bool isEnemy = (enemyLayer & (1 << hit.collider.gameObject.layer)) != 0;

            if (isEnemy)
            {
                universalAim = groundPos;

                // Hide vertical line, show muzzle line
                verticalLine.enabled = false;

                muzzleLine.enabled = true;
                muzzleLine.SetPosition(0, muzzle.position);
                muzzleLine.SetPosition(1, universalAim);
            }
            else
            {
                universalAim = aimPos;

                // Show both lines
                verticalLine.enabled = true;
                verticalLine.SetPosition(0, groundPos);
                verticalLine.SetPosition(1, aimPos);

                muzzleLine.enabled = true;
                muzzleLine.SetPosition(0, muzzle.position);
                muzzleLine.SetPosition(1, universalAim);

            }
            // Update crosshair using universalAim
            UpdateCrosshairUI();
        }
        else
        {
            verticalLine.enabled = false;
            muzzleLine.enabled = false;

            // Hide crosshair when nothing is hit
            if (crosshairUI != null)
                crosshairUI.gameObject.SetActive(false);
        }
    }

    public Vector3 GetAimPosition() => universalAim;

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