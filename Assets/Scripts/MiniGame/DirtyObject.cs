using UnityEngine;
using System.Collections;

/// <summary>
/// Object bẩn - Khi entity có thuộc tính QUÉT chạm vào sẽ mở minigame
/// Hoàn thành minigame thì object bẩn sẽ bị ẩn
/// </summary>
public class DirtyObject : MonoBehaviour
{
    [Header("Minigame Settings")]
    [Tooltip("Từ cần ráp trong minigame")]
    public string targetWord = "SACH";
    
    [Tooltip("Thờii gian chờ trước khi mở minigame")]
    public float delayBeforeMinigame = 0.1f;
    
    private bool _isCleaning = false;
    private bool _isCleaned = false;
    
    private void OnEnable()
    {
        // Đăng ký sự kiện thắng minigame khi enable
        if (WordCollectionMiniGame.Instance != null)
        {
            WordCollectionMiniGame.Instance.OnMinigameWin += OnMinigameWin;
        }
    }
    
    private void OnDisable()
    {
        // Hủy đăng ký khi disable
        if (WordCollectionMiniGame.Instance != null)
        {
            WordCollectionMiniGame.Instance.OnMinigameWin -= OnMinigameWin;
        }
    }
    
    /// <summary>
    /// Được gọi khi có entity QUÉT chạm vào
    /// </summary>
    public void OnQuetEntityTouch(Entity quetEntity)
    {
        if (_isCleaning || _isCleaned) return;
        
        _isCleaning = true;
        
        StartCoroutine(OpenMinigameCoroutine());
    }
    
    private IEnumerator OpenMinigameCoroutine()
    {
        yield return new WaitForSeconds(delayBeforeMinigame);
        
        // Đợi cho đến khi Instance khả dụng
        float timeout = 5f;
        float elapsed = 0f;
        while (WordCollectionMiniGame.Instance == null && elapsed < timeout)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        if (WordCollectionMiniGame.Instance != null)
        {
            WordCollectionMiniGame.Instance.StartMiniGame(targetWord);
            
            // Đăng ký sự kiện nếu chưa đăng ký
            WordCollectionMiniGame.Instance.OnMinigameWin -= OnMinigameWin;
            WordCollectionMiniGame.Instance.OnMinigameWin += OnMinigameWin;
        }
        else
        {
            Debug.LogError("[DirtyObject] Không tìm thấy WordCollectionMiniGame.Instance sau khi đợi!");
            _isCleaning = false;
        }
    }
    
    /// <summary>
    /// Được gọi khi minigame thắng
    /// </summary>
    private void OnMinigameWin(string completedWord)
    {
        if (!_isCleaning) return;
        
        _isCleaned = true;
        
        // Ẩn object ngay lập tức
        gameObject.SetActive(false);
    }
    
    /// <summary>
    /// Reset object về trạng thái ban đầu
    /// </summary>
    public void ResetObject()
    {
        _isCleaning = false;
        _isCleaned = false;
        gameObject.SetActive(true);
    }
    
    public bool IsCleaned => _isCleaned;
}
