// See LICENSE in project root for license information.

using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Type to search in an open drop-down list. Nothing is added to the layout: while the list is open, what you type
/// shows in the drop-down's own box (where the picked name normally is) and the list shrinks to the matching entries.
/// Up/Down (and Page Up/Down, Home/End) move through the matches, Enter picks one, Backspace deletes a letter, and
/// Escape clears the search (or closes the list when there's nothing typed).
/// Used for the Customize tab's lists, which get long with many Clone Hero highways and color profiles.
/// </summary>
[DefaultExecutionOrder(-1000)]     // Before the EventSystem, so its keys are handled here first
public class DropdownSearch : MonoBehaviour
{
    /// <summary>True while a searchable list is open, so editor shortcuts leave the letters alone.</summary>
    public static bool isTyping { get; private set; }

    static readonly FieldInfo s_blockerField = typeof(Dropdown).GetField("m_Blocker", BindingFlags.Instance | BindingFlags.NonPublic);
    const float CaretBlinkSeconds = 0.5f;
    const float RepeatDelay = 0.4f, RepeatInterval = 0.05f;

    Dropdown m_dropdown;
    GameObject m_list;          // The open list, while it's open
    RectTransform m_listRect, m_content, m_viewport;
    ScrollRect m_scroll;
    readonly List<Toggle> m_items = new List<Toggle>();         // In option order
    readonly List<float> m_slotY = new List<float>();           // Where Unity put each item
    readonly List<int> m_visible = new List<int>();             // Option indexes that match the search
    float m_fullContentHeight, m_itemStep, m_listMargin, m_maxListHeight;
    string m_query = string.Empty;
    int m_highlight = -1;       // Position in m_visible
    bool m_hadNavigation;
    Color m_captionColor, m_shownColor;
    const float HintAlpha = 0.45f;
    KeyCode m_heldKey = KeyCode.None;
    float m_nextRepeat;

    public static void AddTo(Dropdown dropdown)
    {
        if (dropdown && !dropdown.GetComponent<DropdownSearch>())
            dropdown.gameObject.AddComponent<DropdownSearch>();
    }

    void Awake()
    {
        m_dropdown = GetComponent<Dropdown>();
    }

    bool IsListOpen()
    {
        if (s_blockerField != null)
            return s_blockerField.GetValue(m_dropdown) as GameObject;     // Unity removes it the moment the list starts closing
        Transform list = transform.Find("Dropdown List");
        return list;
    }

    void Update()
    {
        bool open = m_dropdown && IsListOpen();
        if (open && !m_list)
            Begin();
        else if (!open && m_list)
            End();
        else if (open && m_list)
            HandleKeys();

        if (m_list)
            ShowQuery();
    }

    void OnDisable()
    {
        if (m_list)
            End();
    }

    void Begin()
    {
        Transform listTransform = transform.Find("Dropdown List");
        if (!listTransform)
            return;     // Not made yet; tried again next frame

        m_list = listTransform.gameObject;
        m_listRect = (RectTransform)listTransform;
        m_scroll = m_list.GetComponent<ScrollRect>();
        m_content = m_scroll ? m_scroll.content : listTransform.Find("Viewport/Content") as RectTransform;
        m_viewport = m_scroll && m_scroll.viewport ? m_scroll.viewport : listTransform.Find("Viewport") as RectTransform;

        m_items.Clear();
        m_slotY.Clear();
        if (m_content)
        {
            foreach (Toggle toggle in m_content.GetComponentsInChildren<Toggle>(false))
            {
                m_items.Add(toggle);
                m_slotY.Add(((RectTransform)toggle.transform).anchoredPosition.y);
            }
            m_fullContentHeight = m_content.sizeDelta.y;
        }
        m_itemStep = m_items.Count > 1 ? m_slotY[0] - m_slotY[1] : (m_items.Count == 1 ? ((RectTransform)m_items[0].transform).rect.height : 0);
        m_listMargin = m_viewport ? m_listRect.rect.height - m_viewport.rect.height : 0;
        m_maxListHeight = m_dropdown.template ? m_dropdown.template.rect.height : m_listRect.rect.height;

        m_query = string.Empty;
        m_heldKey = KeyCode.None;
        // Keys go to the search while the list is open; the EventSystem would read W/A/S/D and Space as moves and picks
        EventSystem events = EventSystem.current;
        m_hadNavigation = events && events.sendNavigationEvents;
        if (events)
            events.sendNavigationEvents = false;
        isTyping = true;
        Text caption = m_dropdown.captionText;
        if (caption)
            m_captionColor = m_shownColor = caption.color;
        Debug.Log("Dropdown search: " + name + " opened with " + m_items.Count + " items");

        ApplyFilter();
        m_highlight = Mathf.Max(0, m_visible.IndexOf(m_dropdown.value));
        Highlight();
    }

