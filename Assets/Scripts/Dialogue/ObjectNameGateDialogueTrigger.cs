using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Trigger cổng theo ObjectName:
/// - Có thể chặn khi KHÁC hoặc TRÙNG requiredObjectName (conditionMode).
/// - Khi bị chặn: phát dialogue + đẩy lùi 1 bước.
/// </summary>
[ExecuteAlways]
public class ObjectNameGateDialogueTrigger : MonoBehaviour
{
    public enum GateConditionMode
    {
        BlockIfNotRequired,
        BlockIfRequired
    }

    public enum PushBackDirectionMode
    {
        AutoFromTriggerCenter,
        Manual
    }

    public enum CardinalDirection
    {
        Up,
        Down,
        Left,
        Right
    }

    [Header("Điều Kiện")]
    [Tooltip("Chỉ ObjectName này mới được đi qua trigger mà không bị chặn.")]
    public ObjectName requiredObjectName = ObjectName.Chi;

    [Tooltip("BlockIfNotRequired: chặn khi KHÁC requiredObjectName. BlockIfRequired: chặn khi TRÙNG requiredObjectName.")]
    public GateConditionMode conditionMode = GateConditionMode.BlockIfNotRequired;

    [Header("Hội Thoại")]
    [Tooltip("Dialogue phát khi người chơi không đúng ObjectName.")]
    public DialogueSequence deniedDialogue;

    [Tooltip("Thời gian chờ trước khi mở hội thoại.")]
    [Range(0f, 1f)]
    public float delayAfterMove = 0f;

    [Header("Đẩy Lùi")]
    [Tooltip("AutoFromTriggerCenter: đẩy ra xa tâm trigger. Manual: dùng hướng cố định bên dưới.")]
    public PushBackDirectionMode pushBackDirectionMode = PushBackDirectionMode.AutoFromTriggerCenter;

    [Tooltip("Hướng đẩy lùi cố định khi dùng Manual.")]
    public CardinalDirection manualPushBackDirection = CardinalDirection.Down;

    [Tooltip("Thời gian đợi sau khi đẩy lùi để animation chạy xong.")]
    [Range(0f, 0.5f)]
    public float waitAfterPush = 0.3f;

    [Header("Vị trí trên Lưới")]
    [SerializeField]
    private Vector2Int _gridPos;

    [Header("Kích thước lưới (Grid Size)")]
    [Min(1)]
    public int gridWidth = 1;

    [Min(1)]
    public int gridHeight = 1;

    [Header("Gizmo")]
    public Color gizmoColor = new Color(1f, 0.25f, 0.25f, 0.4f);

    private bool _isActive;
    private bool _waitingForPlayerToLeave;
    private Entity _blockedPlayer;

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

    private void OnMoveProcessed()
    {
        if (!Application.isPlaying) return;
        if (_isActive) return;
        if (GameManager.Instance == null) return;

        Entity blocked = FindBlockedPlayerOnTile();

        if (blocked != null)
        {
            if (!_waitingForPlayerToLeave)
            {
                StartCoroutine(TriggerDeniedDialogue(blocked));
            }
        }
        else
        {
            _waitingForPlayerToLeave = false;
        }
    }

    public void CheckNow()
    {
        if (!Application.isPlaying) return;
        if (_isActive) return;
        if (GameManager.Instance == null) return;

        Entity blocked = FindBlockedPlayerOnTile();
        if (blocked != null && !_waitingForPlayerToLeave)
        {
            StartCoroutine(TriggerDeniedDialogue(blocked));
        }
    }

    private Entity FindBlockedPlayerOnTile()
    {
        if (GameManager.Instance == null) return null;

        var triggerCells = new HashSet<Vector2Int>(GetOccupiedPositions());
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();

        foreach (var entity in allEntities)
        {
            if (entity == null || !IsControllableEntity(entity)) continue;

            bool isOnTrigger = false;
            foreach (var pos in entity.GetOccupiedPositions())
            {
                if (triggerCells.Contains(pos))
                {
                    isOnTrigger = true;
                    break;
                }
            }

            if (isOnTrigger && ShouldBlock(entity.objectName))
                return entity;
        }

        return null;
    }

    private bool IsControllableEntity(Entity entity)
    {
        if (entity == null || GameManager.Instance == null) return false;

        return entity.isYou || GameManager.Instance.PlayerTypes.Contains(entity.objectName);
    }

