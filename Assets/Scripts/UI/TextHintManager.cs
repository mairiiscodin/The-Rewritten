using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// TextHintManager — Quản lý hiển thị/ẩn các khối văn bản (isText = true) trong scene.
///
/// Luồng hoạt động:
///   Nhấn T lần 1 → Fade In  → khối chữ hiện (giữ mãi)
///   Nhấn T lần 2 → Fade Out → khối chữ ẩn
///   (Toggle, không tự ẩn sau bao lâu)
///
/// Cách thiết lập:
///   - Đặt script này vào bất kỳ GameObject nào trong scene (VD: cùng object với GameManager).
///   - requireKeyToShow = true  → nhấn phím showKey (mặc định T) để toggle.
///   - requireKeyToShow = false → tự động hiện khi scene bắt đầu.
///
/// Khóa bởi Dialogue (tùy chọn):
///   - Gán requireDialogueFirst = true và kéo DialogueTrigger vào gateDialogue.
///   - Phím T sẽ bị khóa cho đến khi người chơi đọc xong hội thoại đó.
/// </summary>
public class TextHintManager : MonoBehaviour
{
    public static TextHintManager Instance { get; private set; }

    // ═══════════════════════════════════════════════════════════════════
    //  CÀI ĐẶT — có thể chỉnh trong Inspector
    // ═══════════════════════════════════════════════════════════════════

    [Header("Điều kiện kích hoạt")]
    [Tooltip(
        "BẬT  → Phải nhấn phím 'showKey' mới toggle text blocks.\n" +
        "TẮT  → Tự động hiện khi scene bắt đầu (bỏ qua phím)."
    )]
    public bool requireKeyToShow = true;

    [Tooltip("Phím người chơi nhấn để toggle (mặc định: T).")]
    public Key showKey = Key.T;

    // ─── Khóa bởi Dialogue ────────────────────────────────────────────────────
    [Header("Khóa bởi Dialogue (tùy chọn)")]
    [Tooltip(
        "BẬT  → Phím T bị khóa cho đến khi người chơi hoàn thành hội thoại ở 'gateDialogue'.\n" +
        "TẮT  → Phím T hoạt động bình thường ngay từ đầu."
    )]
    public bool requireDialogueFirst = false;

    [Tooltip(
        "DialogueTrigger mà người chơi phải hoàn thành trước khi bấm T.\n" +
        "Kéo GameObject chứa DialogueTrigger từ Hierarchy vào đây.\n" +
        "Chỉ có tác dụng khi requireDialogueFirst = true."
    )]
    public DialogueTrigger gateDialogue;

    [Tooltip(
        "BẬT  → Tự động ẩn khối DialogueTrigger sau khi người chơi hoàn thành hội thoại.\n" +
        "TẮT  → Khối DialogueTrigger giữ nguyên.\n" +
        "Lưu ý: nếu DialogueTrigger đã tích 'hideAfterDialogue' sẵn thì ô này không cần thiết."
    )]
    public bool hideGateAfterDialogue = true;

    [Header("Thời gian Fade (giây)")]
    [Tooltip("Thời gian mờ dần xuất hiện khi nhấn T lần 1.")]
    public float fadeInDuration = 0.4f;

    [Tooltip("Thời gian mờ dần biến mất khi nhấn T lần 2.")]
    public float fadeOutDuration = 0.3f;

    [Header("Trạng thái ban đầu")]
    [Tooltip(
        "BẬT  → Text blocks hiện ngay khi scene bắt đầu (không chạy animation).\n" +
        "TẮT  → Text blocks ẩn ban đầu, chờ được kích hoạt."
    )]
    public bool startVisible = false;

    // ═══════════════════════════════════════════════════════════════════
    //  INTERNAL STATE
    // ═══════════════════════════════════════════════════════════════════

    private readonly List<Entity>          _textEntities = new List<Entity>();
    private readonly List<SpriteRenderer>  _renderers    = new List<SpriteRenderer>();

    /// <summary>
    /// true = khối chữ đang HIỆN (hoặc đang fade vào).
    /// false = khối chữ đang ẨN (hoặc đang fade ra).
    /// Dùng để quyết định toggle khi nhấn T.
    /// </summary>
    private bool _isVisible       = false;
    private bool _isAnimating     = false;
    private bool _dialogueUnlocked = false;
    private Coroutine _activeCoroutine;

