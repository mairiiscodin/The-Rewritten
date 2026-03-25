using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ConditionalDialogueTrigger — Kích hoạt hội thoại khác nhau tùy điều kiện game.
///
/// Ví dụ: Khi cửa đang ĐÓNG → hiện thoại "Cửa bị khóa rồi..."
///         Khi cửa đang MỞ  → hiện thoại "Ồ, cửa mở rồi!"
///
/// Nguyên lý: Strategy Pattern — duyệt danh sách điều kiện từ trên xuống,
///            dùng DialogueSequence đầu tiên có điều kiện thỏa mãn.
///            Nếu không có điều kiện nào khớp → dùng fallbackSequence (nếu có).
///
/// Cách thiết lập:
///   1. Tạo GameObject → Add Component → ConditionalDialogueTrigger.
///   2. Thêm entries vào danh sách "Conditional Entries":
///      - Chọn ConditionType phù hợp (VD: DoorClosed / DoorOpen).
///      - Kéo DoorEntity cần kiểm tra vào trường "Target Door" (nếu condition liên quan đến cửa).
///      - Kéo DialogueSequence asset tương ứng.
///   3. (Tùy chọn) Kéo dialogueSequence vào "Fallback Sequence" để dùng khi không khớp.
///   4. Kéo GameObject vào đúng ô lưới muốn trigger.
/// </summary>
[ExecuteAlways]
public class ConditionalDialogueTrigger : MonoBehaviour
{
    // =========================================================================
    //  INNER TYPES
    // =========================================================================

    /// <summary>
    /// Các loại điều kiện có thể kiểm tra.
    /// Thêm case mới vào enum + EvaluateCondition() khi cần mở rộng.
    /// </summary>
    public enum ConditionType
    {
        /// <summary>Luôn đúng — dùng làm fallback theo thứ tự trong danh sách.</summary>
        Always,
        /// <summary>Cửa được chỉ định đang ở trạng thái ĐÓNG (DoorState.Closed).</summary>
        DoorClosed,
        /// <summary>Cửa được chỉ định đang ở trạng thái MỞ (DoorState.Open).</summary>
        DoorOpen,
        /// <summary>Cửa được chỉ định ở trạng thái NONE (không có luật).</summary>
        DoorNone,
        /// <summary>Cửa được chỉ định đã biến mất (player bước vào → ẩn).</summary>
        DoorDisappeared,
        /// <summary>Đang có luật CỬA ĐANG MỞ trong GameManager (bất kỳ cửa nào trong scene).</summary>
        AnyDoorOpenRule,
        /// <summary>Đang có luật CỬA ĐANG ĐÓNG trong GameManager (bất kỳ cửa nào trong scene).</summary>
        AnyDoorCloseRule,
    }

    /// <summary>
    /// Một cặp gồm điều kiện + dialogue sẽ phát nếu điều kiện đúng.
    /// </summary>
    [System.Serializable]
    public class ConditionalEntry
    {
        [Tooltip("Loại điều kiện để kiểm tra.")]
        public ConditionType conditionType = ConditionType.DoorClosed;

        [Tooltip("DoorEntity cần kiểm tra (chỉ cần cho DoorClosed / DoorOpen / DoorNone / DoorDisappeared).")]
        public DoorEntity targetDoor;

        [Tooltip("DialogueSequence sẽ phát nếu điều kiện này thỏa mãn.")]
        public DialogueSequence sequence;
    }

    // =========================================================================
    //  INSPECTOR
    // =========================================================================

    [Header("Điều Kiện & Hội Thoại")]
    [Tooltip("Danh sách các cặp (ĐiềuKiện → Sequence). Duyệt từ trên xuống, dùng cái đầu tiên thỏa mãn.")]
    public List<ConditionalEntry> conditionalEntries = new List<ConditionalEntry>();

    [Tooltip("Sequence dự phòng nếu không có điều kiện nào thỏa mãn. Để trống = không phát gì.")]
    public DialogueSequence fallbackSequence;

