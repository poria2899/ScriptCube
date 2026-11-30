using System.Collections.Generic;
using System.Text;
using ScriptCube.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// On-screen controls help. It builds its own overlay UI in code, so the
/// scene needs no extra wiring, and rewrites its text whenever the cube size
/// changes (the number range, middle slices and wide turns all depend on it).
/// The text itself comes from Core.ControlsGuide.
///
/// Press H to collapse or expand it. A small message appears at the top of
/// the screen when a key combination cannot be played ("A 5x5x5 cube has no
/// layer 7"). Neither element blocks clicks or drags on the cube.
/// </summary>
[DisallowMultipleComponent]
public class KeyGuidePanel : MonoBehaviour
{
    [Header("References (found automatically if left empty)")]
    public CubeSpawner cubeSpawner;
    public CubeManager cubeManager;
    public InputHandler inputHandler;

    [Header("Look")]
    public float fontSize = 22f;
    public float titleFontSize = 26f;
    public float keyColumnWidth = 240f;
    public Vector2 screenMargin = new Vector2(24f, 24f);
    public Color backgroundColor = new Color(0.05f, 0.06f, 0.09f, 0.78f);
    public Color titleColor = new Color(1f, 0.82f, 0.25f);
    public Color keyColor = new Color(0.55f, 0.85f, 1f);
    public Color textColor = Color.white;
    public Color messageColor = new Color(1f, 0.6f, 0.5f);

    [Header("Behaviour")]
    [Tooltip("Whether the guide starts expanded when it is allowed to show. H toggles it.")]
    public bool expanded = true;

    public float messageSeconds = 3.5f;

    private RectTransform guidePanel;
    private RectTransform messagePanel;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI messageText;

    private bool allowed;
    private float messageTimer;

    void Awake()
    {
        if (cubeSpawner == null) cubeSpawner = FindFirstObjectByType<CubeSpawner>();
        if (cubeManager == null) cubeManager = FindFirstObjectByType<CubeManager>();
        if (inputHandler == null) inputHandler = FindFirstObjectByType<InputHandler>();

        BuildUi();
    }

    void OnEnable()
    {
        if (cubeSpawner != null) cubeSpawner.CubeBuilt += OnCubeBuilt;
        if (inputHandler != null) inputHandler.MoveRejected += ShowMessage;
    }

    void OnDisable()
    {
        if (cubeSpawner != null) cubeSpawner.CubeBuilt -= OnCubeBuilt;
        if (inputHandler != null) inputHandler.MoveRejected -= ShowMessage;
    }

    void Start()
    {
        int size = cubeManager != null ? cubeManager.Size : 3;
        Refresh(size);
        ApplyVisibility();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (allowed && keyboard != null && keyboard[Key.H].wasPressedThisFrame && !InputHandler.IsTypingInUI())
        {
            expanded = !expanded;
            ApplyVisibility();
        }

        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) messagePanel.gameObject.SetActive(false);
        }
    }

    // ================= PUBLIC API =================

    /// <summary>The menu turns this on for Freestyle and off elsewhere.</summary>
    public void SetAllowed(bool value)
    {
        allowed = value;
        ApplyVisibility();
    }

    public void ShowMessage(string message)
    {
        if (string.IsNullOrEmpty(message) || messageText == null) return;

        messageText.text = message;
        messagePanel.gameObject.SetActive(true);
        messageTimer = messageSeconds;
    }

    // ================= CONTENT =================

    void OnCubeBuilt(int size)
    {
        Refresh(size);
    }

    void Refresh(int size)
    {
        if (titleText == null) return;

        titleText.text = ControlsGuide.Title(size);
        bodyText.text = FormatBody(ControlsGuide.Build(size));
    }

    string FormatBody(List<GuideSection> sections)
    {
        string title = ColorUtility.ToHtmlStringRGB(titleColor);
        string keys = ColorUtility.ToHtmlStringRGB(keyColor);

        var sb = new StringBuilder();
        for (int s = 0; s < sections.Count; s++)
        {
            if (s > 0) sb.Append('\n');
            sb.Append("<b><color=#").Append(title).Append('>').Append(sections[s].Title).Append("</color></b>\n");

            foreach (GuideEntry entry in sections[s].Entries)
            {
                sb.Append("<color=#").Append(keys).Append('>').Append(entry.Keys).Append("</color>");
                sb.Append("<pos=").Append(keyColumnWidth.ToString("0")).Append('>');
                sb.Append(entry.Description).Append('\n');
            }
        }

        return sb.ToString().TrimEnd('\n');
    }

    void ApplyVisibility()
    {
        if (guidePanel == null) return;
        guidePanel.gameObject.SetActive(allowed && expanded);
        if (!allowed) messagePanel.gameObject.SetActive(false);
    }

    // ================= UI CONSTRUCTION =================

    void BuildUi()
    {
        var canvasObject = new GameObject("KeyGuideCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        // No GraphicRaycaster on purpose: this overlay must never swallow
        // clicks or drags meant for the cube.
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        guidePanel = CreatePanel("GuidePanel", canvasObject.transform,
            new Vector2(0f, 0f), screenMargin);
        titleText = CreateText("Title", guidePanel, titleFontSize, titleColor);
        titleText.fontStyle = FontStyles.Bold;
        bodyText = CreateText("Body", guidePanel, fontSize, textColor);

        messagePanel = CreatePanel("MessagePanel", canvasObject.transform,
            new Vector2(0.5f, 1f), new Vector2(0f, -screenMargin.y));
        messageText = CreateText("Message", messagePanel, fontSize + 2f, messageColor);
        messageText.alignment = TextAlignmentOptions.Center;
        messagePanel.gameObject.SetActive(false);

        guidePanel.gameObject.SetActive(false);
    }

    RectTransform CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;

        Image background = go.GetComponent<Image>();
        background.color = backgroundColor;
        background.raycastTarget = false;

        VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 14, 14);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return rect;
    }

    TextMeshProUGUI CreateText(string name, Transform parent, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.color = color;
        text.richText = true;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.TopLeft;
        return text;
    }
}
