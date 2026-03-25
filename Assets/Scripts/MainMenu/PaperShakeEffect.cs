using UnityEngine;

/// <summary>
/// Hiệu ứng rung lắc nhẹ như tờ giấy cho Canvas/UI
/// Attach vào GameObject muốn có hiệu ứng (Canvas, Panel, etc.)
/// </summary>
public class PaperShakeEffect : MonoBehaviour
{
    [Header("Shake Settings")]
    [Tooltip("Bật/tắt hiệu ứng rung")]
    public bool enableShake = true;
    
    [Tooltip("Cường độ rung theo vị trí (pixel)")]
    [Range(0f, 5f)]
    public float positionIntensity = 0.5f;
    
    [Tooltip("Cường độ rung theo góc xoay (độ)")]
    [Range(0f, 2f)]
    public float rotationIntensity = 0.3f;
    
    [Tooltip("Tốc độ rung (Hz)")]
    [Range(0.1f, 10f)]
    public float shakeSpeed = 3f;
    
    [Header("Perlin Noise Settings")]
    [Tooltip("Sử dụng Perlin Noise cho chuyển động tự nhiên hơn")]
    public bool usePerlinNoise = true;
    
    [Tooltip("Scale của Perlin Noise")]
    [Range(0.1f, 5f)]
    public float noiseScale = 1f;
    
    [Header("Glitch Effect")]
    [Tooltip("Bật/tắt hiệu ứng glitch đột ngột")]
    public bool enableGlitch = true;
    
    [Tooltip("Cường độ glitch (jump bất thường)")]
    [Range(0f, 20f)]
    public float glitchIntensity = 5f;
    
    [Tooltip("Tần suất glitch (giây giữa các lần glitch)")]
    [Range(0.5f, 5f)]
    public float glitchFrequency = 2f;
    
    [Tooltip("Thời gian glitch kéo dài (giây)")]
    [Range(0.05f, 0.5f)]
    public float glitchDuration = 0.1f;
    
    [Header("Fade-In Effect")]
    [Tooltip("Bật/tắt hiệu ứng fade-in khi bắt đầu")]
    public bool enableFadeIn = false;
    
    [Tooltip("Thời gian fade-in (giây)")]
    [Range(0.5f, 3f)]
    public float fadeInDuration = 1.5f;
    
    private RectTransform rectTransform;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private float timeOffset;
    private float nextGlitchTime;
    private bool isGlitching;
    private Vector3 glitchOffset;
    private float glitchEndTime;
    private CanvasGroup canvasGroup;
    private bool isFadingIn;
    
    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            originalPosition = rectTransform.localPosition;
            originalRotation = rectTransform.localRotation;
        }
        
        // Random offset để các object không rung giống nhau
        timeOffset = Random.Range(0f, 100f);
        
        // Initialize glitch timer
        nextGlitchTime = Time.time + Random.Range(1f, glitchFrequency);
        
        // Setup fade-in if enabled
        if (enableFadeIn)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            
            // Start fade-in
            StartCoroutine(FadeInEffect());
        }
    }
    
    void Update()
    {
        if (!enableShake || rectTransform == null) return;
        
        // Check for glitch trigger
        if (enableGlitch && Time.time >= nextGlitchTime && !isGlitching)
        {
            TriggerGlitch();
        }
        
        // End glitch after duration
        if (isGlitching && Time.time >= glitchEndTime)
        {
            isGlitching = false;
            glitchOffset = Vector3.zero;
        }
        
        ApplyPaperShake();
    }
    
    void ApplyPaperShake()
    {
        float time = Time.time * shakeSpeed + timeOffset;
        
        Vector3 shakePosition;
        float shakeRotation;
        
        if (usePerlinNoise)
        {
            // Perlin Noise cho chuyển động mượt mà, tự nhiên như gió thổi
            float noiseX = (Mathf.PerlinNoise(time * noiseScale, 0f) - 0.5f) * 2f;
            float noiseY = (Mathf.PerlinNoise(0f, time * noiseScale) - 0.5f) * 2f;
            float noiseZ = (Mathf.PerlinNoise(time * noiseScale, time * noiseScale) - 0.5f) * 2f;
            
            shakePosition = new Vector3(
                noiseX * positionIntensity,
                noiseY * positionIntensity,
                0f
            );
            
            shakeRotation = noiseZ * rotationIntensity;
        }
        else
        {
            // Sin/Cos wave cho chuyển động có pattern đều đặn
            shakePosition = new Vector3(
                Mathf.Sin(time * 1.3f) * positionIntensity,
                Mathf.Cos(time * 1.7f) * positionIntensity,
                0f
            );
            
            shakeRotation = Mathf.Sin(time * 2.1f) * rotationIntensity;
        }
        
        // Apply shake
        Vector3 finalPosition = originalPosition + shakePosition + glitchOffset;
        rectTransform.localPosition = finalPosition;
        rectTransform.localRotation = originalRotation * Quaternion.Euler(0f, 0f, shakeRotation);
    }
    
    void TriggerGlitch()
    {
        isGlitching = true;
        glitchEndTime = Time.time + glitchDuration;
        nextGlitchTime = Time.time + Random.Range(glitchFrequency * 0.5f, glitchFrequency * 1.5f);
        
        // Random glitch offset
        glitchOffset = new Vector3(
            Random.Range(-glitchIntensity, glitchIntensity),
            Random.Range(-glitchIntensity, glitchIntensity),
            0f
        );
    }
    
    System.Collections.IEnumerator FadeInEffect()
    {
        isFadingIn = true;
        
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            
            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
                canvasGroup.alpha = alpha;
                yield return null;
            }
            
            canvasGroup.alpha = 1f;
        }
        
        isFadingIn = false;
    }
    
    // Public methods để control từ bên ngoài
    public void SetShakeEnabled(bool enabled)
    {
        enableShake = enabled;
        
        if (!enabled && rectTransform != null)
        {
            // Reset về vị trí ban đầu khi tắt
            rectTransform.localPosition = originalPosition;
            rectTransform.localRotation = originalRotation;
        }
    }
    
    public void SetIntensity(float posIntensity, float rotIntensity)
    {
        positionIntensity = posIntensity;
        rotationIntensity = rotIntensity;
    }
    
    public void SetShakeSpeed(float speed)
    {
        shakeSpeed = speed;
    }
    
    public void ResetOriginalTransform()
    {
        if (rectTransform != null)
        {
            originalPosition = rectTransform.localPosition;
            originalRotation = rectTransform.localRotation;
        }
    }
    
    public void SetGlitchEnabled(bool enabled)
    {
        enableGlitch = enabled;
        
        if (!enabled)
        {
            isGlitching = false;
            glitchOffset = Vector3.zero;
        }
    }
    
    public void SetGlitchIntensity(float intensity)
    {
        glitchIntensity = intensity;
    }
    
    public void SetGlitchFrequency(float frequency)
    {
        glitchFrequency = frequency;
    }
    
    public void TriggerManualGlitch()
    {
        if (enableGlitch && !isGlitching)
        {
            TriggerGlitch();
        }
    }
}

