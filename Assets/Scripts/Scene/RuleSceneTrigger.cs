using UnityEngine;

/// <summary>
/// RuleSceneTrigger - Chuyển scene khi 1 luật cụ thể đang active.
///
/// Ví dụ dùng cho case: "NGUOI LA CA"
/// - watchedRule = Nguoi
/// - watchedObjectName = Ca
/// - targetSceneName = scene muốn chuyển
/// </summary>
public class RuleSceneTrigger : MonoBehaviour
{
    public enum WatchedRule
    {
        Player,
        Nguoi,
        Push,
        Stop,
        Win,
        Sach,
        Quet,
        DoorOpen,
        DoorClose
    }

    [Header("Rule Condition")]
    [Tooltip("Loại luật cần theo dõi")]
    public WatchedRule watchedRule = WatchedRule.Nguoi;

    [Tooltip("ObjectName cần có trong luật đã chọn")]
    public ObjectName watchedObjectName = ObjectName.Ca;

    [Header("Scene Transition")]
    [Tooltip("Tên scene sẽ chuyển đến khi rule active")]
    public string targetSceneName = "";

    [Tooltip("Nếu tắt, trigger có thể chạy lại sau khi rule tắt rồi bật lại")]
    public bool triggerOnlyOnce = true;

    [Tooltip("Khoá input trước khi chuyển scene")]
    public bool disableInputOnTrigger = true;

    [Tooltip("Delay trước khi chuyển scene")]
    [Range(0f, 2f)]
    public float delayBeforeTransition = 0f;

    [Tooltip("Check rule ngay lúc start")]
    public bool checkOnStart = true;

    private bool _hasTriggered;
    private bool _wasRuleActive;

    private void OnEnable()
    {
        GameManager.OnRulesParsed += OnRulesParsed;
    }

    private void OnDisable()
    {
        GameManager.OnRulesParsed -= OnRulesParsed;
    }

    private void Start()
    {
        if (checkOnStart)
            StartCoroutine(CheckAfterOneFrame());
    }

    private System.Collections.IEnumerator CheckAfterOneFrame()
    {
        yield return null;
        EvaluateAndTrigger();
    }

    private void OnRulesParsed()
    {
        EvaluateAndTrigger();
    }

    private void EvaluateAndTrigger()
    {
        if (!Application.isPlaying) return;
        if (GameManager.Instance == null) return;
        if (_hasTriggered && triggerOnlyOnce) return;

        bool isActive = IsWatchedRuleActive(GameManager.Instance);

        if (isActive && !_wasRuleActive)
        {
            TriggerTransition();
        }

        _wasRuleActive = isActive;
    }

    private bool IsWatchedRuleActive(GameManager gm)
    {
        switch (watchedRule)
        {
            case WatchedRule.Player:    return gm.PlayerTypes.Contains(watchedObjectName);
            case WatchedRule.Nguoi:     return gm.NguoiTypes.Contains(watchedObjectName);
            case WatchedRule.Push:      return gm.PushTypes.Contains(watchedObjectName);
            case WatchedRule.Stop:      return gm.StopTypes.Contains(watchedObjectName);
            case WatchedRule.Win:       return gm.WinTypes.Contains(watchedObjectName);
            case WatchedRule.Sach:      return gm.SachTypes.Contains(watchedObjectName);
            case WatchedRule.Quet:      return gm.QuetTypes.Contains(watchedObjectName);
            case WatchedRule.DoorOpen:  return gm.DoorOpenTypes.Contains(watchedObjectName);
            case WatchedRule.DoorClose: return gm.DoorCloseTypes.Contains(watchedObjectName);
            default:                    return false;
        }
    }

    private void TriggerTransition()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError($"[RuleSceneTrigger] '{gameObject.name}' chưa điền targetSceneName.");
            return;
        }

        _hasTriggered = true;

        if (disableInputOnTrigger && InputHandler.Instance != null)
            InputHandler.Instance.DisableInput();

        if (delayBeforeTransition > 0f)
            StartCoroutine(DelayedLoad());
        else
            SceneTransition.Load(targetSceneName);
    }

    private System.Collections.IEnumerator DelayedLoad()
    {
        yield return new WaitForSeconds(delayBeforeTransition);
        SceneTransition.Load(targetSceneName);
    }
}
