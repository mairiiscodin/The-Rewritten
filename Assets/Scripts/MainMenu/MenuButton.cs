using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;

public enum ButtonType
{
    None,
    NewGame,
    LoadGame,
    Options,
    Exit,
    CloseSettings,
    BackToMenu,
    MusicToggle,
    SFXToggle
}

public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Button Type")]
    public ButtonType buttonType = ButtonType.None;
    
    [Header("Background")]
    public Image backgroundImage;
    public Color normalBgColor = new Color(0.1f, 0.1f, 0.1f, 0.8f);
    public Color hoverBgColor = new Color(0.8f, 0.1f, 0.1f, 0.9f);
    public Color clickBgColor = new Color(1f, 0.2f, 0.2f, 1f);
    
    [Header("Text")]
    public TextMeshProUGUI buttonText;
    public Color normalTextColor = Color.white;
    public Color hoverTextColor = new Color(1f, 0.9f, 0.9f);
    
    [Header("Animation")]
    public float hoverScale = 1.05f;
    public float animationDuration = 0.15f;

    [Header("Audio")]
    [Tooltip("Phát SFX click khi bấm nút.")]
    public bool playClickSfx = true;
    
    [Header("Toggle Settings (For Music/SFX)")]
    [Tooltip("Object hiển thị khi toggle OFF (2 gạch chéo mute)")]
    public GameObject muteIndicator;
    
    [Tooltip("Trạng thái mặc định cho toggle")]
    public bool defaultToggleState = true;
    
    private Vector3 originalScale;
    private bool isHovered = false;
    private string originalText;
    private bool toggleState;
    
    public System.Action onClick;
    
    void Awake()
    {
        originalScale = transform.localScale;
        if (buttonText != null) originalText = buttonText.text;
        SetupBackground();
        
        // Load toggle state cho Music/SFX buttons
        if (buttonType == ButtonType.MusicToggle || buttonType == ButtonType.SFXToggle)
        {
            LoadToggleState();
            UpdateToggleVisual();
            ApplyToggleSettings();
        }
    }
    
    void SetupBackground()
    {
        if (backgroundImage == null)
        {
            Transform bgTransform = transform.Find("Background");
            if (bgTransform != null)
            {
                backgroundImage = bgTransform.GetComponent<Image>();
            }
            else
            {
                GameObject bgObj = new GameObject("Background");
                bgObj.transform.SetParent(transform, false);
                bgObj.transform.SetAsFirstSibling();
                
                backgroundImage = bgObj.AddComponent<Image>();
                backgroundImage.color = normalBgColor;
                
                RectTransform bgRect = bgObj.GetComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.sizeDelta = Vector2.zero;
                bgRect.anchoredPosition = Vector2.zero;
            }
        }
        
        if (backgroundImage != null) backgroundImage.color = normalBgColor;
        if (buttonText != null) buttonText.color = normalTextColor;
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isHovered) return;
        isHovered = true;
        StopAllCoroutines();
        StartCoroutine(HoverAnimation(true));
    }
    
    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHovered) return;
        isHovered = false;
        StopAllCoroutines();
        StartCoroutine(HoverAnimation(false));
    }
    
    public void OnPointerClick(PointerEventData eventData)
    {
        if (playClickSfx)
            AudioSignals.EmitUiClickRequested();

        StartCoroutine(ClickAnimation());
        
        // Xử lý toggle cho Music/SFX buttons
        if (buttonType == ButtonType.MusicToggle || buttonType == ButtonType.SFXToggle)
        {
            ToggleState();
        }
        
        // Gọi action riêng nếu có
        onClick?.Invoke();
        
        // Gọi MainMenuManager để xử lý theo type
        MainMenuManager.Instance?.HandleButtonClick(buttonType);
    }
    
    IEnumerator HoverAnimation(bool entering)
    {
        float elapsed = 0f;
        Vector3 targetScale = entering ? originalScale * hoverScale : originalScale;
        Color targetBgColor = entering ? hoverBgColor : normalBgColor;
        Color targetTextColor = entering ? hoverTextColor : normalTextColor;
        
        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / animationDuration;
            
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);
            if (backgroundImage != null) backgroundImage.color = Color.Lerp(backgroundImage.color, targetBgColor, t);
            if (buttonText != null) buttonText.color = Color.Lerp(buttonText.color, targetTextColor, t);
            
            yield return null;
        }
    }
    
    IEnumerator ClickAnimation()
    {
        float elapsed = 0f;
        Vector3 clickScale = originalScale * 0.95f;
        
        while (elapsed < 0.08f)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(transform.localScale, clickScale, elapsed / 0.08f);
            if (backgroundImage != null) 
                backgroundImage.color = Color.Lerp(backgroundImage.color, clickBgColor, elapsed / 0.08f);
            yield return null;
        }
        
        elapsed = 0f;
        Vector3 targetScale = isHovered ? originalScale * hoverScale : originalScale;
        Color targetBgColor = isHovered ? hoverBgColor : normalBgColor;
        
        while (elapsed < 0.08f)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, elapsed / 0.08f);
            if (backgroundImage != null) 
                backgroundImage.color = Color.Lerp(backgroundImage.color, targetBgColor, elapsed / 0.08f);
            yield return null;
        }
    }
    
    public void SetText(string text)
    {
        originalText = text;
        if (buttonText != null) buttonText.text = text;
    }
    
    // Toggle methods for Music/SFX buttons
    void LoadToggleState()
    {
        string key = buttonType == ButtonType.MusicToggle
            ? MainMenuAudioController.MusicPrefsKey
            : MainMenuAudioController.SfxPrefsKey;
        toggleState = PlayerPrefs.GetInt(key, defaultToggleState ? 1 : 0) == 1;
    }
    
    void SaveToggleState()
    {
        string key = buttonType == ButtonType.MusicToggle
            ? MainMenuAudioController.MusicPrefsKey
            : MainMenuAudioController.SfxPrefsKey;
        PlayerPrefs.SetInt(key, toggleState ? 1 : 0);
        PlayerPrefs.Save();
    }
    
    void ToggleState()
    {
        toggleState = !toggleState;
        SaveToggleState();
        UpdateToggleVisual();
        ApplyToggleSettings();
    }
    
    void UpdateToggleVisual()
    {
        if (muteIndicator != null)
        {
            // Hiện indicator (2 gạch chéo) khi tắt (OFF)
            muteIndicator.SetActive(!toggleState);
        }
    }
    
    void ApplyToggleSettings()
    {
        if (buttonType == ButtonType.MusicToggle)
        {
            AudioSignals.EmitMusicToggleChanged(toggleState);
        }
        else if (buttonType == ButtonType.SFXToggle)
        {
            AudioSignals.EmitSfxToggleChanged(toggleState);
        }
    }
    
    public bool GetToggleState()
    {
        return toggleState;
    }
    
    public void SetToggleState(bool state)
    {
        toggleState = state;
        SaveToggleState();
        UpdateToggleVisual();
        ApplyToggleSettings();
    }
}
