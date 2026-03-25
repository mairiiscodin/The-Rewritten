using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// SceneTransitionManager - Quản lý hiệu ứng Fade đen khi chuyển scene.
///
/// Đặc điểm:
///   - DontDestroyOnLoad: tồn tại xuyên suốt toàn bộ game (chỉ cần đặt vào scene đầu tiên).
///   - Tự tạo nếu chưa có (qua SceneTransition static class).
///   - Luồng: FadeOut (đen dần) → LoadScene → FadeIn (sáng dần).
///
/// Cách dùng từ bất kỳ script nào:
///   SceneTransition.Load("TenScene");   // chuyển scene theo tên + fade
///   SceneTransition.Load(2);            // chuyển scene theo Build Index + fade
///   SceneTransition.Reload();           // reload scene hiện tại + fade
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Thời gian Fade")]
    [Tooltip("Giây để màn hình sáng dần từ đen về bình thường (sau khi scene load xong)")]
    [Range(0.1f, 5f)]
    public float fadeInDuration = 1.0f;

    [Tooltip("Giây để màn hình tối dần về đen (trước khi load scene mới)")]
    [Range(0.1f, 5f)]
    public float fadeOutDuration = 0.6f;

    [Tooltip("Đường cong tốc độ fade — EaseInOut cho cảm giác mượt mà")]
    public AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Màu Fade")]
    [Tooltip("Màu overlay khi fade (thường là đen)")]
    public Color fadeColor = Color.black;

    // ─── Internal ────────────────────────────────────────────────────────────
    private Canvas _fadeCanvas;
    private Image  _fadeImage;
    private bool   _isTransitioning = false;
    private System.Action _onSceneLoadedCallback;

    // =========================================================================
    //  Unity Lifecycle
    // =========================================================================

    void Awake()
    {
        // Singleton: hủy bản sao nếu đã có instance
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);      // Tồn tại xuyên scene

        SetupFadeOverlay();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // =========================================================================
    //  Khởi tạo Overlay
    // =========================================================================

    /// <summary>
    /// Tạo Canvas + Image overlay đúng cách:
    ///   - Canvas trên 1 GameObject (con của Manager)
    ///   - Image trên 1 GameObject RIÊNG là CON của Canvas
    ///   → Đây là cấu trúc Unity UI bắt buộc để Image render được.
    /// </summary>
    private void SetupFadeOverlay()
    {
        if (_fadeCanvas != null) return;

        // --- Tạo GameObject chứa Canvas ---
        GameObject canvasGO = new GameObject("[FadeCanvas]");
        canvasGO.transform.SetParent(transform, false);

        _fadeCanvas = canvasGO.AddComponent<Canvas>();
        _fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _fadeCanvas.sortingOrder = 9999;    // Luôn hiển thị trên cùng

        // CanvasScaler để tỉ lệ đúng trên mọi độ phân giải
        canvasGO.AddComponent<CanvasScaler>();

        // --- Tạo GameObject chứa Image (CON của Canvas) ---
        // Đây là bước quan trọng: Image PHẢI là child của Canvas mới render được!
        GameObject imageGO = new GameObject("[FadeImage]");
        imageGO.transform.SetParent(canvasGO.transform, false);

        _fadeImage = imageGO.AddComponent<Image>();
        _fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        _fadeImage.raycastTarget = false;   // Không chặn click chuột khi fade

        // Kéo giãn toàn màn hình bằng cách set anchor 4 góc
        RectTransform rt = imageGO.GetComponent<RectTransform>();
        rt.anchorMin        = Vector2.zero;
        rt.anchorMax        = Vector2.one;
        rt.sizeDelta        = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        // Bắt đầu ở trạng thái ẩn
        canvasGO.SetActive(false);
    }

    // =========================================================================
    //  Scene Load Callback
    // =========================================================================

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Sau khi scene mới load xong → chạy FadeIn (sáng dần)
        if (!_isTransitioning)
        {
            StartCoroutine(FadeIn());
        }

        _onSceneLoadedCallback?.Invoke();
        _onSceneLoadedCallback = null;
    }

    // =========================================================================
    //  Public API
    // =========================================================================

    /// <summary>Chuyển scene theo tên với hiệu ứng fade.</summary>
    public void LoadScene(string sceneName, System.Action callback = null)
    {
        if (_isTransitioning) return;
        _onSceneLoadedCallback = callback;
        StartCoroutine(TransitionToScene(sceneName));
    }

    /// <summary>Chuyển scene theo Build Index với hiệu ứng fade.</summary>
    public void LoadScene(int sceneIndex, System.Action callback = null)
    {
        if (_isTransitioning) return;
        _onSceneLoadedCallback = callback;
        StartCoroutine(TransitionToScene(sceneIndex));
    }

    /// <summary>Reload scene hiện tại với hiệu ứng fade.</summary>
    public void ReloadScene(System.Action callback = null)
    {
        LoadScene(SceneManager.GetActiveScene().name, callback);
    }

    // =========================================================================
    //  Coroutines nội bộ
    // =========================================================================

    private IEnumerator TransitionToScene(string sceneName)
    {
        _isTransitioning = true;
        yield return StartCoroutine(FadeOut());          // Tối dần → đen hoàn toàn
        SceneManager.LoadScene(sceneName);               // Load scene mới
        _isTransitioning = false;
        // FadeIn sẽ được gọi trong OnSceneLoaded sau khi scene load xong
    }

    private IEnumerator TransitionToScene(int sceneIndex)
    {
        _isTransitioning = true;
        yield return StartCoroutine(FadeOut());
        SceneManager.LoadScene(sceneIndex);
        _isTransitioning = false;
    }

    /// <summary>
    /// FadeOut: màn hình tối dần từ trong suốt về đen hoàn toàn.
    /// Gọi trước khi LoadScene.
    /// </summary>
    private IEnumerator FadeOut()
    {
        _fadeCanvas.gameObject.SetActive(true);

        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = fadeCurve.Evaluate(Mathf.Clamp01(elapsed / fadeOutDuration));

            Color c = fadeColor;
            c.a = Mathf.Lerp(0f, 1f, t);   // Alpha: 0 → 1
            _fadeImage.color = c;

            yield return null;
        }

        // Đảm bảo hoàn toàn đen sau vòng lặp
        _fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 1f);
    }

    /// <summary>
    /// FadeIn: màn hình sáng dần từ đen hoàn toàn về trong suốt.
    /// Gọi sau khi scene mới đã load xong.
    /// </summary>
    private IEnumerator FadeIn()
    {
        _fadeCanvas.gameObject.SetActive(true);
        _fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 1f);

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = fadeCurve.Evaluate(Mathf.Clamp01(elapsed / fadeInDuration));

            Color c = fadeColor;
            c.a = Mathf.Lerp(1f, 0f, t);   // Alpha: 1 → 0
            _fadeImage.color = c;

            yield return null;
        }

        // Đảm bảo hoàn toàn trong suốt sau vòng lặp
        _fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        _fadeCanvas.gameObject.SetActive(false);
    }
}

