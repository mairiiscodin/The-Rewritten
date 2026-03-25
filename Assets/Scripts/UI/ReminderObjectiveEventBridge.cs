using UnityEngine;

public class ReminderObjectiveEventBridge : MonoBehaviour
{
    [Header("Level Completion")]
    [Tooltip("Bo trong de dung LevelReminderManager.Instance.")]
    public LevelReminderManager reminderManager;

    [Tooltip("Trang thai man khi su kien xay ra.")]
    public bool completedStateOnEvent = true;

    [Tooltip("Chi cap nhat 1 lan dau tien roi bo qua cac lan sau.")]
    public bool oneShot = true;

    [Header("Auto Subscribe")]
    public bool listenDialogueTriggerCompleted = true;
    public bool listenObjectNameTrigger = true;

    public DialogueTrigger dialogueTrigger;
    public ObjectNameTrigger objectNameTrigger;

    private bool _hasApplied;

    private void Awake()
    {
        if (dialogueTrigger == null)
            dialogueTrigger = GetComponent<DialogueTrigger>();

        if (objectNameTrigger == null)
            objectNameTrigger = GetComponent<ObjectNameTrigger>();
    }

    private void OnEnable()
    {
        if (listenDialogueTriggerCompleted && dialogueTrigger != null)
            dialogueTrigger.OnCompleted += HandleEvent;

        if (listenObjectNameTrigger && objectNameTrigger != null)
            objectNameTrigger.OnTriggered += HandleEvent;
    }

    private void OnDisable()
    {
        if (dialogueTrigger != null)
            dialogueTrigger.OnCompleted -= HandleEvent;

        if (objectNameTrigger != null)
            objectNameTrigger.OnTriggered -= HandleEvent;
    }

    public void HandleEvent()
    {
        if (oneShot && _hasApplied)
            return;

        LevelReminderManager mgr = reminderManager != null
            ? reminderManager
            : LevelReminderManager.Instance;

        if (mgr == null)
        {
            Debug.LogWarning("[ReminderObjectiveEventBridge] Missing LevelReminderManager.");
            return;
        }

        mgr.SetLevelCompleted(completedStateOnEvent);
        _hasApplied = true;
    }

    public void MarkLevelComplete()
    {
        completedStateOnEvent = true;
        HandleEvent();
    }

    public void MarkLevelIncomplete()
    {
        completedStateOnEvent = false;
        HandleEvent();
    }

    public void MarkObjectiveComplete() => MarkLevelComplete();
    public void MarkObjectiveIncomplete() => MarkLevelIncomplete();
}
