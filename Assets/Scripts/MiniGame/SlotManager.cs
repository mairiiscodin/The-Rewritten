using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Quản lý từng ô slot trong minigame với animation cho text
/// </summary>
public class SlotManager : MonoBehaviour
{
    [Header("UI Components")]
    [Tooltip("TextMeshPro để hiển thị chữ trong slot")]
    public TextMeshProUGUI letterText;
    
    [Header("Animation")]
    [Tooltip("Thờii gian pop in khi có chữ mới")]
    public float popInDuration = 0.3f;
    
    [Tooltip("Scale khi pop in")]
    public float popInScale = 1.2f;
    
    [Tooltip("Thờii gian shake khi sai")]
    public float shakeDuration = 0.5f;
    
    [Tooltip("Cường độ shake (độ lệch vị trí)")]
    public float shakeIntensity = 8f;
    
    [Tooltip("Thờii gian bounce khi đúng")]
    public float bounceDuration = 0.6f;
    
    [Tooltip("Số lần bounce")]
    public int bounceCount = 3;
    
    [Tooltip("Độ cao bounce")]
    public float bounceHeight = 15f;
    
    [Tooltip("Thờii gian swing (lắc lư) khi đúng")]
    public float swingDuration = 0.8f;
    
    [Tooltip("Góc lắc lư tối đa")]
    public float swingAngle = 15f;

    [Header("Wrong Feedback")]
    [Tooltip("Mau nhay do khi sai.")]
    public Color wrongFlashColor = new Color(1f, 0.35f, 0.35f, 1f);

    [Tooltip("Thoi gian nhay mau khi sai.")]
    public float wrongFlashDuration = 0.25f;
    
    private RectTransform _textRectTransform;
    private Vector3 _textOriginalPosition;
    private Quaternion _textOriginalRotation;
    private Vector3 _textOriginalScale;
    private bool _isAnimating = false;
    
    private bool _isFilled = false;
    private string _currentLetter = "";
    private int _slotIndex = -1;
    private Color _textBaseColor = Color.white;
    
    public bool IsFilled => _isFilled;
    public string CurrentLetter => _currentLetter;
    public int SlotIndex => _slotIndex;
    
    private void Awake()
    {
        // Tự động tìm TextMeshPro nếu chưa gán
        if (letterText == null)
        {
            letterText = GetComponentInChildren<TextMeshProUGUI>();
            if (letterText == null)
            {
                letterText = GetComponent<TextMeshProUGUI>();
            }
        }
        
        // Lấy RectTransform của text để animate
        if (letterText != null)
        {
            _textRectTransform = letterText.GetComponent<RectTransform>();
            _textOriginalPosition = _textRectTransform.localPosition;
            _textOriginalRotation = _textRectTransform.localRotation;
            _textOriginalScale = _textRectTransform.localScale;
            _textBaseColor = letterText.color;
        }
        
        // Khởi tạo slot trống
        ClearSlot();
    }
    
    public void SetSlotIndex(int index)
    {
        _slotIndex = index;
        gameObject.name = $"Slot_{index}";
    }
    
    /// <summary>
    /// Điền chữ vào slot với animation
    /// </summary>
    public bool FillLetter(string letter)
    {
        if (_isFilled)
        {
            Debug.LogWarning($"[SlotManager] Slot {_slotIndex} đã có chữ '{_currentLetter}', không thể điền thêm!");
            return false;
        }
        
        _currentLetter = letter.ToUpper();
        _isFilled = true;
        
        if (letterText != null)
        {
            letterText.text = _currentLetter;
            
            // Pop in animation
            StartCoroutine(PopInAnimation());
        }
        
        return true;
    }
    
    /// <summary>
    /// Animation pop in khi có chữ mới - scale text
    /// </summary>
    private IEnumerator PopInAnimation()
    {
        if (_isAnimating || _textRectTransform == null) yield break;
        _isAnimating = true;
        
        float elapsed = 0f;
        Vector3 targetScale = _textOriginalScale * popInScale;
        
        // Scale up
        while (elapsed < popInDuration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (popInDuration / 2f);
            _textRectTransform.localScale = Vector3.Lerp(_textOriginalScale, targetScale, t);
            yield return null;
        }
        
        // Scale back
        elapsed = 0f;
        while (elapsed < popInDuration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (popInDuration / 2f);
            _textRectTransform.localScale = Vector3.Lerp(targetScale, _textOriginalScale, t);
            yield return null;
        }
        
        _textRectTransform.localScale = _textOriginalScale;
        _isAnimating = false;
    }
    
