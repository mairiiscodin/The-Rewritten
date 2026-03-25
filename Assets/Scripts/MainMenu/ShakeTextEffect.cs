using UnityEngine;
using TMPro;

/// <summary>
/// Hiệu ứng rung lắc từng ký tự cho TextMeshPro
/// Mỗi ký tự rung độc lập tạo hiệu ứng sống động
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class ShakeTextEffect : MonoBehaviour
{
    [Header("Shake Settings")]
    [Tooltip("Bật/tắt hiệu ứng rung")]
    public bool enableShake = true;
    
    [Tooltip("Cường độ rung theo vị trí (pixel)")]
    [Range(0f, 10f)]
    public float shakeIntensity = 2f;
    
    [Tooltip("Tốc độ rung (Hz)")]
    [Range(0.1f, 20f)]
    public float shakeSpeed = 5f;
    
    [Header("Randomization")]
    [Tooltip("Random offset cho mỗi ký tự để không rung giống nhau")]
    public bool randomizePerCharacter = true;
    
    [Tooltip("Dùng Perlin Noise cho chuyển động tự nhiên")]
    public bool usePerlinNoise = true;
    
    [Header("Axis Control")]
    [Tooltip("Rung theo trục X")]
    public bool shakeX = true;
    
    [Tooltip("Rung theo trục Y")]
    public bool shakeY = true;
    
    private TMP_Text textComponent;
    private TMP_MeshInfo[] cachedMeshInfo;
    
    void Start()
    {
        textComponent = GetComponent<TMP_Text>();
        
        // Cache mesh info
        textComponent.ForceMeshUpdate();
        cachedMeshInfo = textComponent.textInfo.CopyMeshInfoVertexData();
    }
    
    void Update()
    {
        if (!enableShake || textComponent == null) return;
        
        ApplyShakeEffect();
    }
    
    void ApplyShakeEffect()
    {
        // Force text mesh update
        textComponent.ForceMeshUpdate();
        
        TMP_TextInfo textInfo = textComponent.textInfo;
        int characterCount = textInfo.characterCount;
        
        if (characterCount == 0) return;
        
        for (int i = 0; i < characterCount; i++)
        {
            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            
            // Skip invisible characters
            if (!charInfo.isVisible) continue;
            
            int materialIndex = charInfo.materialReferenceIndex;
            int vertexIndex = charInfo.vertexIndex;
            
            Vector3[] sourceVertices = cachedMeshInfo[materialIndex].vertices;
            Vector3[] destinationVertices = textInfo.meshInfo[materialIndex].vertices;
            
            // Calculate shake offset for this character
            Vector2 shakeOffset = CalculateShakeOffset(i);
            
            // Apply shake to all 4 vertices of the character
            destinationVertices[vertexIndex + 0] = sourceVertices[vertexIndex + 0] + new Vector3(shakeOffset.x, shakeOffset.y, 0);
            destinationVertices[vertexIndex + 1] = sourceVertices[vertexIndex + 1] + new Vector3(shakeOffset.x, shakeOffset.y, 0);
            destinationVertices[vertexIndex + 2] = sourceVertices[vertexIndex + 2] + new Vector3(shakeOffset.x, shakeOffset.y, 0);
            destinationVertices[vertexIndex + 3] = sourceVertices[vertexIndex + 3] + new Vector3(shakeOffset.x, shakeOffset.y, 0);
        }
        
        // Update mesh
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            textInfo.meshInfo[i].mesh.vertices = textInfo.meshInfo[i].vertices;
            textComponent.UpdateGeometry(textInfo.meshInfo[i].mesh, i);
        }
    }
    
    Vector2 CalculateShakeOffset(int characterIndex)
    {
        float time = Time.time * shakeSpeed;
        float offsetX = 0f;
        float offsetY = 0f;
        
        if (usePerlinNoise)
        {
            // Perlin Noise cho chuyển động mượt mà
            float randomOffset = randomizePerCharacter ? characterIndex * 10f : 0f;
            
            if (shakeX)
            {
                offsetX = (Mathf.PerlinNoise(time + randomOffset, 0f) - 0.5f) * 2f * shakeIntensity;
            }
            
            if (shakeY)
            {
                offsetY = (Mathf.PerlinNoise(0f, time + randomOffset + 50f) - 0.5f) * 2f * shakeIntensity;
            }
        }
        else
        {
            // Sin/Cos wave cho pattern đều đặn
            float randomPhase = randomizePerCharacter ? characterIndex * 0.5f : 0f;
            
            if (shakeX)
            {
                offsetX = Mathf.Sin(time + randomPhase) * shakeIntensity;
            }
            
            if (shakeY)
            {
                offsetY = Mathf.Cos(time * 1.3f + randomPhase) * shakeIntensity;
            }
        }
        
        return new Vector2(offsetX, offsetY);
    }
    
    // Public methods
    public void SetShakeEnabled(bool enabled)
    {
        enableShake = enabled;
        
        if (!enabled && textComponent != null)
        {
            // Reset về vị trí gốc
            ResetVertices();
        }
    }
    
    public void SetIntensity(float intensity)
    {
        shakeIntensity = intensity;
    }
    
    public void SetSpeed(float speed)
    {
        shakeSpeed = speed;
    }
    
    void ResetVertices()
    {
        if (textComponent == null) return;
        
        textComponent.ForceMeshUpdate();
        TMP_TextInfo textInfo = textComponent.textInfo;
        
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            textInfo.meshInfo[i].mesh.vertices = cachedMeshInfo[i].vertices;
            textComponent.UpdateGeometry(textInfo.meshInfo[i].mesh, i);
        }
    }
    
    void OnDisable()
    {
        // Reset khi disable
        ResetVertices();
    }
}

