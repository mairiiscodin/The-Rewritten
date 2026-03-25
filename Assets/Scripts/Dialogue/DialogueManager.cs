using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject      _dialogueRoot;
    [SerializeField] private Image           _panelImage;
    [SerializeField] private Image           _portraitImage;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _dialogueText;
    [SerializeField] private GameObject      _nextIndicator;

    [Header("Timing")]
    [Tooltip("Giây chờ trước khi panel hiện (0 = ngay lập tức).")]
    [Range(0f, 2f)]  public float showDelay       = 0f;
    [Tooltip("Giây/ký tự khi gõ. 0.03 nhanh — 0.08 vừa — 0.15 chậm.")]
    [Range(0.01f, 0.2f)] public float typewriterSpeed = 0.05f;

    [Header("Paper Shake (mỗi ký tự rung độc lập)")]
    [Tooltip("Biên độ rung mỗi ký tự (đơn vị TMP). 0 = tắt.")]
    [Range(0f, 3f)]  public float shakeAmount = 0.4f;
    [Tooltip("Số lần cập nhật rung/giây.")]
    [Range(5f, 60f)] public float shakeSpeed  = 20f;

    // ── State ─────────────────────────────────────────────────────────────────
    private DialogueSequence _seq;
    private int              _idx;
    private bool             _isTyping;
    private bool             _ready;
    private float            _inputCooldown;
    private Coroutine        _typeCoroutine;
    private Coroutine        _blinkCoroutine;
    private Coroutine        _shakeCoroutine;
    private System.Action    _onComplete;

    public bool IsShowing { get; private set; }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        HideAll();
        _ready = true;
    }

    void Update()
    {
        if (!IsShowing) return;

        if (_inputCooldown > 0f)
        {
            _inputCooldown -= Time.deltaTime;
            return;
        }

        bool advance = (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                    || (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                    || (Mouse.current    != null && Mouse.current.leftButton.wasPressedThisFrame);

        if (advance) Advance();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void StartDialogue(DialogueSequence seq, System.Action onComplete = null)
    {
        if (!_ready) { StartCoroutine(DelayStart(seq, onComplete, 0)); return; }

        if (_dialogueRoot == null)
        {
            Debug.LogError("[DialogueManager] _dialogueRoot chưa gán trong Inspector!");
            onComplete?.Invoke(); return;
        }
        if (_dialogueText == null)
        {
            Debug.LogError("[DialogueManager] _dialogueText chưa gán trong Inspector!");
            onComplete?.Invoke(); return;
        }
        if (seq == null || seq.lines.Count == 0) { onComplete?.Invoke(); return; }

        _seq        = seq;
        _idx        = 0;
        _onComplete = onComplete;
        IsShowing   = true;

        if (showDelay > 0) StartCoroutine(DelayStart(seq, onComplete, showDelay));
        else               Show();
    }

    public void ForceStopDialogue(bool invokeCallback = false)
    {
        if (_typeCoroutine != null)
        {
            StopCoroutine(_typeCoroutine);
            _typeCoroutine = null;
        }

        if (_blinkCoroutine != null)
        {
            StopCoroutine(_blinkCoroutine);
            _blinkCoroutine = null;
        }

        StopShake();
        IsShowing = false;
        _isTyping = false;
        _seq = null;
        _idx = 0;

        HideAll();

        var cb = _onComplete;
        _onComplete = null;
        if (invokeCallback)
            cb?.Invoke();
    }

    /// <summary>
    /// Hiển thị nhanh 1 dòng gợi ý (hint) chỉ bằng text thuần — không cần DialogueSequence asset.
    /// Dùng để báo lỗi in-game, ví dụ: cảnh báo xếp chữ bị mấp mé.
    /// Hint sẽ bị bỏ qua nếu DialogueManager đang bận hiển thị dialogue khác.
    /// </summary>
    /// <param name="text">Nội dung cần hiển thị.</param>
    /// <param name="characterName">Tên nhân vật (tuỳ chọn, để trống nếu không cần).</param>
    /// <param name="onComplete">Callback khi người chơi bấm Next/Enter.</param>
    public void ShowHint(string text, string characterName = "", System.Action onComplete = null)
    {
        if (IsShowing)
        {
            onComplete?.Invoke();
            return;
        }

        // Tạo DialogueSequence tạm thời từ code (không lưu thành asset)
        var tempSeq = ScriptableObject.CreateInstance<DialogueSequence>();
        tempSeq.lines.Add(new DialogueSequence.DialogueLine
        {
            text           = text,
            characterName  = characterName,
            portraitImage  = null,
            dialoguePanel  = null,
            enablePaperShake = true,
        });

        StartDialogue(tempSeq, () =>
        {
            Destroy(tempSeq); // dọn dẹp object tạm
            onComplete?.Invoke();
        });
    }

    // ── Internal ──────────────────────────────────────────────────────────────

    private IEnumerator DelayStart(DialogueSequence seq, System.Action onComplete, float delay)
    {
        if (!_ready) yield return null;
        else         yield return new WaitForSeconds(delay);
        _seq = seq; _idx = 0; _onComplete = onComplete; IsShowing = true;
        Show();
    }

    private void Show()
    {
        _inputCooldown = 0.2f;
        _dialogueRoot.SetActive(true);
        ShowLine(0);
    }

    private void HideAll()
    {
        if (_dialogueRoot  != null) _dialogueRoot.SetActive(false);
        if (_nextIndicator != null) _nextIndicator.SetActive(false);
    }

    private void ShowLine(int i)
    {
        var line = _seq.lines[i];

        if (_panelImage    != null) _panelImage.sprite    = line.dialoguePanel;
        if (_portraitImage != null)
        {
            _portraitImage.sprite  = line.portraitImage;
            _portraitImage.enabled = line.portraitImage != null;
        }
        if (_nameText != null) _nameText.text = line.characterName;

        if (_nextIndicator  != null) _nextIndicator.SetActive(false);
        if (_typeCoroutine  != null) StopCoroutine(_typeCoroutine);
        if (_blinkCoroutine != null) { StopCoroutine(_blinkCoroutine); _blinkCoroutine = null; }

        // Bật / tắt paper shake theo setting của từng dòng
        StopShake();
        if (line.enablePaperShake && shakeAmount > 0)
            _shakeCoroutine = StartCoroutine(PaperShake());

        _typeCoroutine = StartCoroutine(Typewrite(line.text));
    }

    private void Advance()
    {
        if (_isTyping)
        {
            StopCoroutine(_typeCoroutine);
            _isTyping          = false;
            _dialogueText.text = _seq.lines[_idx].text;
            ShowIndicator();
            return;
        }
        _idx++;
        if (_idx >= _seq.lines.Count) End();
        else ShowLine(_idx);
    }

    private void End()
    {
        IsShowing = false;
        if (_typeCoroutine  != null) StopCoroutine(_typeCoroutine);
        if (_blinkCoroutine != null) StopCoroutine(_blinkCoroutine);
        StopShake();
        HideAll();
        var cb      = _onComplete;
        _onComplete = null;
        cb?.Invoke();
    }

    // ── Typewriter ────────────────────────────────────────────────────────────

    private IEnumerator Typewrite(string text)
    {
        _isTyping          = true;
        _dialogueText.text = "";
        foreach (char c in text)
        {
            _dialogueText.text += c;
            yield return new WaitForSeconds(typewriterSpeed);
        }
        _isTyping = false;
        ShowIndicator();
    }

    // ── Paper Shake (TMP vertex per-character) ────────────────────────────────

    /// <summary>
    /// Rung từng ký tự độc lập bằng cách dịch chuyển 4 vertex của mỗi character
    /// trực tiếp trong TMP mesh. ForceMeshUpdate() reset về vị trí gốc mỗi vòng
    /// trước khi áp offset ngẫu nhiên → mỗi frame mỗi chữ lại có vị trí rung mới.
    /// </summary>
    private IEnumerator PaperShake()
    {
        float interval = 1f / shakeSpeed;

        while (true)
        {
            _dialogueText.ForceMeshUpdate();    // Reset vertices về vị trí text gốc

            TMP_TextInfo textInfo = _dialogueText.textInfo;

            for (int charIdx = 0; charIdx < textInfo.characterCount; charIdx++)
            {
                TMP_CharacterInfo charInfo = textInfo.characterInfo[charIdx];
                if (!charInfo.isVisible) continue;

                int mIdx = charInfo.materialReferenceIndex;
                int vIdx = charInfo.vertexIndex;

                // Offset ngẫu nhiên riêng cho từng ký tự
                Vector3 offset = new Vector3(
                    Random.Range(-shakeAmount, shakeAmount),
                    Random.Range(-shakeAmount, shakeAmount), 0f);

                Vector3[] verts = textInfo.meshInfo[mIdx].vertices;
                verts[vIdx + 0] += offset;
                verts[vIdx + 1] += offset;
                verts[vIdx + 2] += offset;
                verts[vIdx + 3] += offset;
            }

            // Áp dụng thay đổi vertex lên mesh
            _dialogueText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);

            yield return new WaitForSeconds(interval);
        }
    }

    private void StopShake()
    {
        if (_shakeCoroutine != null)
        {
            StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = null;
        }
        // Reset mesh về trạng thái sạch
        if (_dialogueText != null)
            _dialogueText.ForceMeshUpdate();
    }

    // ── Next Indicator Blink ──────────────────────────────────────────────────

    private void ShowIndicator()
    {
        if (_nextIndicator == null) return;
        _nextIndicator.SetActive(true);
        if (_blinkCoroutine != null) StopCoroutine(_blinkCoroutine);
        _blinkCoroutine = StartCoroutine(Blink());
    }

    private IEnumerator Blink()
    {
        var g = _nextIndicator.GetComponent<Graphic>();
        if (g == null) yield break;
        Color orig = g.color;
        while (true)
        {
            float t = 0f;
            while (t < 0.6f)
            {
                t     += Time.deltaTime;
                Color c = orig;
                c.a     = Mathf.Lerp(0.3f, 1f, Mathf.PingPong(t * 3.3f, 1f));
                g.color = c;
                yield return null;
            }
        }
    }
}
