using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelReminderManager : MonoBehaviour
{
    public static LevelReminderManager Instance { get; private set; }

    [Header("UI References")]
    [Tooltip("Nut/icon nhac nho de nhay nhay va nhan vao.")]
    public GameObject reminderButtonRoot;

    [Tooltip("Graphic de nhay alpha. Neu de trong se tu tim tren reminderButtonRoot.")]
    public Graphic reminderBlinkGraphic;

    [Tooltip("Panel/image pop-up chua noi dung nhac nho.")]
    public GameObject reminderPopupRoot;

    [Tooltip("TMP text ben trong pop-up.")]
    public TMP_Text reminderText;

    [Header("Guide Content")]
    [Tooltip("Noi dung chi dan cua man.")]
    [TextArea(2, 4)]
    public string guideText = "Hay lam theo huong dan cua man nay.";

    [Header("State")]
    [Tooltip("Danh dau true khi nguoi choi da hoan thanh muc tieu cua man.")]
    public bool isLevelCompleted;

    private CanvasGroup _buttonCanvasGroup;
    private bool _popupOpen;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        CacheButtonCanvasGroup();
    }

    private void Start()
    {
        if (reminderButtonRoot != null)
            reminderButtonRoot.SetActive(true);

        if (reminderPopupRoot != null)
            reminderPopupRoot.SetActive(false);

        ApplyGuideText();
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ToggleReminderPopup()
    {
        OnReminderButtonPressed();
    }

    public void OnReminderButtonPressed()
    {
        if (_popupOpen)
            CloseReminderPopup();
        else
            OpenReminderPopup();
    }

    public void OpenReminderPopup()
    {
        _popupOpen = true;

        if (reminderPopupRoot != null)
            reminderPopupRoot.SetActive(true);
    }

    public void CloseReminderPopup()
    {
        _popupOpen = false;

        if (reminderPopupRoot != null)
            reminderPopupRoot.SetActive(false);
    }

    public void SetLevelCompleted(bool completed)
    {
        if (isLevelCompleted == completed)
            return;

        isLevelCompleted = completed;
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (reminderButtonRoot != null && !reminderButtonRoot.activeSelf)
            reminderButtonRoot.SetActive(true);

        SetButtonAlpha(1f);

        if (_popupOpen)
            ApplyGuideText();
    }

    private void ApplyGuideText()
    {
        if (reminderText != null)
            reminderText.text = guideText;
    }

    private void CacheButtonCanvasGroup()
    {
        if (reminderButtonRoot == null)
            return;

        _buttonCanvasGroup = reminderButtonRoot.GetComponent<CanvasGroup>();
        if (_buttonCanvasGroup == null)
            _buttonCanvasGroup = reminderButtonRoot.AddComponent<CanvasGroup>();

        if (reminderBlinkGraphic == null)
            reminderBlinkGraphic = reminderButtonRoot.GetComponent<Graphic>();
    }

    private void SetButtonAlpha(float alpha)
    {
        if (_buttonCanvasGroup != null)
            _buttonCanvasGroup.alpha = alpha;
        else if (reminderBlinkGraphic != null)
        {
            Color c = reminderBlinkGraphic.color;
            reminderBlinkGraphic.color = new Color(c.r, c.g, c.b, alpha);
        }
    }
}