    [Header("Hành Vi Trigger")]
    [Tooltip("Cho phép trigger lại sau khi đã xem xong. Tắt = chỉ trigger 1 lần.")]
    public bool canRepeat = false;

    [Tooltip("Chờ trước khi mở hộp thoại (giây). 0 = hiện ngay.")]
    [Range(0f, 1f)]
    public float delayAfterMove = 0f;

    [Tooltip("Sau khi đọc xong thoại, khối trigger tự ẩn đi.")]
    public bool hideAfterDialogue = false;

    [Tooltip("Thời gian mờ dần ẩn (giây). 0 = ẩn ngay lập tức.")]
    [Range(0f, 2f)]
    public float hideFadeDuration = 0.5f;

    [Header("Vị trí trên Lưới (Grid Position)")]
    [Tooltip("Tọa độ ô lưới. Tự động cập nhật khi kéo thả trong Scene.")]
    [SerializeField]
    private Vector2Int _gridPos;

    [Header("Kích thước lưới (Grid Size)")]
    [Tooltip("Độ rộng của trigger (tính theo số ô).")]
    [Min(1)]
    public int gridWidth = 1;

    [Tooltip("Độ cao của trigger (tính theo số ô).")]
    [Min(1)]
    public int gridHeight = 1;

    [Header("Gizmo")]
    [Tooltip("Màu hiển thị vùng trigger trong Scene view.")]
    public Color gizmoColor = new Color(1f, 0.7f, 0.2f, 0.4f); // cam vàng — phân biệt với DialogueTrigger xanh

    // =========================================================================
    //  PRIVATE STATE
    // =========================================================================

    private bool _hasTriggered = false;
    private bool _isActive     = false;
    private bool _waitingForPlayerToLeave = false; // Ngăn loop liên tục khi canRepeat = true

    /// <summary>
    /// Sequence được phát lần cuối cùng.
    /// Dùng để phát hiện khi điều kiện thay đổi trong khi player vẫn đứng trên ô:
    /// nếu resolved sequence khác _lastPlayedSequence → trigger lại dù _hasTriggered = true.
    /// </summary>
    private DialogueSequence _lastPlayedSequence = null;


    /// <summary>
    /// </summary>
    public event System.Action<DialogueSequence> OnCompleted;

    void Awake()
    {
        SnapToGrid();
    }

    void Start()
    {
        // Chờ 1 frame để GameManager.Start() chạy xong (rules đã parse, entity đã đăng ký).
        // Sau đó kiểm tra: nếu player đã đứng sẵn trên ô này → trigger luôn.
        StartCoroutine(InitAfterFrame());
    }

    private IEnumerator InitAfterFrame()
    {
        yield return null; // Chờ 1 frame
        if (Application.isPlaying)
        {
            SnapToGrid();
            CheckNow();
        }
    }

    void OnEnable()
    {
        if (Application.isPlaying)
            SnapToGrid();
        GameManager.OnMoveProcessed += OnMoveProcessed;
    }

    void OnDisable()
    {
        GameManager.OnMoveProcessed -= OnMoveProcessed;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall -= DoDelayCall;
        UnityEditor.EditorApplication.delayCall += DoDelayCall;
    }

    private void DoDelayCall()
    {
        if (this == null || gameObject == null) return;
        if (!gameObject.scene.IsValid()) return; // KHÔNG sửa Prefab

        SnapToGrid();

        // Clean null entries để tránh lỗi SerializedObjectNotCreatableException
        if (conditionalEntries != null)
        {
            conditionalEntries.RemoveAll(entry => entry == null);
        }

        if (conditionalEntries == null || conditionalEntries.Count == 0)
        {
            Debug.LogWarning($"[ConditionalDialogueTrigger] '{gameObject.name}': " +
                             "Chưa có entry nào trong danh sách điều kiện!");
        }
    }
#endif

    // =========================================================================
    //  GRID SNAP
    // =========================================================================

