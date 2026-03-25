using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Chữ cái để nhặt. Tự động cập nhật TextMeshPro theo LetterValue.
/// Có animation khi được chọn và hiệu ứng visual.
/// </summary>
[RequireComponent(typeof(Button))]
public class PickupLetter : MonoBehaviour
{
    [Header("Cấu hình Letter")]
    [Tooltip("Ký tự của chữ cái này. TextMeshPro sẽ tự động cập nhật theo giá trị này")]
    public string letterValue = ""; 
    
    [Header("Visual Components")]
    [Tooltip("TextMeshPro để hiển thị chữ")]
    public TextMeshProUGUI letterText;
    
    [Tooltip("Image component để thay đổi màu khi được chọn")]
    public Image letterImage;
    
    [Header("Colors")]
    [Tooltip("Màu khi chữ cái chưa được chọn")]
    public Color normalColor = Color.white;
    
    [Tooltip("Màu khi chữ cái đã được chọn")]
    public Color pickedColor = new Color(1f, 1f, 1f, 0.3f);
    
    [Tooltip("Màu khi hover chuột")]
    public Color hoverColor = new Color(0.9f, 0.9f, 1f, 1f);
    
    [Header("Animation")]
    [Tooltip("Scale khi click")]
    public float clickScale = 0.9f;
    
    [Tooltip("Thờii gian animation click (giây)")]
    public float clickAnimDuration = 0.1f;
    
    [Tooltip("Thờii gian fade in khi xuất hiện")]
    public float fadeInDuration = 0.3f;
    
    private Button _button;
    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Vector3 _originalScale;
    private bool _isPicked = false;
    private bool _isAnimating = false;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _originalScale = _rectTransform.localScale;
        
        // Tìm hoặc tạo CanvasGroup cho fade effect
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup == null)
        {
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
        // Tìm TextMeshPro
        if (letterText == null)
        {
            letterText = GetComponentInChildren<TextMeshProUGUI>();
            if (letterText == null) letterText = GetComponent<TextMeshProUGUI>();
        }

        // Cập nhật TextMeshPro theo letterValue (ưu tiên letterValue)
        if (!string.IsNullOrEmpty(letterValue))
        {
            letterValue = letterValue.Trim().ToUpper();
            if (letterText != null)
            {
                letterText.text = letterValue;
            }
        }
        else if (letterText != null && !string.IsNullOrEmpty(letterText.text))
        {
            // Nếu letterValue trống nhưng TextMeshPro có chữ, lấy từ TextMeshPro
            letterValue = letterText.text.Trim().ToUpper();
        }
        
        // Validate
        if (string.IsNullOrEmpty(letterValue))
        {
            Debug.LogError($"[PickupLetter] {gameObject.name} không có letterValue! Vui lòng gán trong Inspector.");
        }

        // Tìm Image component
        if (letterImage == null)
        {
            letterImage = GetComponent<Image>();
        }

        // Setup Button
        _button = GetComponent<Button>();
        if (_button != null)
        {
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(OnLetterClick);
        }
        else
        {
            Debug.LogError($"[PickupLetter] {gameObject.name} không có Button component!");
        }
    }
    
    private void OnEnable()
    {
        _isPicked = false;
        _isAnimating = false;
        if (_rectTransform != null) _rectTransform.localScale = _originalScale;
        UpdateVisual();
        
        // Fade in effect - chỉ chạy khi object đang active (OnEnable đảm bảo điều này)
        // Không cần guard thêm vì OnEnable chỉ được gọi khi object active
        if (_canvasGroup != null)
        {
            StopAllCoroutines(); // Dừng fade cũ nếu đang chạy dở
            StartCoroutine(FadeInCoroutine());
        }
    }

    private void OnLetterClick()
    {
        if (_isPicked || _isAnimating) return;
        
        // Animation khi click
        StartCoroutine(ClickAnimationCoroutine());
        
        if (WordCollectionMiniGame.Instance != null)
        {
            WordCollectionMiniGame.Instance.OnLetterClicked(this);
        }
        else
        {
            Debug.LogError("[PickupLetter] WordCollectionMiniGame.Instance là null!");
        }
    }
    
    /// <summary>
    /// Animation khi click - scale nhỏ lại rồi trở lại
    /// </summary>
    private IEnumerator ClickAnimationCoroutine()
    {
        _isAnimating = true;
        
        // Scale down
        float elapsed = 0f;
        Vector3 targetScale = _originalScale * clickScale;
        
        while (elapsed < clickAnimDuration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (clickAnimDuration / 2f);
            _rectTransform.localScale = Vector3.Lerp(_originalScale, targetScale, t);
            yield return null;
        }
        
        // Scale up
        elapsed = 0f;
        while (elapsed < clickAnimDuration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (clickAnimDuration / 2f);
            _rectTransform.localScale = Vector3.Lerp(targetScale, _originalScale, t);
            yield return null;
        }
        
        _rectTransform.localScale = _originalScale;
        _isAnimating = false;
    }
    
    /// <summary>
    /// Fade in effect khi xuất hiện
    /// </summary>
    private IEnumerator FadeInCoroutine()
    {
        _canvasGroup.alpha = 0f;
        float elapsed = 0f;
        
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            _canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            yield return null;
        }
        
        _canvasGroup.alpha = 1f;
    }
    
    /// <summary>
    /// Đánh dấu chữ cái đã được chọn
    /// </summary>
    public void MarkAsPicked()
    {
        _isPicked = true;
        UpdateVisual();
    }
    
    /// <summary>
    /// Reset chữ cái về trạng thái ban đầu
    /// </summary>
    public void ResetLetter()
    {
        _isPicked = false;
        _isAnimating = false;

        if (_rectTransform != null)
            _rectTransform.localScale = _originalScale;
        
        // Đặt alpha = 1 NGAY trực tiếp thay vì dùng Coroutine
        // Lý do: object có thể đang inactive khi ResetLetter được gọi
        // => StartCoroutine trên inactive object sẽ báo lỗi Unity
        // OnEnable() sẽ tự chạy FadeInCoroutine khi SetActive(true) được gọi
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 1f;
        }

        UpdateVisual();
        
        // SetActive PHẢI gọi SAU khi đặt xong state, để OnEnable thấy đúng trạng thái
        gameObject.SetActive(true);
        // Lưu ý: OnEnable() sẽ tự được Unity gọi ngay sau SetActive(true)
        // và sẽ chạy FadeInCoroutine() đúng cách vì object đã active rồi
    }
    
    /// <summary>
    /// Cập nhật giao diện visual
    /// </summary>
    private void UpdateVisual()
    {
        if (letterImage != null)
        {
            letterImage.color = _isPicked ? pickedColor : normalColor;
        }
        
        if (letterText != null)
        {
            letterText.alpha = _isPicked ? 0.3f : 1f;
        }
    }
    
    /// <summary>
    /// Cập nhật letterValue và đồng bộ với TextMeshPro
    /// </summary>
    public void SetLetterValue(string value)
    {
        letterValue = value.Trim().ToUpper();
        if (letterText != null)
        {
            letterText.text = letterValue;
        }
    }
    
    public bool IsPicked => _isPicked;
    public string LetterValue => letterValue;
}
