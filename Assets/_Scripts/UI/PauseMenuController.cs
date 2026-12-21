using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// handles Esc pause menu and starvation game-over overlay
public class PauseMenuController : MonoBehaviour
{
    private const string MainMenuScene = "MainMenu";
    private const float ButtonStep = 70f; // vertical distance between two buttons

    [Header("References")]
    [SerializeField] private PlayerHunger hunger;

    [Header("UI panels (optional - auto-built if empty)")]
    [SerializeField] private GameObject pauseOverlay;
    [SerializeField] private GameObject gameOverOverlay;
    [SerializeField] private TMP_Text survivedTimeText;

    public bool IsPaused { get; private set; }
    public bool IsGameOver { get; private set; }

    private PlayerMovement playerMovement;
    private PlayerGatherer playerGatherer;
    private CameraFollow cameraFollow;
    private CampfireCrafter campfireCrafter;
    private DayNightCycle dayNightCycle;
    private TMP_Text volumeLabelText;
    private SettingsPanel settingsPanel; // created the first time Settings is pressed
    private InventoryUI inventoryUI;
    private float elapsedSurvivalTime;
    private bool subscribed;

    public void Initialize(PlayerHunger targetHunger)
    {
        Unsubscribe();
        hunger = targetHunger;
        CacheGameplayScripts();
        EnsureUI();
        Subscribe();
    }

    void Start()
    {
        if (hunger == null)
        {
            hunger = FindAnyObjectByType<PlayerHunger>();
        }

        CacheGameplayScripts();
        EnsureUI();
        Subscribe();

        SetOverlayActive(pauseOverlay, false);
        SetOverlayActive(gameOverOverlay, false);
    }

