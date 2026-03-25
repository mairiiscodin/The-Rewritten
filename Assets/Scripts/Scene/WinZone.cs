using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// WinZone - Khối trigger hoàn thành màn chơi với hiệu ứng Fade.
///
/// Cách dùng:
///   1. Tạo GameObject trống trong Scene, đặt vào ô lưới muốn trigger.
///   2. Add Component → WinZone.
///   3. Điền targetSceneName = tên scene muốn chuyển đến (VD: "Cutscene", "Level2").
///   4. Đảm bảo scene đó đã có trong Build Settings (File → Build Settings).
///   5. Đặt SceneTransitionManager vào scene đầu tiên (hoặc bất kỳ scene nào khởi động,
///      nó dùng DontDestroyOnLoad nên sẽ tồn tại xuyên scene).
///
/// Nguyên lý:
///   Game là grid-based → không dùng Physics Collider.
///   WinZone lắng nghe GameManager.OnMoveProcessed (bắn sau mỗi bước đi),
///   kiểm tra overlap tọa độ grid với entity có isYou=true → gọi SceneTransition.Load().
/// </summary>
[ExecuteAlways]
public class WinZone : MonoBehaviour
{
    // ─── Cấu hình chuyển Scene ───────────────────────────────────────────────
    [Header("Chuyển Cảnh (Scene Transition)")]
    [Tooltip("Tên scene muốn chuyển đến khi thắng. VD: 'Cutscene', 'Level2', 'MainMenu'.\n" +
             "Scene phải được thêm vào Build Settings (File → Build Settings).")]
    public string targetSceneName = "";

    [Header("Pre Win Flow")]
    [Tooltip("Object sẽ hiện ra trước khi chạy thoại rồi mới chuyển scene.")]
    public GameObject objectToShowBeforeDialogue;

    [Tooltip("Thoại chạy trước khi chuyển scene. Để trống nếu không cần.")]
    public DialogueSequence dialogueBeforeSceneChange;

    [Tooltip("Thời gian chờ sau khi hiện object (trước khi chạy thoại).")]
    [Range(0f, 3f)]
    public float delayAfterShowObject = 0f;

    // ─── Vị trí Grid ─────────────────────────────────────────────────────────
    [Header("Vị trí trên Lưới (Grid Position)")]
    [Tooltip("Tọa độ ô lưới. Tự động cập nhật khi bạn kéo thả GameObject trong Scene.")]
    [SerializeField]
    private Vector2Int _gridPos;

    [Header("Kích thước vùng thắng (Grid Size)")]
    [Tooltip("Độ rộng vùng thắng (tính theo số ô).")]
    [Min(1)]
    public int gridWidth = 1;

    [Tooltip("Độ cao vùng thắng (tính theo số ô).")]
    [Min(1)]
    public int gridHeight = 1;

    // ─── Hiển thị Gizmo ──────────────────────────────────────────────────────
    [Header("Gizmo (chỉ hiện trong Editor)")]
    [Tooltip("Màu hiển thị vùng trigger trong Scene view")]
    public Color gizmoColor = new Color(1f, 0.85f, 0f, 0.4f);

    // ─── Trạng thái nội bộ ───────────────────────────────────────────────────
    /// <summary>Cờ chống kích hoạt nhiều lần (ví dụ giữ phím).</summary>
    private bool _hasTriggered = false;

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

    private IEnumerator InitAfterFrame()
    {
        yield return null;
        if (Application.isPlaying)
            SnapToGrid();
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
        
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogWarning($"[WinZone] '{gameObject.name}': targetSceneName chưa được điền! " +
                             "Hãy nhập tên scene muốn chuyển đến trong Inspector.");
        }
    }
