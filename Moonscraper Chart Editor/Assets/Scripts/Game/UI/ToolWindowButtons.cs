// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Buttons in the Tools panel, after Moonscraper's own tools, that open the Collab Mode window, the chat and
/// Pattern Blueprints, for anyone who doesn't know the keys. They're copies of the Section tool button, so they
/// sit in the same grid with the same size, spacing and hint box (which names the key).
/// The chat button only shows while in a Collab room, where there is a chat.
/// </summary>
public class ToolWindowButtons : MonoBehaviour
{
    const string IconFolder = "Tool Icons/";

    const float RowGap = 5;     // Same as the gap between the two columns; Moonscraper had none, so rows touched

    static ToolWindowButtons s_instance;
    GameObject m_chatButton;
    RectTransform m_panel, m_content, m_viewport;
    float m_baseBottom;     // The panel's own bottom edge, before it grew to fit the extra rows
    bool m_ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded += (scene, mode) => Attach();
        Attach();
    }

    static void Attach()
    {
        if (s_instance)
            return;

        ToolPanelController panel = FindObjectOfType<ToolPanelController>();
        if (panel)
            s_instance = panel.gameObject.AddComponent<ToolWindowButtons>();
    }

    void Start()
    {
        Transform content = transform.Find("Scroll View/Viewport/Content");
        Transform template = content ? content.Find("Section Button") : null;
        if (!template)
        {
            Debug.LogWarning("Tools panel layout has changed, so the window buttons weren't added");
            return;
        }

        Add(template, content, "Collab Mode Button", "collab", "Collab Mode\nShortcut Key: |DuetToggleWindow|", DuetPanel.ToggleWindow);
        m_chatButton = Add(template, content, "Collab Chat Button", "chat", "Collab Chat\nShortcut Key: |DuetHideChat|", DuetChat.ToggleShown);
        Add(template, content, "Pattern Blueprints Button", "blueprints", "Pattern Blueprints\nShortcut Key: |PatternBlueprints|", PatternBlueprints.ToggleWindow);

        // Even gaps between rows, and the panel grows down so every row shows without scrolling
        GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
        if (grid)
            grid.spacing = new Vector2(grid.spacing.x, Mathf.Max(grid.spacing.y, RowGap));
        m_panel = (RectTransform)transform;
        m_content = (RectTransform)content;
        m_viewport = content.parent as RectTransform;
        m_baseBottom = m_panel.offsetMin.y;
        m_ready = true;

        // Collab and Pattern Blueprints first, so outside a room the grid stays full (8 tools + 2 on guitar)
        if (m_chatButton)
        {
            m_chatButton.transform.SetAsLastSibling();
            m_chatButton.SetActive(DuetChat.available);
        }
    }

    void OnDestroy()
    {
        if (s_instance == this)
            s_instance = null;
    }

    void Update()
    {
        if (m_chatButton && m_chatButton.activeSelf != DuetChat.available)
            m_chatButton.SetActive(DuetChat.available);
    }

    void LateUpdate()
    {
        if (m_ready && m_viewport)
            FitPanelToButtons();
    }

    // Moves the panel's bottom edge down just far enough for all the rows (the drum roll and chat buttons come and go)
    void FitPanelToButtons()
    {
        float needed = LayoutUtility.GetPreferredHeight(m_content) + RowGap;
        float grown = m_baseBottom - m_panel.offsetMin.y;
        float viewportWithoutGrowth = m_viewport.rect.height - grown;
        float grow = Mathf.Max(0, Mathf.Ceil(needed - viewportWithoutGrowth));
        if (Mathf.Abs(grow - grown) > 0.5f)
            m_panel.offsetMin = new Vector2(m_panel.offsetMin.x, m_baseBottom - grow);
    }

    static GameObject Add(Transform template, Transform content, string name, string icon, string hint, UnityEngine.Events.UnityAction onClick)
    {
        HintMouseOver templateHint = template.GetComponent<HintMouseOver>();
        Vector2 hintOffset = templateHint ? templateHint.offset : Vector2.zero;

        GameObject copy = Instantiate(template.gameObject, content, false);
        copy.name = name;
        copy.SetActive(true);

        // Not a tool: drop the tool switching and the copied hint (made again below, with its own text)
        foreach (ToolpaneButtonController tool in copy.GetComponents<ToolpaneButtonController>())
            DestroyImmediate(tool);
        foreach (HintMouseOver oldHint in copy.GetComponents<HintMouseOver>())
            DestroyImmediate(oldHint);
        foreach (EventTrigger trigger in copy.GetComponents<EventTrigger>())
            DestroyImmediate(trigger);

        Image image = copy.GetComponent<Image>();
        Sprite sprite = Resources.Load<Sprite>(IconFolder + icon);
        if (image && sprite)
            image.sprite = sprite;

        Button button = copy.GetComponent<Button>();
        if (button)
        {
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(onClick);
            button.interactable = true;
        }

        HintMouseOver newHint = copy.AddComponent<HintMouseOver>();
        newHint.message = hint;
        newHint.offset = hintOffset;

        copy.transform.SetAsLastSibling();
        return copy;
    }
}