    void End()
    {
        m_list = null;
        m_items.Clear();
        m_slotY.Clear();
        m_visible.Clear();
        m_query = string.Empty;
        RestoreCaption();
        EventSystem events = EventSystem.current;
        if (events && m_hadNavigation)
            events.sendNavigationEvents = true;
        isTyping = false;
    }

    void HandleKeys()
    {
        // Pointing at an item selects it (Unity's drop-down does that), so Enter picks what's highlighted on screen
        EventSystem events = EventSystem.current;
        GameObject selected = events ? events.currentSelectedGameObject : null;
        if (selected)
        {
            for (int k = 0; k < m_visible.Count; ++k)
            {
                if (m_items[m_visible[k]] && m_items[m_visible[k]].gameObject == selected)
                {
                    m_highlight = k;
                    break;
                }
            }
        }

        bool changed = false;
        foreach (char c in Input.inputString)
        {
            if (c == '\b')
            {
                if (m_query.Length > 0)
                {
                    m_query = m_query.Substring(0, m_query.Length - 1);
                    changed = true;
                }
            }
            else if (c == '\n' || c == '\r')
            {
                Pick();
                return;
            }
            else if (!char.IsControl(c) && !(c == ' ' && m_query.Length == 0))
            {
                m_query += c;
                changed = true;
            }
        }

        if (Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Pick();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (m_query.Length > 0)
            {
                m_query = string.Empty;
                changed = true;
            }
            else
            {
                m_dropdown.Hide();
                return;
            }
        }

        if (changed)
        {
            int keep = m_highlight >= 0 && m_highlight < m_visible.Count ? m_visible[m_highlight] : -1;
            ApplyFilter();
            if (m_query.Length > 0)
                m_highlight = 0;     // Best guess is the first match
            else
                m_highlight = Mathf.Max(0, m_visible.IndexOf(keep >= 0 ? keep : m_dropdown.value));
            Highlight();
        }

        int move = 0;
        int page = Mathf.Max(1, m_itemStep > 0 && m_viewport ? Mathf.FloorToInt(m_viewport.rect.height / m_itemStep) - 1 : 5);
        if (KeyRepeat(KeyCode.DownArrow)) move = 1;
        else if (KeyRepeat(KeyCode.UpArrow)) move = -1;
        else if (KeyRepeat(KeyCode.PageDown)) move = page;
        else if (KeyRepeat(KeyCode.PageUp)) move = -page;
        else if (Input.GetKeyDown(KeyCode.Home)) move = -m_visible.Count;
        else if (Input.GetKeyDown(KeyCode.End)) move = m_visible.Count;
        if (move != 0 && m_visible.Count > 0)
        {
            m_highlight = Mathf.Clamp(m_highlight + move, 0, m_visible.Count - 1);
            Highlight();
        }
    }

    bool KeyRepeat(KeyCode key)
    {
        if (Input.GetKeyDown(key))
        {
            m_heldKey = key;
            m_nextRepeat = Time.unscaledTime + RepeatDelay;
            return true;
        }
        if (m_heldKey == key)
        {
            if (!Input.GetKey(key))
                m_heldKey = KeyCode.None;
            else if (Time.unscaledTime >= m_nextRepeat)
            {
                m_nextRepeat = Time.unscaledTime + RepeatInterval;
                return true;
            }
        }
        return false;
    }

    void Pick()
    {
        if (m_highlight >= 0 && m_highlight < m_visible.Count)
        {
            int option = m_visible[m_highlight];
            if (m_dropdown.value != option)
                m_dropdown.value = option;
        }
        m_dropdown.Hide();
        End();
    }

