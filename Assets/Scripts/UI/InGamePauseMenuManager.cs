using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class InGamePauseMenuManager : MonoBehaviour
{
    [Header("Pause Trigger")]
    public bool allowPauseHotkey = true;
    public Key pauseKey = Key.Escape;

    [Header("Pause Menu")]
    [FormerlySerializedAs("pauseMenuRoot")]
    [Tooltip("Kéo object cha full menu pause (nền + toàn bộ buttons).")]
    public GameObject pauseMenuContainer;

    [Tooltip("Field cũ, có thể để trống nếu đã dùng pauseMenuContainer.")]
    public GameObject pauseMenuRoot;

    [Tooltip("Nút Pause riêng (HUD). Script sẽ luôn giữ nút này hiển thị.")]
    public GameObject pauseButtonRoot;

    [Tooltip("Ẩn nút Pause khi menu pause đang mở.")]
    public bool hidePauseButtonWhilePaused = false;

    [Header("Pause Menu Animation")]
    [Tooltip("Hiện menu pause từ từ thay vì bật đột ngột.")]
    public bool fadeInPauseMenu = true;

    [Tooltip("Thời gian fade in menu pause (giây).")]
    [Range(0f, 1.5f)]
    public float pauseMenuFadeDuration = 0.2f;

    [Header("Main Menu")]
    public string mainMenuSceneName = "MainMenu";
    public bool useSceneTransition = true;

    [Header("Behavior")]
    public bool pauseTimeScale = true;
    public bool lockGameplayInputWhilePaused = true;

    private bool _isPaused;
    private bool _isTransitioning;
    private float _timeScaleBeforePause = 1f;
    private bool _inputWasEnabledBeforePause = true;
    private Coroutine _menuFadeCoroutine;

    private void Start()
    {
        SetPauseMenuVisible(false);
        SetPauseButtonVisible(true);
    }

    private void Update()
    {
        if (_isTransitioning)
            return;

        if (SceneManager.GetActiveScene().name == mainMenuSceneName)
            return;

        // Pause menu chi duoc mo qua nut UI (OnPauseButtonClicked),
        // khong con mo bang phim tat.
    }

    public void TogglePauseMenu()
    {
        if (_isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (_isPaused)
            return;

        _isPaused = true;
        _timeScaleBeforePause = Time.timeScale;

        if (lockGameplayInputWhilePaused && InputHandler.Instance != null)
        {
            _inputWasEnabledBeforePause = InputHandler.Instance.inputEnabled;
            InputHandler.Instance.DisableInput();
        }

        if (pauseTimeScale)
            Time.timeScale = 0f;

        ShowPauseMenu();
        SetPauseButtonVisible(!hidePauseButtonWhilePaused);
    }

    public void ResumeGame()
    {
        if (!_isPaused)
            return;

        RestoreGameplayState();

        HidePauseMenuImmediate();
        SetPauseButtonVisible(true);

        _isPaused = false;
    }

    public void GoToMainMenu()
    {
        if (_isTransitioning)
            return;

        _isTransitioning = true;
        StartCoroutine(GoToMainMenuCoroutine());
    }

    private IEnumerator GoToMainMenuCoroutine()
    {
        CleanupBeforeMainMenuLoad();
        RestoreGameplayState();
        Time.timeScale = 1f;

        yield return null;

        if (useSceneTransition && SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadScene(mainMenuSceneName);
        else
            SceneManager.LoadScene(mainMenuSceneName);
    }

    private void CleanupBeforeMainMenuLoad()
    {
        if (DialogueManager.Instance != null)
            DialogueManager.Instance.ForceStopDialogue();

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

    public void OnPauseButtonClicked()
    {
        TogglePauseMenu();
    }

    public void OnExitButtonClicked()
    {
        ResumeGame();
    }

    private void RestoreGameplayState()
    {
        Time.timeScale = _timeScaleBeforePause;

        if (InputHandler.Instance != null)
        {
            if (_inputWasEnabledBeforePause)
                InputHandler.Instance.EnableInput();
            else
                InputHandler.Instance.DisableInput();
        }
    }

    private void OnDisable()
    {
        if (_isPaused)
            RestoreGameplayState();

        HidePauseMenuImmediate();
        SetPauseButtonVisible(true);
        _isPaused = false;
    }

    private void ShowPauseMenu()
    {
        GameObject root = GetPauseMenuRoot();
        if (root == pauseButtonRoot && root != null)
        {
            Debug.LogWarning("[InGamePauseMenuManager] pauseMenuContainer đang trùng pauseButtonRoot. Hãy tách nút Pause ra ngoài menu để tránh bị ẩn.");
            return;
        }

        if (root == null)
            return;

        if (_menuFadeCoroutine != null)
        {
            StopCoroutine(_menuFadeCoroutine);
            _menuFadeCoroutine = null;
        }

        if (!fadeInPauseMenu || pauseMenuFadeDuration <= 0f)
        {
            root.SetActive(true);
            CanvasGroup cg = GetOrAddCanvasGroup(root);
            cg.alpha = 1f;
            cg.blocksRaycasts = true;
            cg.interactable = true;
            return;
        }

        _menuFadeCoroutine = StartCoroutine(FadeInPauseMenuRoutine(root));
    }

    private IEnumerator FadeInPauseMenuRoutine(GameObject root)
    {
        root.SetActive(true);
        CanvasGroup cg = GetOrAddCanvasGroup(root);
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, pauseMenuFadeDuration);
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        cg.alpha = 1f;
        cg.blocksRaycasts = true;
        cg.interactable = true;
        _menuFadeCoroutine = null;
    }

    private void HidePauseMenuImmediate()
    {
        if (_menuFadeCoroutine != null)
        {
            StopCoroutine(_menuFadeCoroutine);
            _menuFadeCoroutine = null;
        }

        SetPauseMenuVisible(false);
    }

    private CanvasGroup GetOrAddCanvasGroup(GameObject root)
    {
        CanvasGroup cg = root.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = root.AddComponent<CanvasGroup>();
        return cg;
    }

    private void SetPauseMenuVisible(bool visible)
    {
        GameObject root = GetPauseMenuRoot();
        if (root == pauseButtonRoot && root != null)
        {
            Debug.LogWarning("[InGamePauseMenuManager] pauseMenuContainer đang trùng pauseButtonRoot. Hãy tách nút Pause ra ngoài menu để tránh bị ẩn.");
            return;
        }

        if (root != null)
            root.SetActive(visible);
    }

    private GameObject GetPauseMenuRoot()
    {
        if (pauseMenuContainer != null)
            return pauseMenuContainer;

        return pauseMenuRoot;
    }

    private void SetPauseButtonVisible(bool visible)
    {
        if (pauseButtonRoot != null)
            pauseButtonRoot.SetActive(visible);
    }
}
