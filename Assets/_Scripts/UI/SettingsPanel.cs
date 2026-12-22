using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// settings screen shared by the main menu and the pause menu
// it is one prefab (_Prefabs/Resources/UI/SettingsPanel), so the audio settings only have to be added once
public class SettingsPanel : MonoBehaviour
{
    // path inside a Resources folder, used by the pause menu (it is built from code, so it has no Inspector references)
    public const string ResourcePath = "UI/SettingsPanel";

    [SerializeField] private Button backButton;

    public event Action Closed;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        if (backButton != null)
        {
            backButton.onClick.AddListener(Close);
        }
    }

    void OnDestroy()
    {
        if (backButton != null)
        {
            backButton.onClick.RemoveListener(Close);
        }
    }

    public void Open()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling(); // on top of the other UI
        if (backButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    public void Close()
    {
        if (!gameObject.activeSelf)
        {
            return;
        }
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    // makes a closed copy of the prefab under the given canvas (null if the prefab is missing)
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
