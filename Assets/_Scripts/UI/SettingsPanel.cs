using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// settings screen for both menus
public class SettingsPanel : MonoBehaviour
{
    // inside a Resources folder
    public const string ResourcePath = "UI/SettingsPanel";

    [SerializeField] private Button backButton;

    [Header("Pages, in the same order")]
    [SerializeField] private Button[] tabs;
    [SerializeField] private GameObject[] pages;
    [SerializeField] private Color tabColor = new Color(0.16f, 0.19f, 0.25f, 1f);
    [SerializeField] private Color openTabColor = new Color(0.24f, 0.56f, 0.32f, 1f);

    public event Action Closed;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        backButton.onClick.AddListener(Close);
        for (int i = 0; i < tabs.Length; i++)
        {
            int page = i;
            tabs[i].onClick.AddListener(() => ShowPage(page));
        }
        ShowPage(0);
    }

    void OnDestroy()
    {
        backButton.onClick.RemoveListener(Close);
        foreach (Button tab in tabs)
        {
            tab.onClick.RemoveAllListeners();
        }
    }

    private void ShowPage(int page)
    {
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].SetActive(i == page);
            tabs[i].image.color = i == page ? openTabColor : tabColor;
        }
    }

    public void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling(); // above the other UI
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(tabs[0].gameObject);
        }
    }

    public void Close()
    {
        if (!gameObject.activeSelf)
        {
            return;
        }
        gameObject.SetActive(false);
        PlayerPrefs.Save();
        Closed?.Invoke();
    }

    // closed copy or null if missing
    public static SettingsPanel CreateFromResources(Transform parent)
    {
        SettingsPanel prefab = Resources.Load<SettingsPanel>(ResourcePath);
        if (prefab == null)
        {
            return null;
        }

        SettingsPanel panel = Instantiate(prefab, parent, false);
        panel.gameObject.SetActive(false);
        return panel;
    }

    public static bool ExistsInResources()
    {
        return Resources.Load<SettingsPanel>(ResourcePath) != null;
    }
}