    void OnEnable()
    {
        if (hunger != null)
        {
            Subscribe();
        }
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void OnDestroy()
    {
        if (IsPaused || IsGameOver)
        {
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        if (!IsPaused && !IsGameOver)
        {
            elapsedSurvivalTime += Time.deltaTime;
        }

        if (IsGameOver)
        {
            return;
        }

        bool pausePressed =
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        if (pausePressed)
        {
            // Esc first closes the inventory or the settings, then the pause menu
            if (inventoryUI != null && inventoryUI.IsOpen)
            {
                inventoryUI.Close();
            }
            else if (settingsPanel != null && settingsPanel.IsOpen)
            {
                settingsPanel.Close();
            }
            else
            {
                TogglePause();
            }
        }
    }

    public void TogglePause()
    {
        if (IsGameOver)
        {
            return;
        }

        if (IsPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (IsPaused || IsGameOver)
        {
            return;
        }

        IsPaused = true;
        Time.timeScale = 0f;
        SetGameplayEnabled(false);

        if (pauseOverlay != null)
        {
            pauseOverlay.transform.SetAsLastSibling();
            pauseOverlay.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        if (!IsPaused || IsGameOver)
        {
            return;
        }

        IsPaused = false;
        Time.timeScale = 1f;
        SetGameplayEnabled(true);
        SetOverlayActive(pauseOverlay, false);
    }

    public void RestartGame()
    {
        IsPaused = false;
        IsGameOver = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OpenSettings()
    {
        if (!IsPaused || pauseOverlay == null)
        {
            return;
        }

        if (settingsPanel == null)
        {
            settingsPanel = SettingsPanel.CreateFromResources(pauseOverlay.transform.parent);
            if (settingsPanel == null)
            {
                return;
            }
            settingsPanel.Closed += OnSettingsClosed;
        }

        pauseOverlay.SetActive(false);
        settingsPanel.Open();
    }

    // back to the pause card when Back (or Esc) closes the settings
    private void OnSettingsClosed()
    {
        if (IsPaused && pauseOverlay != null)
        {
            pauseOverlay.SetActive(true);
            pauseOverlay.transform.SetAsLastSibling();
        }
    }

    public void GoToMainMenu()
    {
        IsPaused = false;
        IsGameOver = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuScene);
    }

    // the button only shows up if the MainMenu scene is in the Build Profiles scene list
    private static bool HasMainMenu()
    {
        return Application.CanStreamedLevelBeLoaded(MainMenuScene);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnStarved()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;
        IsPaused = false;
        Time.timeScale = 0f;
        SetGameplayEnabled(false);

        SetOverlayActive(pauseOverlay, false);

        if (survivedTimeText != null)
        {
            int totalSeconds = Mathf.FloorToInt(elapsedSurvivalTime);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            string dayInfo = dayNightCycle != null ? $"Day {dayNightCycle.CurrentDay}  |  " : string.Empty;
            survivedTimeText.text = $"You starved.\n{dayInfo}Survived: {minutes:00}:{seconds:00}";
        }

        if (gameOverOverlay != null)
        {
            gameOverOverlay.transform.SetAsLastSibling();
            gameOverOverlay.SetActive(true);
        }
    }

    private void CacheGameplayScripts()
    {
        if (playerMovement == null)
        {
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        }
        if (playerGatherer == null)
        {
            playerGatherer = FindAnyObjectByType<PlayerGatherer>();
        }
        if (cameraFollow == null)
        {
            cameraFollow = FindAnyObjectByType<CameraFollow>();
        }
        if (campfireCrafter == null)
        {
            campfireCrafter = FindAnyObjectByType<CampfireCrafter>();
        }
        if (dayNightCycle == null)
        {
            dayNightCycle = FindAnyObjectByType<DayNightCycle>();
        }
        if (inventoryUI == null)
        {
            inventoryUI = FindAnyObjectByType<InventoryUI>();
        }
    }

    private void SetGameplayEnabled(bool enabledState)
    {
        if (playerMovement != null)
        {
            playerMovement.enabled = enabledState;
        }
        if (playerGatherer != null)
        {
            playerGatherer.enabled = enabledState;
        }
        if (cameraFollow != null)
        {
            cameraFollow.enabled = enabledState;
        }
        if (campfireCrafter != null)
        {
            campfireCrafter.enabled = enabledState;
        }
    }

    private void Subscribe()
    {
        if (subscribed || hunger == null)
        {
            return;
        }

        hunger.Starved += OnStarved;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed || hunger == null)
        {
            return;
        }

        hunger.Starved -= OnStarved;
        subscribed = false;
    }

    private static void SetOverlayActive(GameObject overlay, bool active)
    {
        if (overlay != null)
        {
            overlay.SetActive(active);
        }
    }

    private void EnsureUI()
    {
        if (pauseOverlay != null && gameOverOverlay != null)
        {
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindAnyObjectByType<Canvas>();
        }
        if (canvas == null)
        {
            return;
        }

        TMP_FontAsset font = FindSharedFont(canvas);

        if (pauseOverlay == null)
        {
            pauseOverlay = BuildPauseOverlay(canvas.transform, font);
            pauseOverlay.SetActive(false);
        }

        if (gameOverOverlay == null)
        {
            gameOverOverlay = BuildGameOverOverlay(canvas.transform, font);
            gameOverOverlay.SetActive(false);
        }
    }

    private GameObject BuildPauseOverlay(Transform canvasTransform, TMP_FontAsset font)
    {
        GameObject backdrop = CreateBackdrop("PauseOverlay", canvasTransform);
        // Settings and Main Menu only show up if their prefab / scene exist in this branch
        bool hasSettings = SettingsPanel.ExistsInResources();
        bool hasMainMenu = HasMainMenu();
        float extra = ((hasSettings ? 1 : 0) + (hasMainMenu ? 1 : 0)) * ButtonStep;
        RectTransform card = CreateCard("PauseCard", backdrop.transform, new Vector2(440f, 460f + extra));

        CreateLabel("Title", card, font, "Paused", 42f, FontStyles.Bold, new Vector2(0f, -30f), new Vector2(360f, 54f), Color.white);

        CreateVolumeControl(card, font, new Vector2(0f, -104f));

        float y = -184f;
        CreateButton("ResumeButton", card, font, "Resume", new Vector2(0f, y), new Color(0.24f, 0.56f, 0.32f, 1f), ResumeGame);
        y -= ButtonStep;
        if (hasSettings)
        {
            CreateButton("SettingsButton", card, font, "Settings", new Vector2(0f, y), new Color(0.25f, 0.30f, 0.38f, 1f), OpenSettings);
            y -= ButtonStep;
        }
        CreateButton("RestartButton", card, font, "Restart", new Vector2(0f, y), new Color(0.25f, 0.30f, 0.38f, 1f), RestartGame);
        y -= ButtonStep;
        if (hasMainMenu)
        {
            CreateButton("MainMenuButton", card, font, "Main Menu", new Vector2(0f, y), new Color(0.30f, 0.36f, 0.46f, 1f), GoToMainMenu);
            y -= ButtonStep;
        }
        CreateButton("QuitButton", card, font, "Quit", new Vector2(0f, y), new Color(0.55f, 0.22f, 0.22f, 1f), QuitGame);

        CreateLabel("ControlsFooter", card, font, "WASD Move | E Gather | F Eat | C Campfire", 16f, FontStyles.Normal,
            new Vector2(0f, y - 82f), new Vector2(400f, 30f), new Color(0.8f, 0.8f, 0.8f, 0.9f));

        return backdrop;
    }

    private void CreateVolumeControl(Transform parent, TMP_FontAsset font, Vector2 anchoredPos)
    {
        float initialVolume = Mathf.Clamp01(AudioListener.volume);
        volumeLabelText = CreateLabel("VolumeLabel", parent, font, $"Volume: {Mathf.RoundToInt(initialVolume * 100f)}%",
            20f, FontStyles.Normal, anchoredPos, new Vector2(280f, 28f), new Color(0.92f, 0.92f, 0.92f, 1f));

        GameObject sliderObj = new GameObject("VolumeSlider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(parent, false);
        RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 1f);
        sliderRect.anchorMax = new Vector2(0.5f, 1f);
        sliderRect.pivot = new Vector2(0.5f, 1f);
        sliderRect.anchoredPosition = anchoredPos + new Vector2(0f, -34f);
        sliderRect.sizeDelta = new Vector2(280f, 24f);

        // track background
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(sliderRect, false);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 0.3f);
        bgRect.anchorMax = new Vector2(1f, 0.7f);
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        bgObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);

        // fill area
        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(sliderRect, false);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.3f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.7f);
        fillAreaRect.offsetMin = Vector2.zero;
        fillAreaRect.offsetMax = Vector2.zero;

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(fillAreaRect, false);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillObj.GetComponent<Image>().color = new Color(0.32f, 0.78f, 0.36f, 1f);

        // handle
        GameObject handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
        handleArea.transform.SetParent(sliderRect, false);
        RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = Vector2.zero;
        handleAreaRect.offsetMax = Vector2.zero;

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObj.transform.SetParent(handleAreaRect, false);
        RectTransform handleRect = handleObj.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(18f, 24f);
        Image handleImg = handleObj.GetComponent<Image>();
        handleImg.color = Color.white;

        Slider slider = sliderObj.GetComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialVolume;
        slider.onValueChanged.AddListener(OnVolumeChanged);
    }