// =============================================================================
//  SceneTransition — Static helper: gọi từ bất kỳ đâu, không cần reference
// =============================================================================

/// <summary>
/// Static helper để gọi chuyển scene từ bất kỳ script nào mà không cần reference.
///
/// Ví dụ:
///   SceneTransition.Load("Level2");
///   SceneTransition.Load(3);
///   SceneTransition.Reload();
///
/// Nếu SceneTransitionManager chưa tồn tại trong scene, sẽ tự tạo một cái mới
/// với DontDestroyOnLoad để hiệu ứng fade vẫn hoạt động.
/// </summary>
public static class SceneTransition
{
    /// <summary>
    /// Lấy hoặc tự tạo SceneTransitionManager nếu chưa có trong scene.
    /// Đây là kỹ thuật "Lazy Singleton" - tạo khi cần, không cần setup thủ công.
    /// </summary>
    private static SceneTransitionManager GetOrCreate()
    {
        if (SceneTransitionManager.Instance != null)
            return SceneTransitionManager.Instance;

        // Tự tạo mới nếu chưa có - sẽ tự gọi DontDestroyOnLoad trong Awake
        GameObject go = new GameObject("[SceneTransitionManager]");
        return go.AddComponent<SceneTransitionManager>();
    }

    /// <summary>Chuyển scene theo tên với fade đen.</summary>
    public static void Load(string sceneName, System.Action callback = null)
    {
        GetOrCreate().LoadScene(sceneName, callback);
    }

    /// <summary>Chuyển scene theo Build Index với fade đen.</summary>
    public static void Load(int sceneIndex, System.Action callback = null)
    {
        GetOrCreate().LoadScene(sceneIndex, callback);
    }

    /// <summary>Reload scene hiện tại với fade đen.</summary>
    public static void Reload(System.Action callback = null)
    {
        GetOrCreate().ReloadScene(callback);
    }
}
