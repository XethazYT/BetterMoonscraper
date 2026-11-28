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

    static ToolWindowButtons s_instance;
    GameObject m_chatButton;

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
