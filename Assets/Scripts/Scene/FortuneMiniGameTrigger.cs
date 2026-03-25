using UnityEngine;

[ExecuteAlways]
public class FortuneMiniGameTrigger : MonoBehaviour
{
    [Header("Entity Theo Doi")]
    [Tooltip("Bật để trigger với bất kỳ entity isYou nào.")]
    public bool watchAnyIsYou = true;

    [Tooltip("Loại entity theo dõi khi watchAnyIsYou tắt.")]
    public ObjectName watchedObjectName = ObjectName.Chi;

    [Tooltip("Yêu cầu entity đang là isYou khi watchAnyIsYou tắt.")]
    public bool requireIsYou = true;

    [Header("Mini Game")]
    [Tooltip("Controller mini game bốc quẻ sẽ được mở khi entity chạm ô trigger.")]
    public FortuneMiniGameController miniGameController;

    [Tooltip("Thoại chạy trước khi mở mini game. Để trống nếu không cần.")]
    public DialogueSequence preMiniGameDialogue;

    [Tooltip("Khoá input game chính trong khi thoại chạy.")]
    public bool disableInputWhileDialogue = true;

    [Tooltip("Trigger chỉ chạy 1 lần.")]
    public bool triggerOnlyOnce = true;

    [Header("Grid")]
    [Tooltip("Tọa độ ô trigger. Có thể dùng SnapToGrid để canh chính xác.")]
    [SerializeField]
    private Vector2Int _gridPos;

    [Header("Gizmo")]
    public Color gizmoColor = new Color(0.4f, 0.9f, 0.9f, 0.4f);

    private bool _hasTriggered;
    private bool _waitingForLeave;
    private bool _isBusy;

    private void Awake()
    {
        SnapToGrid();
    }

    private void Start()
    {
        StartCoroutine(InitAfterFrame());
    }

    private System.Collections.IEnumerator InitAfterFrame()
    {
        yield return null;
        if (Application.isPlaying)
        {
            SnapToGrid();
            CheckNow();
        }
    }

    private void OnEnable()
    {
        if (Application.isPlaying)
            SnapToGrid();
        GameManager.OnMoveProcessed += OnMoveProcessed;
    }

    private void OnDisable()
    {
        GameManager.OnMoveProcessed -= OnMoveProcessed;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall -= DelayedSnap;
        UnityEditor.EditorApplication.delayCall += DelayedSnap;
    }

    private void DelayedSnap()
    {
        if (this == null || gameObject == null) return;
        if (!gameObject.scene.IsValid()) return;
        SnapToGrid();
    }
#endif

    [ContextMenu("Snap To Grid")]
    public void SnapToGrid()
    {
        if (GridManager.Instance != null)
        {
            _gridPos = GridManager.Instance.WorldToGrid(transform.position);
            transform.position = GridManager.Instance.GridToWorld(_gridPos);
            return;
        }

        GridConfig cfg = FindGridConfig();
        if (cfg != null)
        {
            _gridPos = cfg.WorldToGrid(transform.position);
            transform.position = cfg.GridToWorld(_gridPos);
        }
        else
        {
            _gridPos = new Vector2Int(
                Mathf.RoundToInt(transform.position.x),
                Mathf.RoundToInt(transform.position.y));
            transform.position = new Vector3(_gridPos.x, _gridPos.y, 0f);
        }
    }

    private GridConfig FindGridConfig()
    {
        GridManager gm = GridManager.Instance != null
            ? GridManager.Instance
            : FindFirstObjectByType<GridManager>(FindObjectsInactive.Include);

        if (gm != null && gm.config != null)
            return gm.config;

        GridConfig[] configs = Resources.FindObjectsOfTypeAll<GridConfig>();
        if (configs != null && configs.Length > 0)
            return configs[0];

        return null;
    }

    private void OnMoveProcessed()
    {
        if (!Application.isPlaying) return;
        if (triggerOnlyOnce && _hasTriggered) return;
        if (_isBusy) return;
        if (GameManager.Instance == null) return;

        bool isOnTile = IsWatchedEntityOnTile();

        if (isOnTile)
        {
            if (!_waitingForLeave)
            {
                _waitingForLeave = true;
                TriggerMiniGame();
            }
        }
        else
        {
            _waitingForLeave = false;
        }
    }

    public void CheckNow()
    {
        if (!Application.isPlaying) return;
        if (triggerOnlyOnce && _hasTriggered) return;
        if (_isBusy) return;
        if (GameManager.Instance == null) return;

        if (IsWatchedEntityOnTile() && !_waitingForLeave)
        {
            _waitingForLeave = true;
            TriggerMiniGame();
        }
    }

    private bool IsWatchedEntityOnTile()
    {
        if (GameManager.Instance == null)
            return false;

        if (watchAnyIsYou)
        {
            var allEntities = GameManager.Instance.GetAllEntitiesRaw();
            foreach (var entity in allEntities)
            {
                if (!IsEntityValid(entity) || entity.isText || !entity.isYou)
                    continue;

                if (entity.GetOccupiedPositions().Contains(_gridPos))
                    return true;
            }

            return false;
        }

        var entities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var entity in entities)
        {
            if (!IsEntityValid(entity) || entity.isText)
                continue;

            if (entity.objectName != watchedObjectName)
                continue;

            if (requireIsYou && !entity.isYou)
                continue;

            if (entity.GetOccupiedPositions().Contains(_gridPos))
                return true;
        }

        return false;
    }

    private static bool IsEntityValid(Entity entity)
    {
        if (ReferenceEquals(entity, null)) return false;
        if (entity == null) return false;
        return true;
    }

    private void TriggerMiniGame()
    {
        if (miniGameController == null)
        {
            Debug.LogError($"[FortuneMiniGameTrigger] '{gameObject.name}' chưa gán miniGameController.");
            return;
        }

        _hasTriggered = true;
        StartCoroutine(TriggerFlowRoutine());
    }

    private System.Collections.IEnumerator TriggerFlowRoutine()
    {
        _isBusy = true;

        if (preMiniGameDialogue != null)
            yield return PlayDialogue(preMiniGameDialogue);

        miniGameController.OpenMiniGame();
        _isBusy = false;
    }

    private System.Collections.IEnumerator PlayDialogue(DialogueSequence sequence)
    {
        if (sequence == null)
            yield break;

        if (disableInputWhileDialogue)
            InputHandler.Instance?.DisableInput();

        if (DialogueManager.Instance == null)
        {
            if (disableInputWhileDialogue)
                InputHandler.Instance?.EnableInput();
            yield break;
        }

        bool completed = false;
        DialogueManager.Instance.StartDialogue(sequence, () => completed = true);

        while (!completed)
            yield return null;

        if (disableInputWhileDialogue)
            InputHandler.Instance?.EnableInput();
    }

    private void OnDrawGizmos()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;

        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(transform.position, Vector3.one * cellSize * 0.85f);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(transform.position, Vector3.one * cellSize * 0.95f);
    }

    private void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(transform.position, Vector3.one * cellSize * 1.1f);
    }
}
