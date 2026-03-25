using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Minigame ghép 2 hình + điền từ khóa.
/// - Khi đang kéo hình: ẩn ô điền từ.
/// - Khi thả tay: hiện lại ô điền từ.
/// - Điền đúng từ khóa: win và tự ẩn minigame.
/// </summary>
public class MiniGameFish : MonoBehaviour
{
    [System.Serializable]
    public class StageConfig
    {
        [Tooltip("ID màn dùng để gọi OpenMiniGameForStage")]
        public int stageIndex = 0;

        [Tooltip("Root UI của màn này")]
        public GameObject stageRoot;

        [Tooltip("Keyword riêng cho màn này (để trống = dùng keyword truyền vào)")]
        public string keywordOverride = "";
    }

    [Header("UI")]
    [Tooltip("Root của minigame. Nếu để trống sẽ dùng chính GameObject này")]
    public GameObject miniGameRoot;

    [Tooltip("Text (TMP) hiển thị nội dung nhập. Kéo Text (TMP) vào đây")]
    public TextMeshProUGUI wordInputText;

    [Tooltip("Root của cụm ô nhập từ để ẩn/hiện khi kéo hình")]
    public GameObject wordInputRoot;

    [Header("Puzzle Pieces")]
    [Tooltip("Danh sách 2 tấm hình kéo thả")]
    public List<MiniGameFishDraggablePiece> draggablePieces = new List<MiniGameFishDraggablePiece>();

    [Tooltip("Tự tìm MiniGameFishDraggablePiece trong children")]
    public bool autoFindPiecesInChildren = true;

    [Header("Stage")]
    [Tooltip("Danh sách màn mini game (2 màn hoặc nhiều hơn)")]
    public List<StageConfig> stages = new List<StageConfig>();

    [Header("Gameplay")]
    [Tooltip("Từ khóa thắng")]
    public string targetKeyword = "CA";

    [Tooltip("Thời gian chờ trước khi đóng minigame sau khi thắng")]
    public float closeDelayOnWin = 0.15f;

    [Tooltip("Tự chuyển input sang in hoa trước khi so khớp")]
    public bool autoUppercase = true;

    [Tooltip("Khi mở minigame sẽ khóa input game chính")]
    public bool disableMainInputWhileMiniGame = true;

    [Tooltip("Reset vị trí các mảnh kéo thả về vị trí ban đầu khi mở minigame.")]
    public bool resetDraggablePiecesOnOpen = false;

    [Tooltip("Tự mở minigame khi bắt đầu scene để test")]
    public bool openOnStartForTesting = false;

    [Tooltip("Nếu có giá trị thì dùng keyword này khi auto-open")]
    public string testKeywordOverride = "";

    [Tooltip("Thời gian hiện trạng thái sai trước khi reset ô nhập")]
    public float wrongResetDelay = 0.35f;

    [Header("Word Display")]
    [Tooltip("Màu text bình thường")]
    public Color wordNormalColor = Color.white;

    [Tooltip("Màu text khi nhập sai")]
    public Color wordWrongColor = new Color(1f, 0.45f, 0.45f, 1f);

    public System.Action<string> OnMiniGameFishWin;
    public System.Action OnMiniGameFishClosed;

    private bool _isActive;
    private bool _isClosing;
    private int _activeDragCount;
    private TMP_InputField _resolvedInputField;
    private readonly List<char> _typedChars = new List<char>();
    private int _expectedCharCount;
    private Coroutine _wrongRoutine;
    private int _activeStageIndex = -1;

    public bool IsActive => _isActive;

