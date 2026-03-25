using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Hiệu ứng chữ glitch cho title - nhấp nháy và chuyển đổi text
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class GlitchText : MonoBehaviour
{
    [Header("Fade-In Effect")]
    [Tooltip("Bật/tắt hiệu ứng fade-in khi bắt đầu")]
    public bool enableFadeIn = true;
    
    [Tooltip("Thời gian fade-in (giây)")]
    [Range(0.5f, 3f)]
    public float fadeInDuration = 1.5f;
    
    [Tooltip("Các object khác sẽ fade-in cùng lúc (CanvasGroup hoặc Image/Text)")]
    public GameObject[] additionalFadeObjects;
    
    [Header("Initial Glitch Flicker")]
    [Tooltip("Bật/tắt hiệu ứng glitch ẩn hiện trước khi fade-in")]
    public bool enableInitialFlicker = true;
    
    [Tooltip("Số lần nhấp nháy ẩn hiện")]
    [Range(2, 10)]
    public int flickerCountBeforeFade = 5;
    
    [Tooltip("Tốc độ nhấp nháy (giây)")]
    [Range(0.05f, 0.3f)]
    public float flickerSpeedBeforeFade = 0.1f;
    
    [Tooltip("Delay trước khi bắt đầu (giây)")]
    [Range(0f, 2f)]
    public float initialDelay = 0.5f;
    
    [Header("Wave Effect")]
    [Tooltip("Bật/tắt hiệu ứng wave cho text")]
    public bool enableWave = true;
    
    [Tooltip("Tốc độ sóng")]
    [Range(0.5f, 5f)]
    public float waveSpeed = 2f;
    
    [Tooltip("Độ cao của sóng")]
    [Range(0f, 10f)]
    public float waveHeight = 3f;
    
    [Header("Title Flicker Effect")]
    [Tooltip("Bật/tắt hiệu ứng nhấp nháy")]
    public bool enableTitleFlicker = true;
    
    [Tooltip("Text glitch thứ nhất sẽ xuất hiện")]
    public string glitchText1 = "ERR0R";
    
    [Tooltip("Text glitch thứ hai sẽ xuất hiện")]
    public string glitchText2 = "SY5T3M";
    
    [Tooltip("Tốc độ chuyển đổi giữa các text (giây)")]
    [Range(0.05f, 0.5f)]
    public float flickerSpeed = 0.1f;
    
    [Tooltip("Số lần nhấp nháy mỗi lần kích hoạt")]
    [Range(2, 10)]
    public int flickerCount = 5;
    
    [Tooltip("Thời gian chờ giữa các lần nhấp nháy (giây)")]
    [Range(1f, 10f)]
    public float flickerInterval = 3f;
    
    [Tooltip("Cường độ rung lắc vị trí")]
    [Range(0f, 5f)]
    public float glitchIntensity = 1.5f;
    
    private TextMeshProUGUI textComponent;
    private string originalText;
    private float nextFlickerTime;
    private bool isFlickering;
    private Color originalTextColor;
    
    void Start()
    {
        textComponent = GetComponent<TextMeshProUGUI>();
        originalText = textComponent.text;
        nextFlickerTime = Time.time + Random.Range(1f, flickerInterval);
        
        // Lưu màu gốc TRƯỚC khi ẩn
        originalTextColor = textComponent.color;
        
        // Fade-in effect on start
        if (enableFadeIn)
        {
            // Ẩn text chính ban đầu để fade-in
            Color c = textComponent.color;
            c.a = 0f;
            textComponent.color = c;
            
            if (enableInitialFlicker)
            {
                // Ẩn additional objects
                HideAllObjects();
                // Bắt đầu glitch flicker trước khi fade-in
                StartCoroutine(InitialFlickerThenFadeIn());
            }
            else
            {
                // Ẩn additional objects
                HideAllObjects();
                // Fade-in trực tiếp không có flicker
                StartCoroutine(FadeInEffect());
            }
        }
    }
    
    void Update()
    {
        // Apply wave effect
        if (enableWave && !isFlickering)
        {
            ApplyWaveEffect();
        }
        
        // Title flicker trigger
        if (enableTitleFlicker && Time.time >= nextFlickerTime && !isFlickering)
        {
            StartCoroutine(TitleFlickerEffect());
            nextFlickerTime = Time.time + flickerInterval;
        }
    }
    
    IEnumerator TitleFlickerEffect()
    {
        isFlickering = true;
        
        // Store original settings
        Vector3 originalPos = transform.localPosition;
        Color originalColor = textComponent.color;
        
        for (int i = 0; i < flickerCount; i++)
        {
            // Glitch text 1 - Red/Cyan glitch
            textComponent.text = glitchText1;
            Vector2 offset = Random.insideUnitCircle * glitchIntensity;
            transform.localPosition = originalPos + new Vector3(offset.x, offset.y, 0);
            textComponent.color = new Color(1f, 0.1f, 0.1f, 1f); // Red tint
            
            yield return new WaitForSeconds(flickerSpeed);
            
            // Glitch text 2 - Cyan/Magenta glitch
            textComponent.text = glitchText2;
            offset = Random.insideUnitCircle * glitchIntensity;
            transform.localPosition = originalPos + new Vector3(offset.x, offset.y, 0);
            textComponent.color = new Color(0.1f, 1f, 1f, 1f); // Cyan tint
            
            yield return new WaitForSeconds(flickerSpeed);
            
            textComponent.text = originalText;
            transform.localPosition = originalPos;
            textComponent.color = originalColor;
            
            yield return new WaitForSeconds(flickerSpeed * 0.3f);
        }
        
        // Final restore
        transform.localPosition = originalPos;
        textComponent.color = originalColor;
        textComponent.text = originalText;
        
        isFlickering = false;
    }
    
    void HideAllObjects()
    {
        // Ẩn additional objects (CHỈ dùng cho glitch flicker, không dùng cho fade-in)
        if (additionalFadeObjects != null)
        {
            foreach (var obj in additionalFadeObjects)
            {
                if (obj == null) continue;
                
                CanvasGroup cg = obj.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 0f;
                }
                else
                {
                    UnityEngine.UI.Graphic graphic = obj.GetComponent<UnityEngine.UI.Graphic>();
                    if (graphic != null)
                    {
                        Color col = graphic.color;
                        col.a = 0f;
                        graphic.color = col;
                    }
                }
            }
        }
    }
    
    void ShowAllObjects()
    {
        // Hiện additional objects (CHỈ dùng cho glitch flicker, không dùng cho fade-in)
        if (additionalFadeObjects != null)
        {
            foreach (var obj in additionalFadeObjects)
            {
                if (obj == null) continue;
                
                CanvasGroup cg = obj.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 1f;
                }
                else
                {
                    UnityEngine.UI.Graphic graphic = obj.GetComponent<UnityEngine.UI.Graphic>();
                    if (graphic != null)
                    {
                        Color col = graphic.color;
                        col.a = 1f;
                        graphic.color = col;
                    }
                }
            }
        }
    }
    
    IEnumerator InitialFlickerThenFadeIn()
    {
        // Delay ban đầu
        yield return new WaitForSeconds(initialDelay);
        
        // Glitch flicker ẩn hiện
        for (int i = 0; i < flickerCountBeforeFade; i++)
        {
            // Hiện
            ShowAllObjects();
            yield return new WaitForSeconds(flickerSpeedBeforeFade);
            
            // Ẩn
            HideAllObjects();
            yield return new WaitForSeconds(flickerSpeedBeforeFade);
        }
        
        // Sau khi flicker xong, fade-in mượt mà
        yield return StartCoroutine(FadeInEffect());
    }
    
    IEnumerator FadeInEffect()
    {
        // Dùng màu gốc đã lưu từ Start()
        Color originalColor = originalTextColor;
        float originalAlpha = originalColor.a;
        
        // Set text về transparent để bắt đầu fade
        textComponent.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);
        
        // Setup additional objects for fade
        System.Collections.Generic.List<CanvasGroup> canvasGroups = new System.Collections.Generic.List<CanvasGroup>();
        System.Collections.Generic.List<UnityEngine.UI.Graphic> graphics = new System.Collections.Generic.List<UnityEngine.UI.Graphic>();
        System.Collections.Generic.List<Color> originalColors = new System.Collections.Generic.List<Color>();
        
        if (additionalFadeObjects != null)
        {
            foreach (var obj in additionalFadeObjects)
            {
                if (obj == null) continue;
                
                // Try CanvasGroup first
                CanvasGroup cg = obj.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    canvasGroups.Add(cg);
                    cg.alpha = 0f;
                }
                else
                {
                    // Try Graphic (Image, Text, RawImage, etc.)
                    UnityEngine.UI.Graphic graphic = obj.GetComponent<UnityEngine.UI.Graphic>();
                    if (graphic != null)
                    {
                        graphics.Add(graphic);
                        Color graphicOriginalColor = graphic.color;
                        originalColors.Add(graphicOriginalColor);
                        graphic.color = new Color(graphicOriginalColor.r, graphicOriginalColor.g, graphicOriginalColor.b, 0f);
                    }
                }
            }
        }
        
        // Fade in
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            
            // Fade text với alpha gốc
            textComponent.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha * originalAlpha);
            
            // Fade CanvasGroups
            foreach (var cg in canvasGroups)
            {
                if (cg != null) cg.alpha = alpha;
            }
            
            // Fade Graphics
            for (int i = 0; i < graphics.Count; i++)
            {
                if (graphics[i] != null)
                {
                    Color c = originalColors[i];
                    graphics[i].color = new Color(c.r, c.g, c.b, alpha * c.a);
                }
            }
            
            yield return null;
        }
        
        // Final restore với alpha gốc
        textComponent.color = new Color(originalColor.r, originalColor.g, originalColor.b, originalAlpha);
        foreach (var cg in canvasGroups)
        {
            if (cg != null) cg.alpha = 1f;
        }
        for (int i = 0; i < graphics.Count; i++)
        {
            if (graphics[i] != null) graphics[i].color = originalColors[i];
        }
    }
    
    void ApplyWaveEffect()
    {
        textComponent.ForceMeshUpdate();
        
        TMP_TextInfo textInfo = textComponent.textInfo;
        
        for (int i = 0; i < textInfo.characterCount; i++)
        {
            if (!textInfo.characterInfo[i].isVisible) continue;
            
            int materialIndex = textInfo.characterInfo[i].materialReferenceIndex;
            int vertexIndex = textInfo.characterInfo[i].vertexIndex;
            
            Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;
            
            // Calculate wave offset for each character
            float wave = Mathf.Sin(Time.time * waveSpeed + i * 0.5f) * waveHeight;
            
            // Apply wave to all 4 vertices of the character
            vertices[vertexIndex + 0].y += wave;
            vertices[vertexIndex + 1].y += wave;
            vertices[vertexIndex + 2].y += wave;
            vertices[vertexIndex + 3].y += wave;
        }
        
        textComponent.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
    
    // Public methods
    public void SetText(string newText)
    {
        originalText = newText;
        textComponent.text = newText;
    }
    
    public void TriggerFlicker()
    {
        if (!isFlickering)
            StartCoroutine(TitleFlickerEffect());
    }
    
    public void SetFlickerInterval(float interval)
    {
        flickerInterval = interval;
    }
}
