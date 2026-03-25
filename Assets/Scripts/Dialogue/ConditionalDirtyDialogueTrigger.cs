using System.Collections;
using UnityEngine;

/// <summary>
/// DialogueTrigger kiểm tra DirtyObject - Chỉ trigger khi tất cả DirtyObject đã được dọn dẹp
/// Nếu chưa dọn hết: đẩy player lùi lại 1 bước và lặp lại dialogue
/// </summary>
public class ConditionalDirtyDialogueTrigger : MonoBehaviour
{
    [Header("Entity Theo Doi")]
    [Tooltip("Bật để trigger với BẤT KỲ entity isYou nào.")]
    public bool watchAnyIsYou = true;

    [Tooltip("Loại entity được phép trigger (chỉ dùng khi watchAnyIsYou = false).")]
    public ObjectName watchedObjectName = ObjectName.Chi;

    [Header("Hội Thoại")]
    [Tooltip("Dialogue khi chưa dọn hết bẩn")]
    public DialogueSequence notReadyDialogue;
    
    [Tooltip("Dialogue khi đã dọn hết bẩn")]
    public DialogueSequence readyDialogue;

    [Tooltip("Thờii gian chờ trước khi mở hộp thoại")]
    [Range(0f, 1f)]
    public float delayAfterMove = 0f;

    [Tooltip("Thờii gian mờ dần ẩn sau khi hoàn thành")]
    [Range(0f, 2f)]
    public float hideFadeDuration = 0.5f;

    [Header("Vị trí trên Lưới")]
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
    public Color gizmoColor = new Color(1f, 0.5f, 0f, 0.4f);

    private bool _isActive = false;
    private bool _hasTriggered = false;
    private bool _waitingForPlayerToLeave = false;
    private bool _isCompleted = false;

    public event System.Action OnCompleted;

    void Awake()
    {
        SnapToGrid();
    }

    void Start()
    {
        StartCoroutine(InitAfterFrame());
    }

    private IEnumerator InitAfterFrame()
    {
        yield return null;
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
        if (!gameObject.scene.IsValid()) return;

        SnapToGrid();
    }
#endif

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

    private System.Collections.Generic.List<Vector2Int> GetOccupiedPositions()
    {
        var list = new System.Collections.Generic.List<Vector2Int>(gridWidth * gridHeight);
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

    private void OnMoveProcessed()
    {
        if (!Application.isPlaying) return;
        if (_isActive) return;
        if (_isCompleted) return;
        if (GameManager.Instance == null) return;

        bool isOnTile = IsPlayerOnTile();

        if (isOnTile)
        {
            if (!_waitingForPlayerToLeave)
            {
                StartCoroutine(TriggerDialogue());
            }
        }
        else
        {
            _waitingForPlayerToLeave = false;
        }
    }

    private bool IsPlayerOnTile()
    {
        if (GameManager.Instance == null) return false;
        var triggerCells = new System.Collections.Generic.HashSet<Vector2Int>(GetOccupiedPositions());
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var entity in allEntities)
        {
            if (!IsWatchedEntity(entity)) continue;
            foreach (var pos in entity.GetOccupiedPositions())
            {
                if (triggerCells.Contains(pos))
                    return true;
            }
        }
        return false;
    }

    private bool IsWatchedEntity(Entity entity)
    {
        if (entity == null || !entity.isYou)
            return false;

        if (watchAnyIsYou)
            return true;

        return entity.objectName == watchedObjectName;
    }

    public void CheckNow()
    {
        if (!Application.isPlaying) return;
        if (_isActive) return;
        if (_isCompleted) return;
        if (GameManager.Instance == null) return;

        if (IsPlayerOnTile() && !_waitingForPlayerToLeave)
        {
            StartCoroutine(TriggerDialogue());
        }
    }

    /// <summary>
    /// Kiểm tra tất cả DirtyObject đã được dọn chưa
    /// </summary>
    private bool AreAllDirtyObjectsCleaned()
    {
        DirtyObject[] allDirtyObjects = FindObjectsOfType<DirtyObject>(true);
        
        foreach (var dirtyObj in allDirtyObjects)
        {
            if (dirtyObj != null && !dirtyObj.IsCleaned)
            {
                return false;
            }
        }
        
        return true;
    }

    private IEnumerator TriggerDialogue()
    {
        _isActive = true;
        _hasTriggered = true;
        _waitingForPlayerToLeave = true;

        if (delayAfterMove > 0f)
            yield return new WaitForSeconds(delayAfterMove);

        // Kiểm tra điều kiện
        bool allCleaned = AreAllDirtyObjectsCleaned();
        
        DialogueSequence dialogueToShow = allCleaned ? readyDialogue : notReadyDialogue;
        
        if (dialogueToShow == null)
        {
            Debug.LogWarning($"[ConditionalDirtyDialogueTrigger] '{gameObject.name}': Chưa gán dialogue!");
            _isActive = false;
            yield break;
        }



        // Tắt input
        InputHandler.Instance?.DisableInput();

        // Đảm bảo DialogueManager tồn tại
        if (DialogueManager.Instance == null)
        {
            new UnityEngine.GameObject("[DialogueManager]").AddComponent<DialogueManager>();
            yield return null;
        }

        if (DialogueManager.Instance == null)
        {
            Debug.LogError("[ConditionalDirtyDialogueTrigger] Không thể tạo DialogueManager!");
            InputHandler.Instance?.EnableInput();
            _isActive = false;
            yield break;
        }

        // Hiện dialogue
        DialogueManager.Instance.StartDialogue(dialogueToShow, () => OnDialogueComplete(allCleaned));
    }

