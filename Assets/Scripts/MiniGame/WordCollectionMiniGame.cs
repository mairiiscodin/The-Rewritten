using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// MiniGame nhặt chữ cái ráp vào khay với gamefeel đã cải thiện
/// Tự động disable/enable input khi mở/đóng
/// </summary>
public class WordCollectionMiniGame : MonoBehaviour
{
    public static WordCollectionMiniGame Instance;

    [Header("UI Canvas & Panels")]
    public GameObject miniGamePanel;
    
    [Header("Animation")]
    [Tooltip("Thờii gian fade in/out panel")]
    public float fadeDuration = 0.3f;
    
    [Tooltip("Thờii gian delay trước khi đóng sau khi thắng")]
    public float winDelay = 1.0f;
    
    [Tooltip("Thờii gian delay trước khi reset sau khi sai")]
    public float wrongDelay = 0.8f;
    
    [Header("Slot Management")]
    public SlotContainerManager slotContainerManager;
    
    [Header("Letter Management")]
    public Transform letterContainer;

    [Header("Random Letters")]
    [Tooltip("Random lai chu tren cac pickup letter moi lan reset.")]
    public bool randomizePickupLetters = true;

    [Tooltip("Dam bao chu can co cua targetWord luon xuat hien trong pool.")]
    public bool forceIncludeTargetLetters = true;

    [Tooltip("Tap ky tu random them de tao nhieu lua chon.")]
    public string extraLetterPool = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    
    [Header("Trạng thái Game")]
    public string targetWord = "SACH";
    
    private List<PickupLetter> _selectedLetters = new List<PickupLetter>();
    private CanvasGroup _panelCanvasGroup;
    private bool _isProcessing = false;
    private bool _isGameActive = false;
    private PickupLetter[] _allLetters = System.Array.Empty<PickupLetter>();

