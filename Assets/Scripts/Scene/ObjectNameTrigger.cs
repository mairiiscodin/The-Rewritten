using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ObjectNameTrigger - Kích hoạt / tắt active một số GameObject khi entity có objectName chỉ định
/// bước vào ô lưới này.
///
/// Cách dùng:
///   1. Tạo GameObject trống trong Scene, đặt vào ô lưới muốn trigger.
///   2. Add Component → ObjectNameTrigger.
///   3. Chọn objectName muốn theo dõi (vd: Chi, Da, TheWatcher...).
///      Hoặc bật watchAnyIsYou để trigger với BẤT KỲ entity isYou nào.
///   4. Kéo các GameObject cần bật/tắt vào danh sách targetObjects.
///   5. Chọn action: Deactivate (tắt) hoặc Activate (bật).
///   6. Chỉnh canRepeat nếu muốn trigger nhiều lần.
///
/// Nguyên lý:
///   Lắng nghe GameManager.OnMoveProcessed → so sánh GridPosition → gọi SetActive.
/// </summary>
[ExecuteAlways]
public class ObjectNameTrigger : MonoBehaviour
{
    // ─── Cấu hình Entity theo dõi ────────────────────────────────────────────
    [Header("Entity Theo Dõi")]
    [Tooltip("Bật để trigger với BẤT KỲ entity isYou nào (bỏ qua objectName bên dưới).")]
    public bool watchAnyIsYou = false;

    [Tooltip("Loại entity cần bước vào ô này để trigger (chỉ dùng khi watchAnyIsYou = false).")]
    public ObjectName watchedObjectName = ObjectName.Chi;

    // ─── Cấu hình Hành động ──────────────────────────────────────────────────
    public enum TriggerAction { Deactivate, Activate, Toggle }

    [Header("Hành Động Khi Trigger")]
    [Tooltip("Deactivate = tắt active, Activate = bật active, Toggle = đổi trạng thái.")]
    public TriggerAction action = TriggerAction.Deactivate;

    [Tooltip("Danh sách các GameObject sẽ bị tác động khi trigger kích hoạt.")]
    public List<GameObject> targetObjects = new List<GameObject>();

    // ─── Cấu hình Trigger ────────────────────────────────────────────────────
    [Header("Cài Đặt Trigger")]
    [Tooltip("Cho phép trigger lại sau khi đã kích hoạt.\n" +
             "Tắt = chỉ trigger 1 lần duy nhất trong màn chơi.")]
    public bool canRepeat = false;

    [Tooltip("Chờ trước khi thực hiện hành động (giây). 0 = thực hiện ngay lập tức.")]
    [Range(0f, 2f)]
    public float delayBeforeAction = 0f;

    // ─── Vị trí Grid ─────────────────────────────────────────────────────────
    [Header("Vị trí trên Lưới (Grid Position)")]
    [Tooltip("Tọa độ ô lưới. Tự động cập nhật khi bạn kéo thả GameObject trong Scene.")]
    [SerializeField]
    private Vector2Int _gridPos;

    // ─── Gizmo ───────────────────────────────────────────────────────────────
    [Header("Gizmo (chỉ hiện trong Editor)")]
    [Tooltip("Màu hiển thị vùng trigger trong Scene view.")]
    public Color gizmoColor = new Color(1f, 0.4f, 0.1f, 0.4f);

    // ─── Trạng thái nội bộ ───────────────────────────────────────────────────
    private bool _hasTriggered            = false;
    private bool _waitingForPlayerToLeave = false;

    // ─── Event ───────────────────────────────────────────────────────────────
    /// <summary>Bắn ngay khi hành động được thực thi.</summary>
    public event System.Action OnTriggered;

    // =========================================================================
    //  Unity Lifecycle
    // =========================================================================

    void Awake()
    {
        SnapToGrid();
    }

    void Start()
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

    // =========================================================================
    //  Grid Logic
    // =========================================================================

    [ContextMenu("Snap to Grid Now")]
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

        if (gm != null && gm.config != null) return gm.config;

        GridConfig[] configs = Resources.FindObjectsOfTypeAll<GridConfig>();
        if (configs != null && configs.Length > 0) return configs[0];