#endif

    // =========================================================================
    //  Grid Logic
    // =========================================================================

    /// <summary>
    /// Snap position về ô lưới gần nhất và cập nhật _gridPos.
    /// Tự tìm GridConfig ngay cả khi GridManager chưa khởi động (Edit Mode).
    /// </summary>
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
                Mathf.RoundToInt(transform.position.y - centerOffset.y)
            );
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

    private System.Collections.Generic.HashSet<Vector2Int> GetOccupiedPositions()
    {
        var positions = new System.Collections.Generic.HashSet<Vector2Int>();
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                positions.Add(_gridPos + new Vector2Int(x, y));
            }
        }

        return positions;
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

    // =========================================================================
    //  Win Detection
    // =========================================================================

    /// <summary>
    /// Được gọi sau mỗi bước đi (GameManager.OnMoveProcessed).
    /// </summary>
    private void OnMoveProcessed() => CheckOverlap();

    /// <summary>
    /// Kiểm tra overlap ngay lập tức — không cần chờ bước đi.
    /// Dùng khi WinZone được spawn động (ví dụ: DoorEntity mở cửa tạo WinZone).
    /// </summary>
    public void CheckNow()
    {
        SnapToGrid(); // Đảm bảo _gridPos đã đúng sau khi spawn
        CheckOverlap();
    }

    /// <summary>
    /// Kiểm tra overlap với entity đang đại diện cho từ NGƯỜI tại ô này.
    /// </summary>
    private void CheckOverlap()
    {
        if (!Application.isPlaying || _hasTriggered) return;
        if (GameManager.Instance == null) return;

        var winCells = GetOccupiedPositions();

        // Kiểm tra các entity đang đại diện cho từ NGƯỜI (theo luật NGƯỜI LÀ [ObjectName])
        var nguoiEntities = GameManager.Instance.GetNguoiEntities();
        foreach (var entity in nguoiEntities)
        {
            if (entity == null)
                continue;

            foreach (var pos in entity.GetOccupiedPositions())
            {
                if (winCells.Contains(pos))
                {
                    TriggerWin(entity);
                    return;
                }
            }
        }
    }


    /// <summary>
    /// Kích hoạt win: tắt input → gọi SceneTransition.Load() với hiệu ứng fade.
    /// SceneTransitionManager tự xử lý FadeOut → LoadScene → FadeIn.
    /// </summary>
    private void TriggerWin(Entity winner)
    {
        _hasTriggered = true;

        // Tắt input ngay để không nhận thêm phím bấm trong lúc FadeOut
        if (InputHandler.Instance != null)
        {
            InputHandler.Instance.DisableInput();
        }

        // Kiểm tra tên scene đã điền chưa
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError("[WinZone] targetSceneName TRỐNG! Không thể chuyển scene. " +
                           "Hãy điền tên scene trong Inspector của WinZone.");
            _hasTriggered = false;
            if (InputHandler.Instance != null)
                InputHandler.Instance.EnableInput();
            return;
        }

        StartCoroutine(WinFlowRoutine());
    }

    private IEnumerator WinFlowRoutine()
    {
        if (objectToShowBeforeDialogue != null)
            objectToShowBeforeDialogue.SetActive(true);

        if (delayAfterShowObject > 0f)
            yield return new WaitForSeconds(delayAfterShowObject);

        if (dialogueBeforeSceneChange != null)
            yield return PlayDialogue(dialogueBeforeSceneChange);

        // Dùng SceneTransition.Load() thay vì SceneManager.LoadScene() trực tiếp
        // → SceneTransitionManager sẽ tự chạy FadeOut → Load → FadeIn
        // → Nếu SceneTransitionManager không có trong scene thì fallback về LoadScene thường
        SceneTransition.Load(targetSceneName);
    }

    private IEnumerator PlayDialogue(DialogueSequence sequence)
    {
        if (sequence == null)
            yield break;

        if (DialogueManager.Instance == null)
        {
            new GameObject("[DialogueManager]").AddComponent<DialogueManager>();
            yield return null;
        }

        if (DialogueManager.Instance == null)
            yield break;

        bool completed = false;
        DialogueManager.Instance.StartDialogue(sequence, () => completed = true);
        while (!completed)
            yield return null;
    }

    // =========================================================================
    //  Context Menu
    // =========================================================================

    [ContextMenu("Snap to Grid Now")]
    public void SnapToGridFromMenu() => SnapToGrid();

    // =========================================================================
    //  Gizmos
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
        bool missingScene = string.IsNullOrEmpty(targetSceneName);

        GUIStyle style = new GUIStyle();
        style.normal.textColor = missingScene ? Color.red : Color.yellow;
        style.fontSize = 11;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.LowerCenter;

        string scenePart = missingScene ? "⚠ Chưa điền scene!" : $"→ '{targetSceneName}'";
        string label = $"WIN ZONE\n({_gridPos.x},{_gridPos.y}) {gridWidth}x{gridHeight}\n{scenePart}";
        UnityEditor.Handles.Label(
            transform.position + Vector3.up * cellSize * 0.55f * gridHeight,
            label,
            style
        );
#endif
    }

    void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, size * 1.1f);
    }
}