    /// <summary>
    /// Animation shake khi sai - chỉ shake text, không đổi màu
    /// </summary>
    public IEnumerator ShakeAnimation()
    {
        if (_isAnimating || _textRectTransform == null) yield break;
        _isAnimating = true;
        
        float elapsed = 0f;
        
        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / shakeDuration;
            
            // Shake giảm dần theo thờii gian
            float currentIntensity = shakeIntensity * (1f - progress);
            
            // Random shake position
            float shakeX = Mathf.Sin(elapsed * 30f) * currentIntensity;
            float shakeY = Mathf.Cos(elapsed * 25f) * currentIntensity * 0.5f;
            
            _textRectTransform.localPosition = _textOriginalPosition + new Vector3(shakeX, shakeY, 0f);
            yield return null;
        }
        
        // Reset về vị trí gốc
        _textRectTransform.localPosition = _textOriginalPosition;
        _isAnimating = false;
    }

    public IEnumerator WrongFlashAnimation()
    {
        if (letterText == null || wrongFlashDuration <= 0f)
            yield break;

        float elapsed = 0f;
        while (elapsed < wrongFlashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.PingPong(elapsed * 12f, 1f);
            letterText.color = Color.Lerp(_textBaseColor, wrongFlashColor, t);
            yield return null;
        }

        letterText.color = _textBaseColor;
    }
    
    /// <summary>
    /// Animation swing (lắc lư) khi đúng - chỉ swing text, không đổi màu
    /// </summary>
    public IEnumerator SwingAnimation()
    {
        if (_isAnimating || _textRectTransform == null) yield break;
        _isAnimating = true;
        
        float elapsed = 0f;
        
        while (elapsed < swingDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / swingDuration;
            
            // Swing giảm dần theo thờii gian
            float currentAngle = swingAngle * (1f - progress);
            
            // Lắc lư qua lại
            float angle = Mathf.Sin(elapsed * 10f) * currentAngle;
            
            _textRectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        
        // Reset về rotation gốc
        _textRectTransform.localRotation = _textOriginalRotation;
        _isAnimating = false;
    }
    
    /// <summary>
    /// Animation bounce khi đúng - text nhảy lên xuống
    /// </summary>
    public IEnumerator BounceAnimation()
    {
        if (_isAnimating || _textRectTransform == null) yield break;
        _isAnimating = true;
        
        float singleBounceDuration = bounceDuration / bounceCount;
        
        for (int i = 0; i < bounceCount; i++)
        {
            float elapsed = 0f;
            
            // Bounce up
            while (elapsed < singleBounceDuration / 2f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (singleBounceDuration / 2f);
                float height = Mathf.Lerp(0f, bounceHeight, Mathf.Sin(t * Mathf.PI / 2f));
                _textRectTransform.localPosition = _textOriginalPosition + new Vector3(0f, height, 0f);
                yield return null;
            }
            
            // Bounce down
            elapsed = 0f;
            while (elapsed < singleBounceDuration / 2f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (singleBounceDuration / 2f);
                float height = Mathf.Lerp(bounceHeight, 0f, Mathf.Sin(t * Mathf.PI / 2f));
                _textRectTransform.localPosition = _textOriginalPosition + new Vector3(0f, height, 0f);
                yield return null;
            }
        }
        
        _textRectTransform.localPosition = _textOriginalPosition;
        _isAnimating = false;
    }
    
    /// <summary>
    /// Animation scale up khi win
    /// </summary>
    public IEnumerator WinScaleAnimation()
    {
        if (_isAnimating || _textRectTransform == null) yield break;
        _isAnimating = true;
        
        float elapsed = 0f;
        Vector3 winScale = _textOriginalScale * 1.4f;
        
        // Scale up
        while (elapsed < 0.2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / 0.2f;
            _textRectTransform.localScale = Vector3.Lerp(_textOriginalScale, winScale, t);
            yield return null;
        }
        
        // Scale back
        elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / 0.3f;
            _textRectTransform.localScale = Vector3.Lerp(winScale, _textOriginalScale, t);
            yield return null;
        }
        
        _textRectTransform.localScale = _textOriginalScale;
        _isAnimating = false;
    }
    
    public void ClearSlot()
    {
        _currentLetter = "";
        _isFilled = false;
        
        if (letterText != null)
        {
            letterText.text = "";
            letterText.color = _textBaseColor;
        }
        
        // Reset text transform
        if (_textRectTransform != null)
        {
            _textRectTransform.localPosition = _textOriginalPosition;
            _textRectTransform.localRotation = _textOriginalRotation;
            _textRectTransform.localScale = _textOriginalScale;
        }
    }
    
    public string PopLetter()
    {
        string letter = _currentLetter;
        ClearSlot();
        return letter;
    }
}