    private void Awake()
    {
        if (miniGameRoot == null)
            miniGameRoot = gameObject;

        if (wordInputText == null)
            wordInputText = GetComponentInChildren<TextMeshProUGUI>(true);

        if (wordInputText != null)
            _resolvedInputField = wordInputText.GetComponentInParent<TMP_InputField>();

        if (wordInputRoot == null)
        {
            if (_resolvedInputField != null)
                wordInputRoot = _resolvedInputField.gameObject;
            else if (wordInputText != null)
                wordInputRoot = wordInputText.gameObject;
        }

        if (_resolvedInputField != null)
        {
            _resolvedInputField.onValueChanged.AddListener(OnInputValueChanged);
            _resolvedInputField.onEndEdit.AddListener(OnInputEndEdit);
        }

        RegisterPieces();
    }

    private void Start()
    {
        if (miniGameRoot != null)
            miniGameRoot.SetActive(openOnStartForTesting);

        if (openOnStartForTesting)
        {
            string keyword = string.IsNullOrWhiteSpace(testKeywordOverride) ? targetKeyword : testKeywordOverride;
            OpenMiniGame(keyword);
        }
    }

    private void OnDestroy()
    {
        if (_resolvedInputField != null)
        {
            _resolvedInputField.onValueChanged.RemoveListener(OnInputValueChanged);
            _resolvedInputField.onEndEdit.RemoveListener(OnInputEndEdit);
        }

        if (_wrongRoutine != null)
            StopCoroutine(_wrongRoutine);
    }

    [ContextMenu("Open MiniGame Fish")]
    public void OpenMiniGame()
    {
        OpenMiniGameForStage(0, targetKeyword);
    }

    public void OpenMiniGame(string keyword)
    {
        OpenMiniGameForStage(0, keyword);
    }

    public void OpenMiniGameForStage(int stageIndex, string keywordOverride = null)
    {
        if (_isActive)
            return;

        _activeStageIndex = stageIndex;

        string resolvedKeyword = ResolveKeywordForStage(stageIndex, keywordOverride);
        if (!string.IsNullOrWhiteSpace(resolvedKeyword))
            targetKeyword = Normalize(resolvedKeyword);

        _isActive = true;
        _isClosing = false;
        _activeDragCount = 0;

        if (_wrongRoutine != null)
        {
            StopCoroutine(_wrongRoutine);
            _wrongRoutine = null;
        }

        RegisterPieces();
        if (resetDraggablePiecesOnOpen)
            ResetPiecesToStart();
        ApplyStageVisibility(stageIndex);
        PrepareMaskedInput();

        if (miniGameRoot != null)
            miniGameRoot.SetActive(true);

        SetWordInputVisible(true);
        RefreshWordDisplay();

        if (disableMainInputWhileMiniGame && InputHandler.Instance != null)
            InputHandler.Instance.DisableInput();
    }

    public void CloseMiniGame()
    {
        if (!_isActive || _isClosing)
            return;

        StartCoroutine(CloseRoutine());
    }

    public void NotifyPieceDragState(bool isDragging)
    {
        if (!_isActive || _isClosing)
            return;

        if (isDragging)
            _activeDragCount++;
        else
            _activeDragCount = Mathf.Max(0, _activeDragCount - 1);

        SetWordInputVisible(_activeDragCount == 0);
    }

    private void OnInputValueChanged(string rawValue)
    {
        TryResolveAnswer(rawValue);
    }

    private void OnInputEndEdit(string rawValue)
    {
        TryResolveAnswer(rawValue);
    }

    private void TryResolveAnswer(string rawValue)
    {
        if (!_isActive || _isClosing)
            return;

        if (_activeDragCount > 0)
            return;

        if (_resolvedInputField != null && !string.IsNullOrEmpty(rawValue))
            SyncTypedCharsFromRawInput(rawValue);

        EvaluateIfComplete();
    }

    private IEnumerator WinRoutine()
    {
        if (_isClosing)
            yield break;

        _isClosing = true;
        OnMiniGameFishWin?.Invoke(targetKeyword);

        if (closeDelayOnWin > 0f)
            yield return new WaitForSeconds(closeDelayOnWin);

        yield return CloseRoutine();
    }