    private void OnDialogueComplete(bool allCleaned)
    {
        _isActive = false;

        if (allCleaned)
        {
            // Đã dọn hết - hoàn thành
            _isCompleted = true;
            InputHandler.Instance?.EnableInput();
            

            
            StartCoroutine(FadeAndHide());
            OnCompleted?.Invoke();
        }
        else
        {
            // Chưa dọn hết - đẩy lùi và lặp lại
            StartCoroutine(PushPlayerBackAndRepeat());
        }
    }

    /// <summary>
    /// Đẩy player lùi lại 1 bước và lặp lại dialogue
    /// </summary>
    private IEnumerator PushPlayerBackAndRepeat()
    {
        // Tìm hướng để đẩy lùi (ngược hướng player đến)
        Vector2Int pushDirection = GetPushBackDirection();
        
        if (pushDirection != Vector2Int.zero && MovementController.Instance != null)
        {
            // Đẩy lùi tất cả entity người liên quan (isYou/isNguoi) đang đứng trong trigger
            bool canMove = PushBackHumanEntities(pushDirection);
            
            if (canMove)
            {
                // Đợi di chuyển xong
                yield return new WaitForSeconds(0.3f);
            }
        }
        
        // Bật input lại
        InputHandler.Instance?.EnableInput();
        
        // Reset để có thể trigger lại ngay
        _hasTriggered = false;
        _waitingForPlayerToLeave = false;
    }

    private bool PushBackHumanEntities(Vector2Int pushDirection)
    {
        if (GameManager.Instance == null || MovementController.Instance == null)
            return false;

        var triggerCells = new System.Collections.Generic.HashSet<Vector2Int>(GetOccupiedPositions());
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();

        var targets = new System.Collections.Generic.List<Entity>();
        foreach (var entity in allEntities)
        {
            if (!IsHumanLikeEntity(entity))
                continue;

            bool isInTrigger = false;
            foreach (var pos in entity.GetOccupiedPositions())
            {
                if (triggerCells.Contains(pos))
                {
                    isInTrigger = true;
                    break;
                }
            }

            if (isInTrigger)
                targets.Add(entity);
        }

        bool anyMoved = false;
        for (int i = 0; i < targets.Count; i++)
        {
            Entity target = targets[i];
            if (target == null)
                continue;

            if (MovementController.Instance.TryPushEntity(target, pushDirection))
                anyMoved = true;
        }

        if (anyMoved)
            MovementController.Instance.InvalidateCache();

        return anyMoved;
    }

    private bool IsHumanLikeEntity(Entity entity)
    {
        if (entity == null || entity.isText)
            return false;

        if (entity.isYou || entity.isNguoi)
            return true;

        if (System.Enum.TryParse<TuNguoi>(entity.objectName.ToString(), out TuNguoi nguoiType))
            return nguoiType != TuNguoi.None && nguoiType != TuNguoi.Nguoi;

        return false;
    }

    /// <summary>
    /// Tìm hướng để đẩy player lùi (dựa vào vị trí player)
    /// </summary>
    private Vector2Int GetPushBackDirection()
    {
        if (GameManager.Instance == null) return Vector2Int.zero;

        var triggerCells = new System.Collections.Generic.HashSet<Vector2Int>(GetOccupiedPositions());
        
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var entity in allEntities)
        {
            if (entity == null || !entity.isYou) continue;

            bool isInTrigger = false;
            foreach (var pos in entity.GetOccupiedPositions())
            {
                if (triggerCells.Contains(pos))
                {
                    isInTrigger = true;
                    break;
                }
            }

            if (isInTrigger)
            {
                // Tìm hướng dựa vào vị trí tương đối
                Vector3 entityPos = entity.transform.position;
                Vector3 triggerPos = transform.position;
                
                Vector3 diff = entityPos - triggerPos;
                
                // Xác định hướng chính
                if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
                {
                    // Ngang
                    return diff.x > 0 ? Vector2Int.left : Vector2Int.right;
                }
                else
                {
                    // Dọc
                    return diff.y > 0 ? Vector2Int.down : Vector2Int.up;
                }
            }
        }
        
        return Vector2Int.zero;
    }

    private IEnumerator FadeAndHide()
    {
        var sr = GetComponent<SpriteRenderer>();

        if (sr != null && hideFadeDuration > 0f)
        {
            float elapsed = 0f;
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

    void OnDrawGizmos()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);

        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(transform.position, size * 0.85f);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(transform.position, size * 0.95f);

#if UNITY_EDITOR
        bool hasNotReady = notReadyDialogue != null;
        bool hasReady = readyDialogue != null;

        GUIStyle style = new GUIStyle();
        style.normal.textColor = (hasNotReady && hasReady) ? Color.green : Color.red;
        style.fontSize = 10;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.LowerCenter;

        string status = _isCompleted ? "✓ DONE" : "DIRTY CHECK";
        string ready = hasReady ? "✓" : "✗";
        string notReady = hasNotReady ? "✓" : "✗";
        string watchTag = watchAnyIsYou ? "ANY isYou" : watchedObjectName.ToString();

        UnityEditor.Handles.Label(
            transform.position + Vector3.up * cellSize * 0.55f * gridHeight,
            $"{status}\n({_gridPos.x},{_gridPos.y})\n{watchTag}\nReady:{ready} NotReady:{notReady}",
            style);
#endif
    }

    void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);
        Gizmos.color = new Color(1f, 0.5f, 0f, 1f);
        Gizmos.DrawWireCube(transform.position, size * 1.15f);
    }
}