    private void OnVolumeChanged(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        if (volumeLabelText != null)
        {
            volumeLabelText.text = $"Volume: {Mathf.RoundToInt(AudioListener.volume * 100f)}%";
        }
    }

    private GameObject BuildGameOverOverlay(Transform canvasTransform, TMP_FontAsset font)
    {
        GameObject backdrop = CreateBackdrop("GameOverOverlay", canvasTransform);
        bool hasMainMenu = HasMainMenu();
        float extra = hasMainMenu ? ButtonStep : 0f;
        RectTransform card = CreateCard("GameOverCard", backdrop.transform, new Vector2(420f, 340f + extra));

        CreateLabel("Title", card, font, "Game Over", 42f, FontStyles.Bold, new Vector2(0f, -34f), new Vector2(360f, 54f),
            new Color(0.95f, 0.34f, 0.30f, 1f));

        survivedTimeText = CreateLabel("SurvivedText", card, font, "You starved.", 22f, FontStyles.Normal,
            new Vector2(0f, -104f), new Vector2(360f, 64f), new Color(0.92f, 0.92f, 0.92f, 1f));

        CreateButton("RestartButton", card, font, "Try Again", new Vector2(0f, -192f), new Color(0.24f, 0.56f, 0.32f, 1f), RestartGame);
        if (hasMainMenu)
        {
            CreateButton("MainMenuButton", card, font, "Main Menu", new Vector2(0f, -264f), new Color(0.30f, 0.36f, 0.46f, 1f), GoToMainMenu);
        }
        CreateButton("QuitButton", card, font, "Quit", new Vector2(0f, -264f - extra), new Color(0.55f, 0.22f, 0.22f, 1f), QuitGame);

        return backdrop;
    }

    private static GameObject CreateBackdrop(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image img = obj.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.58f);
        img.raycastTarget = true;
        return obj;
    }

    private static RectTransform CreateCard(string name, Transform parent, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;

        Image img = obj.GetComponent<Image>();
        img.color = new Color(0.10f, 0.11f, 0.14f, 0.95f);
        return rect;
    }

    private static TMP_Text CreateLabel(string name, Transform parent, TMP_FontAsset font, string text,
        float fontSize, FontStyles style, Vector2 anchoredPos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void CreateButton(string name, Transform parent, TMP_FontAsset font, string label,
        Vector2 anchoredPos, Color baseColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(280f, 54f);

        Image img = obj.GetComponent<Image>();
        img.color = Color.white;

        Button btn = obj.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = baseColor;
        colors.highlightedColor = Color.Lerp(baseColor, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.2f);
        colors.selectedColor = colors.highlightedColor;
        btn.colors = colors;
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(obj.transform, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = label;
        tmp.fontSize = 26f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }

    private static TMP_FontAsset FindSharedFont(Canvas canvas)
    {
        TMP_Text existing = canvas.GetComponentInChildren<TMP_Text>(true);
        return existing != null ? existing.font : null;
    }
}