    public System.Action<string> OnMinigameWin;
    public System.Action OnMinigameLose;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        
        // Setup CanvasGroup cho panel
        if (miniGamePanel != null)
        {
            _panelCanvasGroup = miniGamePanel.GetComponent<CanvasGroup>();
            if (_panelCanvasGroup == null)
            {
                _panelCanvasGroup = miniGamePanel.AddComponent<CanvasGroup>();
            }
            
            // Đảm bảo panel tắt khi start
            miniGamePanel.SetActive(false);
        }
    }

    /// <summary>
    /// Bắt đầu minigame - tự động disable input
    /// </summary>
    public void StartMiniGame(string targetWordToWin)
    {
        if (_isGameActive)
        {
            Debug.LogWarning("[WordCollectionMiniGame] Minigame đang chạy, không thể start lại!");
            return;
        }
        
        targetWord = targetWordToWin.ToUpper();
        _isGameActive = true;
        
        // Disable input trước khi mở
        DisableGameInput();
        
        SetupSlots();
        StartCoroutine(FadeInPanel());
        
        Debug.Log($"[WordCollectionMiniGame] Bắt đầu game: '{targetWord}'");
    }
    
    /// <summary>
    /// Disable input của game chính
    /// </summary>
    private void DisableGameInput()
    {
        if (InputHandler.Instance != null)
        {
            InputHandler.Instance.DisableInput();
            Debug.Log("[WordCollectionMiniGame] Đã disable input game chính");
        }
    }
    
    /// <summary>
    /// Enable input của game chính
    /// </summary>
    private void EnableGameInput()
    {
        if (InputHandler.Instance != null)
        {
            InputHandler.Instance.EnableInput();
            Debug.Log("[WordCollectionMiniGame] Đã enable input game chính");
        }
    }
    
    private IEnumerator FadeInPanel()
    {
        _isProcessing = true;
        miniGamePanel.SetActive(true);
        
        // Reset game trước khi hiện
        ResetGame();
        
        // Fade in
        _panelCanvasGroup.alpha = 0f;
        float elapsed = 0f;
        
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            _panelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            yield return null;
        }
        
        _panelCanvasGroup.alpha = 1f;
        _isProcessing = false;
    }
    
    private IEnumerator FadeOutPanel()
    {
        _isProcessing = true;
        
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            _panelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            yield return null;
        }
        
        _panelCanvasGroup.alpha = 0f;
        miniGamePanel.SetActive(false);
        _isProcessing = false;
    }
    
    private void SetupSlots()
    {
        if (slotContainerManager == null)
        {
            slotContainerManager = FindObjectOfType<SlotContainerManager>();
        }
        
        if (slotContainerManager != null)
        {
            slotContainerManager.ValidateSlots();
        }

        CacheLetters();
    }

    public void ResetGame()
    {
        _selectedLetters.Clear();
        
        if (slotContainerManager != null)
        {
            slotContainerManager.ClearAllSlots();
        }
        
        // Hiện lại tất cả nút chữ cái
        CacheLetters();
        if (randomizePickupLetters)
            RandomizePickupLetters();

        if (_allLetters != null)
        {
            foreach (PickupLetter letter in _allLetters)
            {
                letter.ResetLetter();
            }
        }
        
        _isProcessing = false;
    }
    
    /// <summary>
    /// Đóng minigame - tự động enable input. An toàn để gọi nhiều lần.
    /// </summary>
    public void CloseMiniGame()
    {
        if (!_isGameActive)
        {
            // Đề phòng bị kẹt: dù game không active vẫn enable input
            EnableGameInput();
            return;
        }
        StartCoroutine(CloseMiniGameCoroutine());
    }
    
    private IEnumerator CloseMiniGameCoroutine()
    {
        // Fade out panel
        if (miniGamePanel != null && miniGamePanel.activeSelf)
        {
            yield return FadeOutPanel();
        }
        
        ResetGame();
        _isGameActive = false;
        
        // LUÔN enable input, dù có lỗi gì cũng không bị kẹt
        EnableGameInput();
        
        // Parse lại luật để sync trạng thái entity sau khi minigame kết thúc
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ParseRules();
            Debug.Log("[WordCollectionMiniGame] Đã ParseRules() lại sau khi đóng minigame.");
        }
    }

    public void OnLetterClicked(PickupLetter letter)
    {
        if (_isProcessing) return;
        
        if (slotContainerManager == null) return;
        
        int nextSlotIndex = _selectedLetters.Count;
        
        if (nextSlotIndex >= targetWord.Length) return;
        
        SlotManager targetSlot = slotContainerManager.GetSlot(nextSlotIndex);
        if (targetSlot == null) return;

        _selectedLetters.Add(letter);
        
        bool success = targetSlot.FillLetter(letter.LetterValue);
        
        if (success)
        {
            letter.MarkAsPicked();
            
            if (_selectedLetters.Count == targetWord.Length)
            {
                StartCoroutine(CheckWinConditionDelayed());
            }
        }
        else
        {
            _selectedLetters.RemoveAt(_selectedLetters.Count - 1);
        }
    }
    
    private IEnumerator CheckWinConditionDelayed()
    {
        _isProcessing = true;
        
        yield return new WaitForSeconds(0.3f);
        
        string currentWord = slotContainerManager.GetCurrentWord();
        
        if (currentWord == targetWord)
        {
            yield return StartCoroutine(WinAnimation());
        }
        else
        {
            yield return StartCoroutine(WrongAnimation());
        }
    }
    
    private IEnumerator WinAnimation()
    {
        Debug.Log($"[WordCollectionMiniGame] THẮNG! Từ đúng: '{targetWord}'");
        
        // Phase 1: Swing animation các slot
        int slotCount = slotContainerManager.GetTotalSlotCount();
        for (int i = 0; i < slotCount; i++)
        {
            SlotManager slot = slotContainerManager.GetSlot(i);
            if (slot != null) StartCoroutine(slot.SwingAnimation());
        }
        yield return new WaitForSeconds(0.6f);
        
        // Phase 2: Win scale animation
        for (int i = 0; i < slotCount; i++)
        {
            SlotManager slot = slotContainerManager.GetSlot(i);
            if (slot != null) StartCoroutine(slot.WinScaleAnimation());
        }
        yield return new WaitForSeconds(0.5f);
        
        // Phase 3: Gọi event thắng ra ngoài (Xoá rác, tăng điểm...)
        OnMinigameWin?.Invoke(targetWord);
        
        // Phase 4: Chờ winDelay rồi đóng lại (ít nhất 0s)
        float extraWait = Mathf.Max(0f, winDelay);
        yield return new WaitForSeconds(extraWait);
        
        // Phase 5: Đóng panel và BẮT BUỘC enable lại input
        yield return StartCoroutine(CloseMiniGameCoroutine());
    }
    
    private IEnumerator WrongAnimation()
    {
        Debug.Log($"[WordCollectionMiniGame] SAI!");
        
        int slotCount = slotContainerManager.GetTotalSlotCount();
        for (int i = 0; i < slotCount; i++)
        {
            SlotManager slot = slotContainerManager.GetSlot(i);
            if (slot != null)
            {
                StartCoroutine(slot.ShakeAnimation());
                StartCoroutine(slot.WrongFlashAnimation());
            }
        }
        
        yield return new WaitForSeconds(wrongDelay);
        
        ResetGame();
        _isProcessing = false;
        
        OnMinigameLose?.Invoke();
    }

    private void CacheLetters()
    {
        if (letterContainer != null)
            _allLetters = letterContainer.GetComponentsInChildren<PickupLetter>(true);
        else
            _allLetters = FindObjectsOfType<PickupLetter>(true);
    }

    private void RandomizePickupLetters()
    {
        if (_allLetters == null || _allLetters.Length == 0)
            return;

        List<string> randomized = BuildRandomizedLetterPool(_allLetters.Length);
        if (randomized.Count == 0)
            return;

        Shuffle(randomized);

        int limit = Mathf.Min(_allLetters.Length, randomized.Count);
        for (int i = 0; i < limit; i++)
        {
            if (_allLetters[i] != null)
                _allLetters[i].SetLetterValue(randomized[i]);
        }
    }

    private List<string> BuildRandomizedLetterPool(int count)
    {
        var result = new List<string>(count);
        if (count <= 0)
            return result;

        if (forceIncludeTargetLetters)
        {
            foreach (char c in targetWord)
            {
                if (char.IsWhiteSpace(c))
                    continue;

                if (result.Count >= count)
                    break;

                result.Add(char.ToUpperInvariant(c).ToString());
            }
        }

        string pool = BuildExtraPool();
        while (result.Count < count)
        {
            int idx = Random.Range(0, pool.Length);
            result.Add(pool[idx].ToString());
        }

        return result;
    }

    private string BuildExtraPool()
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(extraLetterPool))
        {
            foreach (char c in extraLetterPool)
            {
                if (char.IsWhiteSpace(c))
                    continue;

                sb.Append(char.ToUpperInvariant(c));
            }
        }

        if (sb.Length == 0)
            sb.Append("ABCDEFGHIJKLMNOPQRSTUVWXYZ");

        return sb.ToString();
    }

    private static void Shuffle(List<string> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
    
    public void RemoveLastLetter()
    {
        if (_isProcessing || _selectedLetters.Count == 0 || slotContainerManager == null) return;
        
        int lastIdx = _selectedLetters.Count - 1;
        PickupLetter letterToRestore = _selectedLetters[lastIdx];
        
        _selectedLetters.RemoveAt(lastIdx);
        
        letterToRestore.ResetLetter();
        
        SlotManager lastSlot = slotContainerManager.GetSlot(lastIdx);
        if (lastSlot != null)
        {
            lastSlot.ClearSlot();
        }
    }

    public string GetCurrentWord()
    {
        if (slotContainerManager != null)
        {
            return slotContainerManager.GetCurrentWord();
        }
        return "";
    }
    
    public bool IsGameActive => _isGameActive;
}