    private IEnumerator CloseRoutine()
    {
        _isClosing = true;

        _activeDragCount = 0;
        SetWordInputVisible(true);
        ClearWordInput();

        if (miniGameRoot != null)
            miniGameRoot.SetActive(false);

        _isActive = false;
        _isClosing = false;
        _activeStageIndex = -1;

        if (disableMainInputWhileMiniGame && InputHandler.Instance != null)
            InputHandler.Instance.EnableInput();

        OnMiniGameFishClosed?.Invoke();
        yield break;
    }

    private void SetWordInputVisible(bool visible)
    {
        if (wordInputRoot != null)
            wordInputRoot.SetActive(visible);

        if (wordInputText != null)
            wordInputText.gameObject.SetActive(visible);

        if (_resolvedInputField != null)
        {
            _resolvedInputField.readOnly = true;

            if (visible && _isActive)
                _resolvedInputField.ActivateInputField();
        }
    }

    private void ClearWordInput()
    {
        _typedChars.Clear();

        if (_wrongRoutine != null)
        {
            StopCoroutine(_wrongRoutine);
            _wrongRoutine = null;
        }

        if (_resolvedInputField != null)
        {
            _resolvedInputField.text = string.Empty;
        }
        else if (wordInputText != null)
        {
            wordInputText.text = string.Empty;
        }

        if (wordInputText != null)
            wordInputText.color = wordNormalColor;
    }

    private void Update()
    {
        if (!_isActive || _isClosing)
            return;

        if (_activeDragCount > 0)
            return;

        CaptureKeyboardTyping();
    }

    private void CaptureKeyboardTyping()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        bool changed = false;
        bool shiftPressed = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;

        if (keyboard.backspaceKey.wasPressedThisFrame)
        {
            if (_typedChars.Count > 0)
            {
                _typedChars.RemoveAt(_typedChars.Count - 1);
                changed = true;
            }
        }

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            EvaluateIfComplete(forceCheck: true);

        if (_typedChars.Count >= _expectedCharCount)
        {
            if (changed)
            {
                RefreshWordDisplay();
                EvaluateIfComplete();
            }
            return;
        }

        foreach (var keyControl in keyboard.allKeys)
        {
            if (!keyControl.wasPressedThisFrame)
                continue;

            if (!TryMapKeyToChar(keyControl.keyCode, shiftPressed, out char c))
                continue;

            if (_typedChars.Count >= _expectedCharCount)
                continue;

            char normalized = autoUppercase ? char.ToUpper(c) : c;
            _typedChars.Add(normalized);
            changed = true;
        }