    private bool ShouldBlock(ObjectName objectName)
    {
        if (conditionMode == GateConditionMode.BlockIfRequired)
            return objectName == requiredObjectName;

        return objectName != requiredObjectName;
    }

    private IEnumerator TriggerDeniedDialogue(Entity blockedPlayer)
    {
        _isActive = true;
        _waitingForPlayerToLeave = true;
        _blockedPlayer = blockedPlayer;

        if (delayAfterMove > 0f)
            yield return new WaitForSeconds(delayAfterMove);

        if (deniedDialogue == null)
        {
            Debug.LogWarning($"[ObjectNameGateDialogueTrigger] '{gameObject.name}': Chưa gán deniedDialogue.");
            yield return PushBackBlockedPlayer();
            _isActive = false;
            yield break;
        }

        InputHandler.Instance?.DisableInput();

        if (DialogueManager.Instance == null)
        {
            new GameObject("[DialogueManager]").AddComponent<DialogueManager>();
            yield return null;
        }

        if (DialogueManager.Instance == null)
        {
            Debug.LogError("[ObjectNameGateDialogueTrigger] Không thể tạo DialogueManager!");
            yield return PushBackBlockedPlayer();
            InputHandler.Instance?.EnableInput();
            _isActive = false;
            yield break;
        }

        DialogueManager.Instance.StartDialogue(deniedDialogue, OnDialogueComplete);
    }

    private void OnDialogueComplete()
    {
        StartCoroutine(FinishDeniedFlow());
    }

    private IEnumerator FinishDeniedFlow()
    {
        yield return PushBackBlockedPlayer();

        if (InputHandler.Instance != null)
            InputHandler.Instance.EnableInput();

        _isActive = false;
    }

    private IEnumerator PushBackBlockedPlayer()
    {
        if (_blockedPlayer == null)
        {
            _waitingForPlayerToLeave = false;
            yield break;
        }

        Vector2Int pushDirection = GetPushBackDirection(_blockedPlayer);

        if (pushDirection != Vector2Int.zero && MovementController.Instance != null)
        {
            bool moved = MovementController.Instance.TryPushEntity(_blockedPlayer, pushDirection);
            if (moved)
            {
                MovementController.Instance.InvalidateCache();
                if (GameManager.Instance != null)
                    GameManager.Instance.ParseRules();

                if (waitAfterPush > 0f)
                    yield return new WaitForSeconds(waitAfterPush);
            }
        }

        _waitingForPlayerToLeave = false;
        _blockedPlayer = null;
    }

    private Vector2Int GetPushBackDirection(Entity entity)
    {
        if (pushBackDirectionMode == PushBackDirectionMode.Manual)
            return ToVector2Int(manualPushBackDirection);

        return GetAutoPushBackDirection(entity);
    }

    private Vector2Int GetAutoPushBackDirection(Entity entity)
    {
        if (entity == null) return Vector2Int.zero;

        Vector3 diff = entity.transform.position - transform.position;

        if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
        {
            return diff.x > 0f ? Vector2Int.right : Vector2Int.left;
        }

        return diff.y > 0f ? Vector2Int.up : Vector2Int.down;
    }

    private Vector2Int ToVector2Int(CardinalDirection direction)
    {
        switch (direction)
        {
            case CardinalDirection.Up:
                return Vector2Int.up;
            case CardinalDirection.Down:
                return Vector2Int.down;
            case CardinalDirection.Left:
                return Vector2Int.left;
            case CardinalDirection.Right:
                return Vector2Int.right;
            default:
                return Vector2Int.zero;
        }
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
        GUIStyle style = new GUIStyle
        {
            normal = { textColor = deniedDialogue != null ? Color.red : new Color(1f, 0.6f, 0.6f) },
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.LowerCenter
        };

        string dialogMark = deniedDialogue != null ? "✓" : "✗";
        string modeLabel = conditionMode == GateConditionMode.BlockIfNotRequired ? "Block !=" : "Block ==";
        string pushLabel = pushBackDirectionMode == PushBackDirectionMode.Manual
            ? $"Push: {manualPushBackDirection}"
            : "Push: Auto";
        UnityEditor.Handles.Label(
            transform.position + Vector3.up * cellSize * 0.55f * gridHeight,
            $"OBJECT GATE\n({_gridPos.x},{_gridPos.y})\n{modeLabel} {requiredObjectName} | Dialogue: {dialogMark}\n{pushLabel}",
            style);
#endif
    }

    void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(transform.position, size * 1.15f);
    }
}
