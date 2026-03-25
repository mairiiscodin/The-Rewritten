using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MainMenuManager : MonoBehaviour
{
    public static MainMenuManager Instance { get; private set; }
    
    [Header("Canvas - Kéo thả GameObject bất kỳ")]
    [Tooltip("GameObject chứa UI Main Menu (có thể là Canvas, Panel, hoặc bất kỳ node nào)")]
    public GameObject mainMenuObject;
    [Tooltip("GameObject chứa UI Settings (có thể là Canvas, Panel, hoặc bất kỳ node nào)")]
    public GameObject settingsObject;
    
    [Header("Fade Transition")]
    public float fadeInDuration = 1.5f;
    public float canvasSwitchDuration = 0.3f;
    public AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    [Header("Scene Names")]
    public string cutsceneSceneName = "Cutscene";
    
    private CanvasGroup mainMenuCanvasGroup;
    private CanvasGroup settingsCanvasGroup;
    private bool isTransitioning;
    private bool isSettingsOpen;
    
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    
    void Start()
    {
        CleanupGameplayUIState();
        SetupCanvasGroups();

        // Ẩn settings ban đầu
        if (settingsCanvasGroup != null)
        {
            settingsCanvasGroup.alpha = 0;
            settingsObject.SetActive(false);
        }
        
        StartCoroutine(FadeInMenu());
    }

    private void CleanupGameplayUIState()
    {
        Time.timeScale = 1f;

        if (DialogueManager.Instance != null)
            DialogueManager.Instance.ForceStopDialogue();

        if (InputHandler.Instance != null)
            InputHandler.Instance.EnableInput();

        var fortuneMiniGames = FindObjectsByType<FortuneMiniGameController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < fortuneMiniGames.Length; i++)
        {
            if (fortuneMiniGames[i] != null)
                fortuneMiniGames[i].CloseMiniGame();
        }

        var fishMiniGames = FindObjectsByType<MiniGameFish>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < fishMiniGames.Length; i++)
        {
            if (fishMiniGames[i] != null)
                fishMiniGames[i].CloseMiniGame();
        }

        var wordMiniGames = FindObjectsByType<WordCollectionMiniGame>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < wordMiniGames.Length; i++)
        {
            if (wordMiniGames[i] != null)
                wordMiniGames[i].CloseMiniGame();
        }
    }
    
    void SetupCanvasGroups()
    {
        // Tự động tìm nếu chưa gán
        if (mainMenuObject == null)
        {
            mainMenuObject = GameObject.Find("MainMenu");
            if (mainMenuObject == null)
                mainMenuObject = GameObject.Find("MainMenuCanvas");
        }
        
        if (settingsObject == null)
        {
            settingsObject = GameObject.Find("Settings");
            if (settingsObject == null)
                settingsObject = GameObject.Find("SettingsCanvas");
        }
        
        // Tự động thêm CanvasGroup nếu chưa có
        if (mainMenuObject != null)
        {
            mainMenuCanvasGroup = mainMenuObject.GetComponent<CanvasGroup>();
            if (mainMenuCanvasGroup == null)
                mainMenuCanvasGroup = mainMenuObject.AddComponent<CanvasGroup>();
        }
        else
        {
            Debug.LogWarning("[MainMenuManager] Không tìm thấy Main Menu Object! Vui lòng gán trong Inspector hoặc đặt tên 'MainMenu'/'MainMenuCanvas'");
        }
        
        if (settingsObject != null)
        {
            settingsCanvasGroup = settingsObject.GetComponent<CanvasGroup>();
            if (settingsCanvasGroup == null)
                settingsCanvasGroup = settingsObject.AddComponent<CanvasGroup>();
        }
        else
        {
            Debug.LogWarning("[MainMenuManager] Không tìm thấy Settings Object! Vui lòng gán trong Inspector hoặc đặt tên 'Settings'/'SettingsCanvas'");
        }
    }
    
    IEnumerator FadeInMenu()
    {
        if (mainMenuCanvasGroup != null)
        {
            mainMenuCanvasGroup.alpha = 0;
            mainMenuObject.SetActive(true);
        }
        
        float elapsed = 0f;
        
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = fadeCurve.Evaluate(elapsed / fadeInDuration);

            if (mainMenuCanvasGroup != null)
                mainMenuCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

            yield return null;
        }
        
        if (mainMenuCanvasGroup != null)
            mainMenuCanvasGroup.alpha = 1f;
    }
    
    #region Button Handler
    
    public void HandleButtonClick(ButtonType buttonType)
    {
        switch (buttonType)
        {
            case ButtonType.NewGame:
                OnNewGame();
                break;
            case ButtonType.LoadGame:
                OnLoadGame();
                break;
            case ButtonType.Options:
                OnOptions();
                break;
            case ButtonType.Exit:
                OnQuitGame();
                break;
            case ButtonType.CloseSettings:
            case ButtonType.BackToMenu:
                CloseSettings();
                break;
            case ButtonType.MusicToggle:
                OnMusicToggle();
                break;
            case ButtonType.SFXToggle:
                OnSFXToggle();
                break;
        }
    }
    
    #endregion
    
    #region Actions
    
    void OnNewGame()
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionToCutscene());
    }
    
    void OnLoadGame()
    {
        if (isTransitioning) return;
    }
    
    void OnOptions()
    {
        if (isTransitioning || isSettingsOpen) return;
        
        StartCoroutine(OpenSettings());
    }
    
    void OnQuitGame()
    {
        if (isTransitioning) return;
        
        StartCoroutine(QuitGameTransition());
    }
    
    void OnMusicToggle()
    {
        // Xử lý toggle music sẽ được thực hiện bởi SettingsToggle component
    }
    
    void OnSFXToggle()
    {
        // Xử lý toggle sfx sẽ được thực hiện bởi SettingsToggle component
    }
    
    #endregion
    
    #region Settings
    
    IEnumerator OpenSettings()
    {
        isSettingsOpen = true;
        
        // Fade out main menu
        float elapsed = 0f;
        while (elapsed < canvasSwitchDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / canvasSwitchDuration;

            if (mainMenuCanvasGroup != null)
                mainMenuCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

            yield return null;
        }
        
        if (mainMenuObject != null)
        {
            mainMenuObject.SetActive(false);
        }
        
        // Fade in settings
        if (settingsObject != null)
        {
            settingsObject.SetActive(true);

            elapsed = 0f;
            while (elapsed < canvasSwitchDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / canvasSwitchDuration;
                settingsCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
                yield return null;
            }

            settingsCanvasGroup.alpha = 1f;
        }
    }
    
    public void CloseSettings()
    {
        if (!isSettingsOpen) return;
        StartCoroutine(CloseSettingsCoroutine());
    }
    
    IEnumerator CloseSettingsCoroutine()
    {
        // Fade out settings
        float elapsed = 0f;
        while (elapsed < canvasSwitchDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / canvasSwitchDuration;

            if (settingsCanvasGroup != null)
                settingsCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

            yield return null;
        }
        
        if (settingsObject != null)
        {
            settingsObject.SetActive(false);
        }
        
        // Fade in main menu
        if (mainMenuObject != null && mainMenuCanvasGroup != null)
        {
            mainMenuObject.SetActive(true);

            elapsed = 0f;
            while (elapsed < canvasSwitchDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / canvasSwitchDuration;
                mainMenuCanvasGroup.alpha = Mathf.Lerp(0f, 1f, t);
                yield return null;
            }

            mainMenuCanvasGroup.alpha = 1f;
        }
        
        isSettingsOpen = false;
    }
    
    #endregion
    
    #region Scene Transitions
    
    IEnumerator TransitionToCutscene()
    {
        isTransitioning = true;
        yield return StartCoroutine(FadeOutMenu());
        
        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadScene(cutsceneSceneName);
        else
            SceneManager.LoadScene(cutsceneSceneName);
    }

    
    IEnumerator FadeOutMenu()
    {
        float elapsed = 0f;
        float duration = 1f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            if (mainMenuCanvasGroup != null) 
                mainMenuCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
            
            yield return null;
        }
    }
    
    IEnumerator QuitGameTransition()
    {
        isTransitioning = true;
        yield return StartCoroutine(FadeOutMenu());
        
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
    
    #endregion
}