    // ═══════════════════════════════════════════════════════════════════
    //  LIFECYCLE
    // ═══════════════════════════════════════════════════════════════════

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(this); return; }

        // Ẩn sprite NGAY trong Awake — trước khi frame đầu tiên render
        // → người chơi KHÔNG BAO GIỜ thấy text flash lên dù 1 frame
        if (!startVisible)
            HideSpritesImmediate();
    }

    void Start()
    {
        SetupDialogueGate();

        // Chờ 1 frame để tất cả Entity.Start() chạy xong
        StartCoroutine(InitAfterFrame());
    }

    void OnDestroy()
    {
        TeardownDialogueGate();
    }

    // ─── Ẩn sprite + vật lý ngay trong Awake (trước frame đầu) ──────────────
    private void HideSpritesImmediate()
    {
        var entities = FindObjectsByType<Entity>(FindObjectsSortMode.None);
        foreach (var e in entities)
        {
            if (e == null || !e.isText) continue;

            // Ẩn sprite
            var sr = e.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                Color c = sr.color;
                sr.color = new Color(c.r, c.g, c.b, 0f);
            }

            // Tắt vật lý: player đi xuyên qua được khi block ẩn.
            // isText VẪN = true → ParseRules() vẫn đọc luật bình thường.
            e.isTextPhysicsOn = false;
        }
    }

    private IEnumerator InitAfterFrame()
    {
        yield return null; // Chờ 1 frame → tất cả Entity.Start() chạy xong

        CacheTextEntities();

        if (startVisible)
        {
            ApplyAlpha(1f);
            ApplyPhysics(true);
            _isVisible = true;
        }
        else
        {
            ApplyAlpha(0f);
            ApplyPhysics(false);
            _isVisible = false;
        }

        // Nếu không cần phím → hiện ngay khi start
        if (!requireKeyToShow)
            TriggerShow();
    }

    void Update()
    {
        if (!requireKeyToShow) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (!keyboard[showKey].wasPressedThisFrame) return;

        // Kiểm tra khóa dialogue
        if (requireDialogueFirst && !_dialogueUnlocked)
        {
            return;
        }

        // Toggle: nếu đang hiện (hoặc fade vào) → ẩn; ngược lại → hiện
        if (_isVisible)
            TriggerHide();
        else
            TriggerShow();
    }

    // ═══════════════════════════════════════════════════════════════════
    //  DIALOGUE GATE — Subscribe / Unsubscribe event
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Đăng ký lắng nghe event OnCompleted của gateDialogue.
    /// Chỉ chạy nếu requireDialogueFirst = true và gateDialogue đã được gán.
    /// </summary>
    private void SetupDialogueGate()
    {
        if (!requireDialogueFirst) return;

        if (gateDialogue == null)
        {
            Debug.LogWarning("[TextHintManager] requireDialogueFirst = true " +
                             "nhưng chưa gán gateDialogue! Phím T sẽ bị khóa vĩnh viễn.");
            return;
        }

        gateDialogue.OnCompleted += OnGateDialogueCompleted;
    }

    /// <summary>
    /// Hủy đăng ký event khi TextHintManager bị destroy (tránh memory leak).
    /// </summary>
    private void TeardownDialogueGate()
    {
        if (gateDialogue != null)
            gateDialogue.OnCompleted -= OnGateDialogueCompleted;
    }

    /// <summary>
    /// Callback: gateDialogue vừa hoàn thành → mở khóa phím T.
    /// </summary>
    private void OnGateDialogueCompleted()
    {
        _dialogueUnlocked = true;

        // Chỉ tự ẩn nếu DialogueTrigger.hideAfterDialogue = false.
        // Nếu hideAfterDialogue = true, coroutine FadeAndHide đang chạy trong DialogueTrigger;
        // gọi SetActive(false) ngay lúc này sẽ crash coroutine đó!
        bool triggerSelfHiding = gateDialogue != null && gateDialogue.hideAfterDialogue;
        if (hideGateAfterDialogue && !triggerSelfHiding
            && gateDialogue != null && gateDialogue.gameObject.activeSelf)
        {
            gateDialogue.gameObject.SetActive(false);
        }

        TeardownDialogueGate();
    }

    // ═══════════════════════════════════════════════════════════════════
    //  PUBLIC API
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Bật hiển thị text blocks với hiệu ứng Fade In.
    /// An toàn khi gọi giữa chừng — sẽ ngắt fade-out đang chạy và đảo chiều.
    /// </summary>
    public void TriggerShow()
    {
        _isVisible = true; // Đánh dấu ngay để toggle tiếp theo là Hide

        if (_activeCoroutine != null)
            StopCoroutine(_activeCoroutine);

        // Bật vật lý TRƯỚC khi fade → player bị block đúng lúc block hiện ra
        ApplyPhysics(true);

        _activeCoroutine = StartCoroutine(FadeAlpha(GetCurrentAlpha(), 1f, fadeInDuration));
    }

    /// <summary>
    /// Ẩn text blocks với hiệu ứng Fade Out.
    /// An toàn khi gọi giữa chừng — sẽ ngắt fade-in đang chạy và đảo chiều.
    /// </summary>
    public void TriggerHide()
    {
        _isVisible = false; // Đánh dấu ngay để toggle tiếp theo là Show

        if (_activeCoroutine != null)
            StopCoroutine(_activeCoroutine);

        _activeCoroutine = StartCoroutine(HideSequence());
    }

    // ═══════════════════════════════════════════════════════════════════
    //  COROUTINES
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Fade out từ alpha hiện tại → 0, rồi tắt vật lý.
    /// Chờ fade xong mới tắt physics để player không "xuyên qua" block đang còn thấy.
    /// </summary>
    private IEnumerator HideSequence()
    {
        _isAnimating = true;

        yield return StartCoroutine(FadeAlpha(GetCurrentAlpha(), 0f, fadeOutDuration));

        ApplyAlpha(0f);       // Đảm bảo alpha = 0 chính xác
        ApplyPhysics(false);  // Tắt vật lý SAU khi đã fade xong

        _isAnimating = false;
    }

    // ═══════════════════════════════════════════════════════════════════
    //  HELPERS
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>Cache toàn bộ text entities từ scene.</summary>
    private void CacheTextEntities()
    {
        _textEntities.Clear();
        _renderers.Clear();

        var allEntities = FindObjectsByType<Entity>(FindObjectsSortMode.None);
        int count = 0;

        foreach (var entity in allEntities)
        {
            if (entity == null || !entity.isText) continue;

            _textEntities.Add(entity);
            _renderers.Add(entity.GetComponent<SpriteRenderer>());
            count++;
        }
    }

    /// <summary>Lerp alpha từ from → to trong duration giây.</summary>
    private IEnumerator FadeAlpha(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            ApplyAlpha(to);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            ApplyAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        ApplyAlpha(to);
    }

    /// <summary>Set alpha cho tất cả SpriteRenderer của text entities.</summary>
    private void ApplyAlpha(float alpha)
    {
        for (int i = 0; i < _textEntities.Count; i++)
        {
            if (_textEntities[i] == null) continue;
            if (i >= _renderers.Count || _renderers[i] == null) continue;

            Color c = _renderers[i].color;
            _renderers[i].color = new Color(c.r, c.g, c.b, alpha);
        }
    }

    /// <summary>Lấy alpha hiện tại của renderer đầu tiên tìm được.</summary>
    private float GetCurrentAlpha()
    {
        for (int i = 0; i < _renderers.Count; i++)
        {
            if (_renderers[i] != null) return _renderers[i].color.a;
        }
        return 0f;
    }

    /// <summary>
    /// Bật/tắt vật lý của text entities.
    ///
    /// ✔ DESIGN NOTE (tại sao dùng isTextPhysicsOn thay vì isText):
    ///   isText = true        → ParseRules() đọc block để tạo luật (LUÔN true).
    ///   isTextPhysicsOn = true  → block chặn đường, có thể bị đẩy (đang hiện).
    ///   isTextPhysicsOn = false → đi xuyên qua được, không bị đẩy  (đang ẩn).
    ///
    ///   Tách riêng = luật game vẫn chạy kể cả khi block đang ẩn dần.
    /// </summary>
    private void ApplyPhysics(bool enabled)
    {
        foreach (var entity in _textEntities)
        {
            if (entity == null) continue;
            // Chỉ đặt isTextPhysicsOn, giữ nguyên isText = true
            // → ParseRules() vẫn thấy block và áp dụng luật bình thường
            entity.isTextPhysicsOn = enabled;
        }

        // Báo MovementController rebuild cache vì vật lý thay đổi
        if (MovementController.Instance != null)
            MovementController.Instance.InvalidateCache();

        // ParseRules cần gọi để SyncRulesToEntities() cập nhật isStop/isPush
        if (GameManager.Instance != null)
            GameManager.Instance.ParseRules();
    }
}