    static bool Matches(string text, string[] words)
    {
        foreach (string word in words)
        {
            if (text.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) < 0)
                return false;
        }
        return true;
    }

    // Shows only the matching items, stacked from the top in Unity's own slots, and fits the list to them
    void ApplyFilter()
    {
        m_visible.Clear();
        string[] words = m_query.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < m_items.Count; ++i)
        {
            Toggle item = m_items[i];
            if (!item)
                continue;
            string text = i < m_dropdown.options.Count ? m_dropdown.options[i].text : string.Empty;
            bool show = Matches(text, words);
            item.gameObject.SetActive(show);
            if (show)
                m_visible.Add(i);
        }

        // Unity anchors items to the bottom of the content, so the matches take the last slots
        int n = m_visible.Count, total = m_items.Count;
        for (int k = 0; k < n; ++k)
        {
            RectTransform rect = (RectTransform)m_items[m_visible[k]].transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, m_slotY[total - n + k]);
        }

        // Explicit up/down links between the shown items, for anything else that moves the selection
        for (int k = 0; k < n; ++k)
        {
            Toggle item = m_items[m_visible[k]];
            Navigation nav = item.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnUp = k > 0 ? m_items[m_visible[k - 1]] : null;
            nav.selectOnDown = k < n - 1 ? m_items[m_visible[k + 1]] : null;
            item.navigation = nav;
        }

        if (m_content)
        {
            float height = m_fullContentHeight - m_itemStep * (total - n);
            m_content.sizeDelta = new Vector2(m_content.sizeDelta.x, height);
            m_content.anchoredPosition = new Vector2(m_content.anchoredPosition.x, 0);
            // Same rule Unity uses when it opens the list: no taller than the template, no empty space under the items
            float listHeight = Mathf.Min(m_maxListHeight, height + m_listMargin);
            m_listRect.sizeDelta = new Vector2(m_listRect.sizeDelta.x, m_listRect.sizeDelta.y + (listHeight - m_listRect.rect.height));
        }
        if (m_scroll)
        {
            m_scroll.StopMovement();
            m_scroll.verticalNormalizedPosition = 1;
        }
    }

    // Selects the highlighted item (Moonscraper's highlight colour) and scrolls it into view
    void Highlight()
    {
        EventSystem events = EventSystem.current;
        if (m_highlight < 0 || m_highlight >= m_visible.Count)
        {
            if (events && m_list && events.currentSelectedGameObject && events.currentSelectedGameObject.transform.IsChildOf(m_list.transform))
                events.SetSelectedGameObject(null);
            return;
        }

        Toggle item = m_items[m_visible[m_highlight]];
        if (events)
            events.SetSelectedGameObject(item.gameObject);

        if (!m_content || !m_viewport)
            return;

        // Distance from the top of the content to the item's top and bottom
        float top = m_highlight * m_itemStep;
        float bottom = top + m_itemStep;
        float viewHeight = m_viewport.rect.height;
        float scrolled = m_content.anchoredPosition.y;
        if (top < scrolled)
            scrolled = top;
        else if (bottom > scrolled + viewHeight)
            scrolled = bottom - viewHeight;
        scrolled = Mathf.Clamp(scrolled, 0, Mathf.Max(0, m_content.rect.height - viewHeight));
        if (m_scroll)
            m_scroll.StopMovement();
        m_content.anchoredPosition = new Vector2(m_content.anchoredPosition.x, scrolled);
    }

    void RestoreCaption()
    {
        Text caption = m_dropdown.captionText;
        if (caption && caption.color == m_shownColor)
            caption.color = m_captionColor;     // Left alone if something else (the theme) recoloured it meanwhile
        m_dropdown.RefreshShownValue();     // Puts the picked name back in the box
    }

    // While the list is open the drop-down's own box is the search box: a faint "Type to search..." until you type,
    // then what's typed with a blinking bar for a caret
    void ShowQuery()
    {
        Text caption = m_dropdown.captionText;
        if (!caption)
            return;
        if (m_query.Length == 0)
        {
            caption.color = m_shownColor = new Color(m_captionColor.r, m_captionColor.g, m_captionColor.b, m_captionColor.a * HintAlpha);
            caption.text = "Type to search...";
            return;
        }
        caption.color = m_shownColor = m_captionColor;
        bool caret = Mathf.FloorToInt(Time.unscaledTime / CaretBlinkSeconds) % 2 == 0;
        string text = m_query + (caret ? "|" : " ");
        if (m_visible.Count == 0)
            text += "  (no match)";
        caption.text = text;
    }
}