        if (changed)
        {
            RefreshWordDisplay();
            EvaluateIfComplete();
        }
    }

    private bool TryMapKeyToChar(Key key, bool shiftPressed, out char c)
    {
        c = '\0';

        if (key >= Key.A && key <= Key.Z)
        {
            int index = (int)key - (int)Key.A;
            c = (char)('A' + index);
            if (!autoUppercase && !shiftPressed)
                c = char.ToLower(c);
            return true;
        }

        if (key >= Key.Digit0 && key <= Key.Digit9)
        {
            int index = (int)key - (int)Key.Digit0;
            c = (char)('0' + index);
            return true;
        }

        if (key >= Key.Numpad0 && key <= Key.Numpad9)
        {
            int index = (int)key - (int)Key.Numpad0;
            c = (char)('0' + index);
            return true;
        }

        return false;
    }

    private void PrepareMaskedInput()
    {
        _typedChars.Clear();
        _expectedCharCount = GetLettersOnly(targetKeyword).Length;

        if (wordInputText == null && _resolvedInputField != null)
            wordInputText = _resolvedInputField.textComponent as TextMeshProUGUI;

        if (wordInputText != null)
            wordInputText.color = wordNormalColor;

        if (_resolvedInputField != null)
            _resolvedInputField.text = string.Empty;
    }

    private void RefreshWordDisplay()
    {
        if (wordInputText == null)
            return;

        string display = BuildDisplayText();
        wordInputText.text = display;
    }

    private string BuildDisplayText()
    {
        if (string.IsNullOrEmpty(targetKeyword))
            return string.Empty;

        char[] output = targetKeyword.ToCharArray();
        int typedIndex = 0;

        for (int i = 0; i < output.Length; i++)
        {
            if (char.IsWhiteSpace(output[i]))
                continue;

            if (typedIndex < _typedChars.Count)
                output[i] = _typedChars[typedIndex++];
            else
                output[i] = '_';
        }

        return new string(output);
    }

    private void EvaluateIfComplete(bool forceCheck = false)
    {
        if (_expectedCharCount <= 0)
            return;

        if (!forceCheck && _typedChars.Count < _expectedCharCount)
            return;

        string typed = new string(_typedChars.ToArray());
        string expected = GetLettersOnly(targetKeyword);

        if (typed == expected)
        {
            StartCoroutine(WinRoutine());
            return;
        }

        if (_wrongRoutine == null)
            _wrongRoutine = StartCoroutine(WrongRoutine());
    }

    private IEnumerator WrongRoutine()
    {
        if (_isClosing)
            yield break;

        if (wordInputText != null)
            wordInputText.color = wordWrongColor;

        if (wrongResetDelay > 0f)
            yield return new WaitForSeconds(wrongResetDelay);

        if (wordInputText != null)
            wordInputText.color = wordNormalColor;

        _typedChars.Clear();
        RefreshWordDisplay();
        _wrongRoutine = null;
    }

    private void SyncTypedCharsFromRawInput(string rawInput)
    {
        string lettersOnly = GetLettersOnly(rawInput);
        _typedChars.Clear();

        int max = Mathf.Min(lettersOnly.Length, _expectedCharCount);
        for (int i = 0; i < max; i++)
            _typedChars.Add(lettersOnly[i]);

        RefreshWordDisplay();
    }

    private string GetLettersOnly(string value)
    {
        string normalized = Normalize(value);
        if (string.IsNullOrEmpty(normalized))
            return string.Empty;

        var chars = new List<char>(normalized.Length);
        for (int i = 0; i < normalized.Length; i++)
        {
            char c = normalized[i];
            if (!char.IsWhiteSpace(c))
                chars.Add(c);
        }

        return new string(chars.ToArray());
    }

    private string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string normalized = value.Trim();
        return autoUppercase ? normalized.ToUpper() : normalized;
    }

    private void RegisterPieces()
    {
        if (autoFindPiecesInChildren)
        {
            var found = GetComponentsInChildren<MiniGameFishDraggablePiece>(true);
            draggablePieces.Clear();
            draggablePieces.AddRange(found);
        }

        for (int i = draggablePieces.Count - 1; i >= 0; i--)
        {
            if (draggablePieces[i] == null)
            {
                draggablePieces.RemoveAt(i);
                continue;
            }

            draggablePieces[i].SetOwner(this);
        }
    }

    private string ResolveKeywordForStage(int stageIndex, string keywordOverride)
    {
        if (!string.IsNullOrWhiteSpace(keywordOverride))
            return keywordOverride;

        for (int i = 0; i < stages.Count; i++)
        {
            StageConfig stage = stages[i];
            if (stage == null || stage.stageIndex != stageIndex)
                continue;

            if (!string.IsNullOrWhiteSpace(stage.keywordOverride))
                return stage.keywordOverride;
            break;
        }

        return targetKeyword;
    }

    private void ApplyStageVisibility(int stageIndex)
    {
        for (int i = 0; i < stages.Count; i++)
        {
            StageConfig stage = stages[i];
            if (stage == null || stage.stageRoot == null)
                continue;

            stage.stageRoot.SetActive(stage.stageIndex == stageIndex);
        }
    }

    private void ResetPiecesToStart()
    {
        for (int i = 0; i < draggablePieces.Count; i++)
        {
            if (draggablePieces[i] != null)
                draggablePieces[i].ResetToStartPosition();
        }
    }
}