    [ContextMenu("Snap to Grid Now")]
    public void SnapToGrid()
    {
        Vector3 centerOffset = GetCenterOffset();

        if (GridManager.Instance != null)
        {
            _gridPos = GridManager.Instance.WorldToGrid(transform.position - centerOffset);
            transform.position = GridManager.Instance.GridToWorld(_gridPos) + centerOffset;
            return;
        }

        GridConfig cfg = FindGridConfig();
        if (cfg != null)
        {
            _gridPos = cfg.WorldToGrid(transform.position - centerOffset);
            transform.position = cfg.GridToWorld(_gridPos) + centerOffset;
        }
        else
        {
            _gridPos = new Vector2Int(
                Mathf.RoundToInt(transform.position.x - centerOffset.x),
                Mathf.RoundToInt(transform.position.y - centerOffset.y));
            transform.position = new Vector3(_gridPos.x, _gridPos.y, 0f) + centerOffset;
        }
    }

    private Vector3 GetCenterOffset()
    {
        float cellSize = 1f;
        if (GridManager.Instance != null)
        {
            cellSize = GridManager.Instance.GetCellSize();
        }
        else
        {
            GridConfig cfg = FindGridConfig();
            if (cfg != null) cellSize = cfg.cellSize;
        }

        return new Vector3((gridWidth - 1) * cellSize * 0.5f, (gridHeight - 1) * cellSize * 0.5f, 0f);
    }