        return null;
    }

    // =========================================================================
    //  Trigger Logic
    // =========================================================================

    private void OnMoveProcessed()
    {
        if (!Application.isPlaying) return;
        if (_hasTriggered && !canRepeat) return;
        if (GameManager.Instance == null) return;

        bool isOnTile = IsWatchedEntityOnTile();

        if (isOnTile)
        {
            if (!_waitingForPlayerToLeave)
            {
                _waitingForPlayerToLeave = true;
                if (delayBeforeAction > 0f)
                    StartCoroutine(DelayedExecute());
                else
                    Execute();
            }
        }
        else
        {
            // Entity đã rời ô → reset để có thể trigger lại lần sau (nếu canRepeat = true)
            _waitingForPlayerToLeave = false;
        }
    }

    private bool IsWatchedEntityOnTile()
    {
        if (GameManager.Instance == null) return false;

        if (watchAnyIsYou)
        {
            // Theo dõi bất kỳ entity nào có isYou
            var nguoiEntities = GameManager.Instance.GetNguoiEntities();
            foreach (var entity in nguoiEntities)
            {
                if (IsEntityValid(entity) && entity.GetOccupiedPositions().Contains(_gridPos))
                    return true;
            }
        }
        else
        {
            // Theo dõi entity có objectName cụ thể
            var allEntities = GameManager.Instance.GetAllEntitiesRaw();
            foreach (var entity in allEntities)
            {
                if (IsEntityValid(entity)
                    && !entity.isText
                    && entity.objectName == watchedObjectName
                    && entity.GetOccupiedPositions().Contains(_gridPos))
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Kiểm tra entity hợp lệ theo cả C# null lẫn Unity destroyed-object.
    /// Dùng Unity operator== (so sánh với null) để bắt MissingReferenceException
    /// khi object đã bị Destroy() nhưng C# reference vẫn còn.
    /// </summary>
    private static bool IsEntityValid(Entity entity)
    {
        // Unity operator== trả về true khi object đã bị Destroy (fake-null)
        // nên dùng ReferenceEquals để check C# null trước, rồi Unity null sau.
        if (ReferenceEquals(entity, null)) return false;
        if (entity == null) return false; // Unity destroyed check
        return true;
    }

    /// <summary>
    /// Kiểm tra và trigger ngay — dùng khi khởi tạo scene hoặc gọi từ bên ngoài.
    /// </summary>
    public void CheckNow()
    {
        if (!Application.isPlaying) return;
        if (_hasTriggered && !canRepeat) return;
        if (GameManager.Instance == null) return;

        if (IsWatchedEntityOnTile() && !_waitingForPlayerToLeave)
        {
            _waitingForPlayerToLeave = true;
            Execute();
        }
    }

    private System.Collections.IEnumerator DelayedExecute()
    {
        yield return new WaitForSeconds(delayBeforeAction);
        Execute();
    }

    private void Execute()
    {
        _hasTriggered = true;

        foreach (var obj in targetObjects)
        {
            if (ReferenceEquals(obj, null)) continue;
            if (obj == null) continue; // Unity destroyed check

            switch (action)
            {
                case TriggerAction.Deactivate:
                    obj.SetActive(false);
                    DisableEntityComponent(obj);
                    break;
                case TriggerAction.Activate:
                    obj.SetActive(true);
                    EnableEntityComponent(obj);
                    break;
                case TriggerAction.Toggle:
                    bool newState = !obj.activeSelf;
                    obj.SetActive(newState);
                    if (newState) EnableEntityComponent(obj);
                    else          DisableEntityComponent(obj);
                    break;
            }
        }

        OnTriggered?.Invoke();
    }

    /// <summary>Tắt Entity component (nếu có) và xóa khỏi danh sách GameManager.</summary>
    private static void DisableEntityComponent(GameObject obj)
    {
        var entity = obj.GetComponent<Entity>();
        if (entity == null) return;
        entity.enabled = false;
        // Gỡ khỏi GameManager để không còn được tính trong rules / win check
        if (GameManager.Instance != null)
            GameManager.Instance.RemoveEntity(entity);
    }

    /// <summary>Bật lại Entity component (nếu có) và đăng ký lại với GameManager.</summary>
    private static void EnableEntityComponent(GameObject obj)
    {
        var entity = obj.GetComponent<Entity>();
        if (entity == null) return;
        entity.enabled = true;
        if (GameManager.Instance != null)
            GameManager.Instance.AddEntity(entity);
    }

    // =========================================================================
    //  Gizmos
    // =========================================================================

    void OnDrawGizmos()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;

        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(transform.position, Vector3.one * cellSize * 0.85f);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(transform.position, Vector3.one * cellSize * 0.95f);

#if UNITY_EDITOR
        bool noTargets = targetObjects == null || targetObjects.Count == 0;

        GUIStyle style = new GUIStyle();
        style.normal.textColor = noTargets ? Color.red : new Color(1f, 0.6f, 0.2f);
        style.fontSize         = 10;
        style.fontStyle        = FontStyle.Bold;
        style.alignment        = TextAnchor.LowerCenter;

        string watchLabel = watchAnyIsYou ? "ANY isYou" : watchedObjectName.ToString();
        string targetsLabel = noTargets
            ? "⚠ Chưa gán target!"
            : $"{action} × {targetObjects.Count}";
        string repeatTag = canRepeat ? " [lặp]" : " [1 lần]";

        UnityEditor.Handles.Label(
            transform.position + Vector3.up * cellSize * 0.55f,
            $"OBJ TRIGGER\n({_gridPos.x},{_gridPos.y})\n{watchLabel} → {targetsLabel}{repeatTag}",
            style);
#endif
    }

    void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 1f);
        Gizmos.DrawWireCube(transform.position, Vector3.one * cellSize * 1.1f);
    }
}

