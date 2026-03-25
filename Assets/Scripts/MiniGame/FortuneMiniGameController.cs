using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class FortuneMiniGameController : MonoBehaviour
{
    [System.Serializable]
    public class TimedMeaningEntry
    {
        [Tooltip("Không dùng trong chế độ auto-step hiện tại (giữ lại để tương thích dữ liệu cũ).")]
        [Min(0f)]
        public float time;

        [TextArea(2, 6)]
        public string text;
    }

    [Header("UI")]
    [Tooltip("Root của mini game. Nếu để trống sẽ dùng chính GameObject này.")]
    public GameObject miniGameRoot;

    [Tooltip("RectTransform của hộp quẻ để rung khi bốc quẻ.")]
    public RectTransform fortuneBoxRect;

    [Tooltip("Image của hộp quẻ để đổi sprite sau khi rút quẻ.")]
    public Image fortuneBoxImage;

    [Tooltip("Sprite hộp quẻ ban đầu khi mở mini game.")]
    public Sprite fortuneBoxDefaultSprite;

    [Tooltip("Sprite hộp quẻ sau khi đã rút quẻ.")]
    public Sprite fortuneBoxAfterDrawSprite;

    [Tooltip("Nền hiển thị sau khi bốc quẻ.")]
    public GameObject resultBackground;

    [Tooltip("Ảnh quẻ hiển thị sau khi bốc quẻ (có thể gắn MiniGameUIDraggable).")]
    public GameObject fortuneCard;

    [Header("Interaction")]
    [Tooltip("Khoảng thời gian tối đa giữa 2 click để tính là double click.")]
    [Range(0.15f, 0.6f)]
    public float doubleClickThreshold = 0.3f;

    [Tooltip("Thời gian rung hộp quẻ trước khi hiện kết quả.")]
    [Range(0.1f, 1.5f)]
    public float shakeDuration = 0.4f;

    [Tooltip("Biên độ rung hộp quẻ (pixel UI).")]
    [Range(1f, 30f)]
    public float shakeMagnitude = 8f;

    [Header("Scene Transition")]
    [Tooltip("Tên scene sẽ chuyển sau khi hiện quẻ.")]
    public string nextSceneName = "";

    [Tooltip("Thời gian chờ trước khi chuyển scene sau khi hiện quẻ.")]
    [Range(0f, 10f)]
    public float delayBeforeSceneChange = 3f;

    [Header("Meaning Text Timeline")]
    [Tooltip("Bật để đổi TMP text theo mốc thời gian, và chuyển scene ở max duration.")]
    public bool useTimedMeaningSequence;

    [Tooltip("TMP text hiển thị nghĩa quẻ.")]
    public TMP_Text meaningText;

    [Tooltip("Text ban đầu khi vừa hiện quẻ (trước các mốc đổi text).")]
    [TextArea(2, 6)]
    public string initialMeaningText;

    [Tooltip("Danh sách text sẽ tự đổi tuần tự sau mỗi meaningStepInterval giây.")]
    public List<TimedMeaningEntry> timedMeaningEntries = new List<TimedMeaningEntry>();

    [Tooltip("Tự đổi sang text tiếp theo sau mỗi khoảng thời gian này (giây).")]
    [Range(0.2f, 10f)]
    public float meaningStepInterval = 3f;

    [Tooltip("Không bắt buộc trong chế độ auto-step; giữ lại để tương thích cấu hình cũ.")]
    [Range(0f, 20f)]
    public float maxMeaningDuration = 3f;

    [Tooltip("Scene chuyển đến khi bật run timeline. Để trống sẽ dùng nextSceneName.")]
    public string timelineNextSceneName = "";

    [Header("Branch Scene Transition")]
    [Tooltip("Scene khi người chơi double click để rút quẻ. Để trống sẽ fallback về nextSceneName.")]
    public string sceneOnDoubleClickDraw = "";

    [Tooltip("Scene khi không double click và timeline tự chạy hết. Để trống sẽ dùng timelineNextSceneName rồi nextSceneName.")]
    public string sceneOnTimelineAutoFinish = "";

    [Header("Flow")]
    [Tooltip("Ẩn mini game khi bắt đầu scene.")]
    public bool hideOnStart = true;

    [Tooltip("Khi mở mini game sẽ khóa input game chính.")]
    public bool disableMainInputWhileMiniGame = true;

    [Tooltip("Tự mở mini game khi vào scene để test.")]
    public bool openOnStartForTesting;

    [Header("Show Animation")]
    [Tooltip("Thời gian hiện dần mini game.")]
    [Range(0f, 1.5f)]
    public float showFadeDuration = 0.25f;

    [Tooltip("Dùng CanvasGroup để hiện dần mini game.")]
    public bool useFadeOnOpen = true;

    [Tooltip("Bật fallback bắt double click bằng chuột trực tiếp trên hộp quẻ.")]
    public bool useMouseDoubleClickFallback = true;

    [Header("Meaning Transition FX")]
    [Tooltip("RectTransform sẽ rung nhẹ khi đổi text. Để trống sẽ dùng miniGameRoot.")]
    public RectTransform meaningTransitionShakeTarget;

    [Tooltip("Thời gian rung nhẹ giữa các lần đổi text.")]
    [Range(0f, 0.5f)]
    public float meaningTransitionShakeDuration = 0.12f;

    [Tooltip("Biên độ rung nhẹ giữa các lần đổi text (pixel UI).")]
    [Range(0f, 20f)]
    public float meaningTransitionShakeMagnitude = 4f;

    [Tooltip("Object glitch flash sẽ bật thoáng qua khi đổi text.")]
    public GameObject meaningGlitchObject;

    [Tooltip("Thời gian glitch flash mỗi lần đổi text.")]
    [Range(0f, 0.5f)]
    public float meaningGlitchDuration = 0.08f;

    private float _lastBoxClickTime = -10f;
    private bool _isOpen;
    private bool _isDrawing;
    private Coroutine _drawRoutine;
    private Coroutine _openRoutine;
    private Coroutine _meaningRoutine;
    private CanvasGroup _miniGameCanvasGroup;
    private int _lastProcessedClickFrame = -1;
    private bool _sceneTransitionRequested;
    private bool _timelineCancelledByDraw;
    private bool _wasDrawTriggeredByDoubleClick;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (miniGameRoot == null)
            miniGameRoot = gameObject;

        if (miniGameRoot != null)
        {
            _miniGameCanvasGroup = miniGameRoot.GetComponent<CanvasGroup>();
            if (_miniGameCanvasGroup == null)
                _miniGameCanvasGroup = miniGameRoot.AddComponent<CanvasGroup>();
        }
    }

    private void Start()
    {
        if (hideOnStart && miniGameRoot != null)
        {
            miniGameRoot.SetActive(false);
            if (_miniGameCanvasGroup != null)
            {
                _miniGameCanvasGroup.alpha = 0f;
                _miniGameCanvasGroup.blocksRaycasts = false;
                _miniGameCanvasGroup.interactable = false;
            }
        }

        if (openOnStartForTesting)
            OpenMiniGame();
    }

    public void OpenMiniGame()
    {
        if (_isOpen)
            return;

        _isOpen = true;
        _isDrawing = false;
        _sceneTransitionRequested = false;
        _timelineCancelledByDraw = false;
        _wasDrawTriggeredByDoubleClick = false;
        _lastBoxClickTime = -10f;

        if (miniGameRoot != null)
            miniGameRoot.SetActive(true);

        if (_openRoutine != null)
        {
            StopCoroutine(_openRoutine);
            _openRoutine = null;
        }

        if (_meaningRoutine != null)
        {
            StopCoroutine(_meaningRoutine);
            _meaningRoutine = null;
        }

        if (resultBackground != null)
            resultBackground.SetActive(false);

        if (fortuneCard != null)
            fortuneCard.SetActive(false);

        if (meaningText != null)
            meaningText.text = initialMeaningText;

        if (fortuneBoxImage != null && fortuneBoxDefaultSprite != null)
            fortuneBoxImage.sprite = fortuneBoxDefaultSprite;

        if (meaningGlitchObject != null)
            meaningGlitchObject.SetActive(false);

        if (disableMainInputWhileMiniGame && InputHandler.Instance != null)
            InputHandler.Instance.DisableInput();

        if (useTimedMeaningSequence)
            DialogueManager.Instance?.ForceStopDialogue();

        _openRoutine = StartCoroutine(OpenVisualRoutine());

        if (useTimedMeaningSequence)
            _meaningRoutine = StartCoroutine(RunMeaningAutoFlowRoutine());
    }

    public void CloseMiniGame()
    {
        if (!_isOpen)
            return;

        if (_drawRoutine != null)
        {
            StopCoroutine(_drawRoutine);
            _drawRoutine = null;
        }

        if (_openRoutine != null)
        {
            StopCoroutine(_openRoutine);
            _openRoutine = null;
        }

        if (_meaningRoutine != null)
        {
            StopCoroutine(_meaningRoutine);
            _meaningRoutine = null;
        }

        _isOpen = false;
        _isDrawing = false;

        if (miniGameRoot != null)
            miniGameRoot.SetActive(false);

        if (_miniGameCanvasGroup != null)
        {
            _miniGameCanvasGroup.alpha = 0f;
            _miniGameCanvasGroup.blocksRaycasts = false;
            _miniGameCanvasGroup.interactable = false;
        }

        if (meaningGlitchObject != null)
            meaningGlitchObject.SetActive(false);

        if (disableMainInputWhileMiniGame && InputHandler.Instance != null)
            InputHandler.Instance.EnableInput();
    }

    public void OnFortuneBoxClick()
    {
        TryHandleFortuneBoxClick();
    }

    private void Update()
    {
        if (!useMouseDoubleClickFallback)
            return;

        if (!_isOpen || _isDrawing)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;

        if (!IsMouseInsideFortuneBox(mouse.position.ReadValue()))
            return;

        TryHandleFortuneBoxClick();
    }

    private bool IsMouseInsideFortuneBox(Vector2 screenPos)
    {
        if (fortuneBoxRect == null)
            return false;

        Camera uiCamera = null;
        Canvas canvas = fortuneBoxRect.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCamera = canvas.worldCamera;

        return RectTransformUtility.RectangleContainsScreenPoint(fortuneBoxRect, screenPos, uiCamera);
    }

    private void TryHandleFortuneBoxClick()
    {
        if (!_isOpen || _isDrawing)
            return;

        if (_lastProcessedClickFrame == Time.frameCount)
            return;

        _lastProcessedClickFrame = Time.frameCount;

        float now = Time.unscaledTime;
        bool isDoubleClick = now - _lastBoxClickTime <= doubleClickThreshold;
        _lastBoxClickTime = now;

        if (!isDoubleClick)
            return;

        if (useTimedMeaningSequence && _meaningRoutine != null)
        {
            StopCoroutine(_meaningRoutine);
            _meaningRoutine = null;
            _timelineCancelledByDraw = true;
        }

        _wasDrawTriggeredByDoubleClick = true;

        if (_drawRoutine != null)
            StopCoroutine(_drawRoutine);

        _drawRoutine = StartCoroutine(DrawFortuneRoutine());
    }

    private IEnumerator OpenVisualRoutine()
    {
        if (_miniGameCanvasGroup == null || !useFadeOnOpen || showFadeDuration <= 0f)
        {
            if (_miniGameCanvasGroup != null)
            {
                _miniGameCanvasGroup.alpha = 1f;
                _miniGameCanvasGroup.blocksRaycasts = true;
                _miniGameCanvasGroup.interactable = true;
            }

            _openRoutine = null;
            yield break;
        }

        _miniGameCanvasGroup.alpha = 0f;
        _miniGameCanvasGroup.blocksRaycasts = false;
        _miniGameCanvasGroup.interactable = false;

        float elapsed = 0f;
        while (elapsed < showFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            _miniGameCanvasGroup.alpha = Mathf.Clamp01(elapsed / showFadeDuration);
            yield return null;
        }

        _miniGameCanvasGroup.alpha = 1f;
        _miniGameCanvasGroup.blocksRaycasts = true;
        _miniGameCanvasGroup.interactable = true;
        _openRoutine = null;
    }

    private IEnumerator DrawFortuneRoutine()
    {
        _isDrawing = true;

        if (fortuneBoxRect != null && shakeDuration > 0f && shakeMagnitude > 0f)
            yield return ShakeRectRoutine(fortuneBoxRect, shakeDuration, shakeMagnitude);

        if (fortuneBoxImage != null && fortuneBoxAfterDrawSprite != null)
            fortuneBoxImage.sprite = fortuneBoxAfterDrawSprite;

        if (resultBackground != null)
            resultBackground.SetActive(true);

        if (fortuneCard != null)
            fortuneCard.SetActive(true);

        if (!useTimedMeaningSequence && delayBeforeSceneChange > 0f)
            yield return new WaitForSeconds(delayBeforeSceneChange);

        if (useTimedMeaningSequence && _timelineCancelledByDraw && delayBeforeSceneChange > 0f)
            yield return new WaitForSeconds(delayBeforeSceneChange);

        if (!useTimedMeaningSequence || _timelineCancelledByDraw)
            TryLoadResolvedScene();

        _isDrawing = false;
        _drawRoutine = null;
    }

    private IEnumerator RunMeaningAutoFlowRoutine()
    {
        DialogueManager.Instance?.ForceStopDialogue();
        yield return RunMeaningTimelineRoutine();
        _meaningRoutine = null;
        TryLoadResolvedScene();
    }

    private IEnumerator ShakeRectRoutine(RectTransform target, float duration, float magnitude)
    {
        Vector2 startPos = target.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float damping = 1f - Mathf.Clamp01(elapsed / duration);

            float offsetX = Random.Range(-1f, 1f) * magnitude * damping;
            float offsetY = Random.Range(-1f, 1f) * magnitude * damping;
            target.anchoredPosition = startPos + new Vector2(offsetX, offsetY);

            yield return null;
        }

        target.anchoredPosition = startPos;
    }

    private IEnumerator RunMeaningTimelineRoutine()
    {
        float stepInterval = Mathf.Max(0.2f, meaningStepInterval);

        var sequence = new List<string>();
        if (!string.IsNullOrWhiteSpace(initialMeaningText))
            sequence.Add(initialMeaningText);

        if (timedMeaningEntries != null)
        {
            for (int i = 0; i < timedMeaningEntries.Count; i++)
            {
                TimedMeaningEntry entry = timedMeaningEntries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.text))
                    continue;

                sequence.Add(entry.text);
            }
        }

        if (sequence.Count == 0)
        {
            if (delayBeforeSceneChange > 0f)
                yield return new WaitForSeconds(delayBeforeSceneChange);
            yield break;
        }

        if (meaningText != null)
            meaningText.text = sequence[0];

        for (int i = 1; i < sequence.Count; i++)
        {
            yield return new WaitForSeconds(stepInterval);

            DialogueManager.Instance?.ForceStopDialogue();

            if (_isOpen)
                yield return PlayMeaningTransitionFxRoutine();

            if (meaningText != null)
                meaningText.text = sequence[i];
        }

        yield return new WaitForSeconds(stepInterval);
    }

    private IEnumerator PlayMeaningTransitionFxRoutine()
    {
        if (!_isOpen)
            yield break;

        RectTransform shakeTarget = meaningTransitionShakeTarget;
        if (shakeTarget == null && miniGameRoot != null)
            shakeTarget = miniGameRoot.GetComponent<RectTransform>();

        if (meaningGlitchObject != null)
            meaningGlitchObject.SetActive(true);

        if (shakeTarget != null && meaningTransitionShakeDuration > 0f && meaningTransitionShakeMagnitude > 0f)
            yield return ShakeRectRoutine(shakeTarget, meaningTransitionShakeDuration, meaningTransitionShakeMagnitude);
        else if (meaningGlitchDuration > 0f)
            yield return new WaitForSeconds(meaningGlitchDuration);

        if (meaningGlitchObject != null)
            meaningGlitchObject.SetActive(false);
    }

    private string ResolveNextSceneName()
    {
        if (_wasDrawTriggeredByDoubleClick)
        {
            if (!string.IsNullOrWhiteSpace(sceneOnDoubleClickDraw))
                return sceneOnDoubleClickDraw;

            return nextSceneName;
        }

        if (useTimedMeaningSequence && !string.IsNullOrWhiteSpace(timelineNextSceneName))
        {
            if (!string.IsNullOrWhiteSpace(sceneOnTimelineAutoFinish))
                return sceneOnTimelineAutoFinish;

            return timelineNextSceneName;
        }

        if (useTimedMeaningSequence && !string.IsNullOrWhiteSpace(sceneOnTimelineAutoFinish))
            return sceneOnTimelineAutoFinish;

        return nextSceneName;
    }

    private void TryLoadResolvedScene()
    {
        if (_sceneTransitionRequested || !_isOpen)
            return;

        string sceneToLoad = ResolveNextSceneName();
        if (string.IsNullOrWhiteSpace(sceneToLoad))
            return;

        _sceneTransitionRequested = true;
        SceneTransition.Load(sceneToLoad);
    }
}