    private List<Vector2Int> GetOccupiedPositions()
    {
        var list = new List<Vector2Int>(gridWidth * gridHeight);
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                list.Add(_gridPos + new Vector2Int(x, y));
            }
        }
        return list;
    }

    private GridConfig FindGridConfig()
    {
        GridManager gm = GridManager.Instance != null
            ? GridManager.Instance
            : FindFirstObjectByType<GridManager>(FindObjectsInactive.Include);

        if (gm != null && gm.config != null)
            return gm.config;

        var configs = Resources.FindObjectsOfTypeAll<GridConfig>();
        if (configs != null && configs.Length > 0)
            return configs[0];

        return null;
    }

    // =========================================================================
    //  TRIGGER LOGIC
    // =========================================================================

    private void OnMoveProcessed()
    {
        if (!Application.isPlaying)      return;
        if (_isActive)                    return; // Đang hiện thoại → bỏ qua
        if (GameManager.Instance == null) return;

        // Trì hoãn một chút để đảm bảo DoorEntity.OnMoveProcessed hoặc các logic môi trường khác xử lý xong trước
        StartCoroutine(DeferredCheckOnMove());
    }

    private IEnumerator DeferredCheckOnMove()
    {
        yield return new WaitForEndOfFrame(); // Đợi đến cuối frame

        if (_isActive || GameManager.Instance == null) yield break;

        if (IsPlayerOnTile())
        {
            // Resolve sequence theo điều kiện HIỆN TẠI
            DialogueSequence resolved = ResolveSequence();

            bool conditionChanged = (resolved != _lastPlayedSequence);
            
            // Các trường hợp nên trigger:
            bool shouldTrigger = !_hasTriggered 
                                 || conditionChanged 
                                 || (canRepeat && !_waitingForPlayerToLeave);

            if (shouldTrigger && resolved != null)
                StartCoroutine(TriggerDialogue());
        }
        else
        {
            // Player rời khỏi ô => reset cờ
            _waitingForPlayerToLeave = false;
        }
    }

    private bool IsPlayerOnTile()
    {
        if (GameManager.Instance == null) return false;
        var triggerCells = new HashSet<Vector2Int>(GetOccupiedPositions());
        
        // Chỉ entity đang được điều khiển (isYou) mới có thể trigger
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var entity in allEntities)
        {
            if (entity != null && entity.isYou)
            {
                foreach (var pos in entity.GetOccupiedPositions())
                {
                    if (triggerCells.Contains(pos))
                        return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Kiểm tra và trigger ngay nếu player đang đứng trên ô này.
    /// Dùng cho:
    ///   - Khởi tạo scene (Start → InitAfterFrame → CheckNow)
    ///   - Gọi từ bên ngoài khi trigger được kích hoạt động
    /// </summary>
    public void CheckNow()
    {
        if (!Application.isPlaying) return;
        if (_isActive)              return;
        if (GameManager.Instance == null) return;

        if (IsPlayerOnTile())
        {
            DialogueSequence resolved = ResolveSequence();
            bool conditionChanged = (resolved != _lastPlayedSequence);
            bool shouldTrigger    = !_hasTriggered 
                                    || conditionChanged 
                                    || (canRepeat && !_waitingForPlayerToLeave);

            if (shouldTrigger && resolved != null)
            {
                StartCoroutine(TriggerDialogue());
            }
        }
    }


    /// <summary>
    /// Chọn DialogueSequence phù hợp dựa trên điều kiện hiện tại.
    /// Duyệt list từ trên xuống, trả về sequence đầu tiên thỏa mãn.
    /// Trả về null nếu không có gì khớp (cả fallback cũng null).
    /// </summary>
    private DialogueSequence ResolveSequence()
    {
        // Clean null entries trước khi duyệt
        if (conditionalEntries != null)
        {
            conditionalEntries.RemoveAll(entry => entry == null);
            
            foreach (var entry in conditionalEntries)
            {
                if (entry.sequence == null) continue;
                if (EvaluateCondition(entry))
                {
                    return entry.sequence;
                }
            }
        }

        // Không khớp → dùng fallback
        return fallbackSequence;
    }

    /// <summary>
    /// Đánh giá một điều kiện cụ thể. Trả về true nếu thỏa mãn.
    /// Strategy pattern: thêm case mới vào đây khi muốn hỗ trợ điều kiện mới.
    /// </summary>
    private bool EvaluateCondition(ConditionalEntry entry)
    {
        switch (entry.conditionType)
        {
            case ConditionType.Always:
                return true;

            // ── Điều kiện liên quan đến DoorEntity cụ thể ──────────────
            case ConditionType.DoorClosed:
                return CheckDoorState(entry.targetDoor, DoorEntity.DoorState.Closed);

            case ConditionType.DoorOpen:
                return CheckDoorState(entry.targetDoor, DoorEntity.DoorState.Open);

            case ConditionType.DoorNone:
                return CheckDoorState(entry.targetDoor, DoorEntity.DoorState.None);

            case ConditionType.DoorDisappeared:
                if (entry.targetDoor == null)
                {
                    Debug.LogWarning($"[ConditionalDialogueTrigger] '{gameObject.name}': " +
                                     "Điều kiện DoorDisappeared yêu cầu gán 'Target Door'!");
                    return false;
                }
                return entry.targetDoor.HasDisappeared;

            // ── Điều kiện liên quan đến GameManager Rules ──────────────
            case ConditionType.AnyDoorOpenRule:
                return GameManager.Instance != null &&
                       GameManager.Instance.DoorOpenTypes.Count > 0;

            case ConditionType.AnyDoorCloseRule:
                return GameManager.Instance != null &&
                       GameManager.Instance.DoorCloseTypes.Count > 0;

            default:
                return false;
        }
    }

    /// <summary>
    /// Helper: Kiểm tra DoorEntity có ở trạng thái mong muốn không.
    /// </summary>
    private bool CheckDoorState(DoorEntity door, DoorEntity.DoorState expectedState)
    {
        if (door == null)
        {
            Debug.LogWarning($"[ConditionalDialogueTrigger] '{gameObject.name}': " +
                             $"Điều kiện '{expectedState}' yêu cầu gán 'Target Door'!");
            return false;
        }
        return door.CurrentState == expectedState;
    }

    private IEnumerator TriggerDialogue()
    {
        _isActive     = true;
        _hasTriggered = true;
        _waitingForPlayerToLeave = true;

        if (delayAfterMove > 0f)
            yield return new WaitForSeconds(delayAfterMove);

        // Resolve sequence ở đây — đúng lúc player đứng vào ô
        // (điều kiện có thể khác so với lúc OnMoveProcessed bắt đầu, nếu delay > 0)
        DialogueSequence chosen = ResolveSequence();
        if (chosen == null)
        {
            _isActive = false;
            yield break;
        }

        InputHandler.Instance?.DisableInput();

        if (DialogueManager.Instance == null)
        {
            new UnityEngine.GameObject("[DialogueManager]").AddComponent<DialogueManager>();
            yield return null;
        }

        if (DialogueManager.Instance == null)
        {
            Debug.LogError("[ConditionalDialogueTrigger] Không thể tạo DialogueManager! Bật lại input.");
            InputHandler.Instance?.EnableInput();
            _isActive = false;
            yield break;
        }

        DialogueManager.Instance.StartDialogue(chosen, () => OnDialogueComplete(chosen));
    }

    private void OnDialogueComplete(DialogueSequence played)
    {
        _isActive = false;

        // Ghi nhớ sequence vừa phát — dùng để phát hiện điều kiện thay đổi
        _lastPlayedSequence = played;

        InputHandler.Instance?.EnableInput();

        if (hideAfterDialogue)
            StartCoroutine(FadeAndHide());

        OnCompleted?.Invoke(played);

        // Kiểm tra ngay sau khi thoại xong:
        // Nếu player vẫn đứng trên ô VÀ điều kiện đã thay đổi (sequence khác) → trigger lại.
        // Chỉ trigger auto nếu có thay đổi điều kiện, canRepeat không trigger tự động mà phải bước ra vào lại.
        if (!hideAfterDialogue && IsPlayerOnTile())
        {
            DialogueSequence nowResolved = ResolveSequence();
            bool conditionChanged = (nowResolved != null && nowResolved != _lastPlayedSequence);

            if (conditionChanged)
            {
                StartCoroutine(TriggerDialogue());
            }
        }
    }

    private IEnumerator FadeAndHide()
    {
        var sr = GetComponent<SpriteRenderer>();

        if (sr != null && hideFadeDuration > 0f)
        {
            float elapsed    = 0f;
            Color startColor = sr.color;

            while (elapsed < hideFadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / hideFadeDuration);
                sr.color = new Color(startColor.r, startColor.g, startColor.b,
                                     Mathf.Lerp(startColor.a, 0f, t));
                yield return null;
            }

            sr.color = new Color(startColor.r, startColor.g, startColor.b, 0f);
        }

        gameObject.SetActive(false);
    }

    // =========================================================================
    //  GIZMOS
    // =========================================================================

    void OnDrawGizmos()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);

        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(transform.position, size * 0.85f);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(transform.position, size * 0.95f);

#if UNITY_EDITOR
        int  entryCount = conditionalEntries?.Count ?? 0;
        bool hasEntries = entryCount > 0;

        GUIStyle style = new GUIStyle
        {
            normal    = { textColor = hasEntries ? new Color(1f, 0.85f, 0.2f) : Color.red },
            fontSize  = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.LowerCenter
        };

        string entrySummary = hasEntries
            ? $"{entryCount} điều kiện" + (fallbackSequence != null ? " + fallback" : "")
            : "⚠ Chưa có entry!";

        string repeatTag = canRepeat ? " [lặp]" : " [1 lần]";
        string hideTag   = hideAfterDialogue ? " [ẩn sau]" : "";

        UnityEditor.Handles.Label(
            transform.position + Vector3.up * cellSize * 0.55f * gridHeight,
            $"IF-DIALOGUE\n({_gridPos.x},{_gridPos.y})\n{entrySummary}{repeatTag}{hideTag}",
            style);
#endif
    }

    void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);
        Gizmos.color = new Color(1f, 0.7f, 0.2f, 1f);
        Gizmos.DrawWireCube(transform.position, size * 1.15f);
    }
}
