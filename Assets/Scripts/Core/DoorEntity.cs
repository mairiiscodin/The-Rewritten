using System.Collections;
using UnityEngine;

/// <summary>
/// DoorEntity — Component gắn vào Entity có objectName = Cua.
/// Quản lý trạng thái visual và vật lý của cửa dựa trên luật game.
///
/// Ngữ pháp luật:
///   CỬA ĐANG ĐÓNG → entity visible + isStop = true  (chặn lối, không đi qua được)
///   CỬA ĐANG MỞ  → entity visible + isStop = false (đi vào được)
///                   → Khi player bước VÀO cùng ô → cửa fade ẩn → WinZone xuất hiện
///   Không có luật → entity visible + isStop = false (nhìn thấy nhưng đi xuyên qua)
///
/// Cách thiết lập:
///   1. Tạo GameObject → Add Component → Entity (objectName = Cua).
///   2. Add Component → DoorEntity (cùng GameObject).
///   3. (Tùy chọn) Tick spawnWinZoneOnOpen + điền winZoneTargetScene.
///   4. Xếp text block "CỬA", "ĐANG", "ĐÓNG"/"MỞ" trên lưới để điều khiển trạng thái.
/// </summary>
[RequireComponent(typeof(Entity))]
public class DoorEntity : MonoBehaviour
{
    // ═══════════════════════════════════════════════════════════════════
    //  INSPECTOR
    // ═══════════════════════════════════════════════════════════════════

    [Header("Trạng thái Ban Đầu")]
    [Tooltip(
        "Trạng thái khi scene bắt đầu.\n" +
        "CLOSED → visible + chặn.\n" +
        "OPEN   → visible + đi vào được (chờ player chạm mới ẩn).\n" +
        "NONE   → visible + không chặn (như không khí)."
    )]
    public DoorState initialState = DoorState.Closed;

    [Tooltip("Thời gian fade khi cửa ẩn sau khi player bước vào (giây). 0 = ngay lập tức.")]
    [Range(0f, 1f)]
    public float fadeDuration = 0.4f;

    // ─── Spawn WinZone khi player chạm cửa mở ─────────────────────────
    [Header("Spawn WinZone khi Player chạm Cửa Mở")]
    [Tooltip("Tích để tạo WinZone tại vị trí này sau khi player bước vào cửa đang mở.")]
    public bool spawnWinZoneOnOpen = false;

    [Tooltip("Tên scene chuyển đến khi player bước vào WinZone (phải có trong Build Settings).")]
    public string winZoneTargetScene = "";

    // ═══════════════════════════════════════════════════════════════════
    //  STATE
    // ═══════════════════════════════════════════════════════════════════

    public enum DoorState { None, Closed, Open }

    // ─── Public Read-Only Properties ─────────────────────────────────────────
    /// <summary>Trạng thái hiện tại của cửa. Dùng để kiểm tra từ ConditionalDialogueTrigger.</summary>
    public DoorState CurrentState  => _currentState;

    /// <summary>True nếu cửa đã fade-ẩn sau khi player bước vào (đã kích hoạt ẩn).</summary>
    public bool      HasDisappeared => _hasDisappeared;

    private Entity         _entity;
    private SpriteRenderer _sr;
    private DoorState      _currentState;
    private bool           _winZoneSpawned = false;
    private bool           _hasDisappeared = false; // Cửa đã ẩn sau khi player bước vào
    private Coroutine      _fadeCoroutine;

    // ═══════════════════════════════════════════════════════════════════
    //  LIFECYCLE
    // ═══════════════════════════════════════════════════════════════════

    void Awake()
    {
        _entity = GetComponent<Entity>();
        _sr     = GetComponent<SpriteRenderer>();


    }

    void OnEnable()
    {
        GameManager.OnMoveProcessed += OnMoveProcessed;
    }

    void OnDisable()
    {
        GameManager.OnMoveProcessed -= OnMoveProcessed;
    }

    void Start()
    {
        // Set trạng thái ban đầu không qua animation
        ApplyStateImmediate(initialState);

        // Sau 1 frame → đọc luật lần đầu từ GameManager
        StartCoroutine(InitAfterFrame());
    }

    private IEnumerator InitAfterFrame()
    {
        yield return null;
        UpdateFromRules();
    }

    // ═══════════════════════════════════════════════════════════════════
    //  EVENT HANDLER
    // ═══════════════════════════════════════════════════════════════════

    private void OnMoveProcessed()
    {
        // Cập nhật trạng thái từ luật (đóng/mở/không có)
        UpdateFromRules();

        // Nếu cửa đang MỞ và chưa ẩn → kiểm tra xem player có đứng cùng ô không
        if (_currentState == DoorState.Open && !_hasDisappeared)
        {
            CheckPlayerOverlap();
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    //  CORE LOGIC
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Đọc DoorOpenTypes / DoorCloseTypes từ GameManager và cập nhật trạng thái.
    /// Khi Open: cửa vẫn visible, chỉ bỏ isStop.
    /// </summary>
    private void UpdateFromRules()
    {
        if (_hasDisappeared) return; // Cửa đã ẩn rồi → không cập nhật nữa
        if (GameManager.Instance == null || _entity == null) return;

        ObjectName myName = _entity.objectName;

        bool ruleOpen  = GameManager.Instance.DoorOpenTypes.Contains(myName);
        bool ruleClose = GameManager.Instance.DoorCloseTypes.Contains(myName);

        DoorState newState;
        if      (ruleOpen)  newState = DoorState.Open;
        else if (ruleClose) newState = DoorState.Closed;
        else                newState = DoorState.None;

        if (newState == _currentState) return;

        SetState(newState);
    }

    private void CheckPlayerOverlap()
    {
        if (GameManager.Instance == null || _entity == null) return;

        var doorPositions = new System.Collections.Generic.HashSet<Vector2Int>(_entity.GetOccupiedPositions());
        // Kiểm tra các entity đang đại diện cho từ NGƯỜI (theo luật NGƯỜI LÀ [ObjectName])
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var e in allEntities)
        {
            if (e != null && e.isNguoi)
            {
                var playerPositions = e.GetOccupiedPositions();
                bool overlap = false;
                foreach (var pPos in playerPositions)
                {
                    if (doorPositions.Contains(pPos))
                    {
                        overlap = true;
                        break;
                    }
                }
                
                if (overlap)
                {
                    TriggerDoorDisappear();
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Kích hoạt chuỗi: cửa fade ẩn → sau đó spawn WinZone (nếu có).
    /// Chỉ chạy 1 lần duy nhất.
    /// </summary>
    private void TriggerDoorDisappear()
    {
        _hasDisappeared = true;

        if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
        _fadeCoroutine = StartCoroutine(DisappearSequence());
    }

    private IEnumerator DisappearSequence()
    {
        // 1. Tắt isStop ngay (đảm bảo đi qua được trong lúc fade)
        if (_entity != null)
        {
            _entity.isStop = false;
            _entity.isPush = false;
        }

        // 2. Fade ẩn
        if (_sr != null && fadeDuration > 0f)
        {
            float elapsed    = 0f;
            float startAlpha = _sr.color.a;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                SetAlpha(Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / fadeDuration)));
                yield return null;
            }
        }
        SetAlpha(0f);

        // Báo cache rebuild
        if (MovementController.Instance != null)
            MovementController.Instance.InvalidateCache();

        // 3. Spawn WinZone sau khi ẩn xong
        if (spawnWinZoneOnOpen && !_winZoneSpawned)
            SpawnWinZone();
    }

    // ═══════════════════════════════════════════════════════════════════
    //  STATE HELPERS
    // ═══════════════════════════════════════════════════════════════════

    public void SetState(DoorState newState)
    {
        _currentState = newState;

        switch (newState)
        {
            case DoorState.Open:
                // Mở = đi được, nhưng VẪN VISIBLE → chờ player bước vào mới ẩn
                _entity.isStop = false;
                _entity.isPush = false;
                SetAlpha(1f);
                break;

            case DoorState.Closed:
                // Đóng = visible + chặn đường
                _entity.isStop = true;
                SetAlpha(1f);
                break;

            case DoorState.None:
                // Không có luật ĐÓNG/MỞ = trả lại quyền cho luật DỪNG/ĐẨY thông thường
                if (GameManager.Instance != null && _entity != null)
                {
                    _entity.isStop = GameManager.Instance.StopTypes.Contains(_entity.objectName);
                    _entity.isPush = GameManager.Instance.PushTypes.Contains(_entity.objectName);
                }
                else if (_entity != null)
                {
                    _entity.isStop = false;
                }
                SetAlpha(1f);
                break;
        }

        if (MovementController.Instance != null)
            MovementController.Instance.InvalidateCache();
    }

    private void ApplyStateImmediate(DoorState state)
    {
        _currentState = state;

        bool shouldBlock = (state == DoorState.Closed);
        if (_entity != null)
        {
            _entity.isStop = shouldBlock;
            if (state == DoorState.Open) _entity.isPush = false;
        }
        SetAlpha(1f); // Luôn visible khi bắt đầu
    }

    private void SetAlpha(float alpha)
    {
        if (_sr == null) return;
        Color c = _sr.color;
        _sr.color = new Color(c.r, c.g, c.b, alpha);
    }

    // ═══════════════════════════════════════════════════════════════════
    //  WINZONE SPAWN
    // ═══════════════════════════════════════════════════════════════════

    private void SpawnWinZone()
    {
        if (string.IsNullOrEmpty(winZoneTargetScene)) return;

        _winZoneSpawned = true;

        var go = new GameObject($"[WinZone] {gameObject.name}");
        go.transform.position = transform.position;
        var wz = go.AddComponent<WinZone>();
        wz.targetSceneName = winZoneTargetScene;

        // Đợi 1 frame để WinZone.Awake() + OnEnable() chạy xong → gọi CheckNow()
        // CheckNow() kiểm tra ngay nếu player đang đứng tại ô này, không cần bước đi thêm
        StartCoroutine(CheckWinZoneAfterSpawn(wz));
    }

    private System.Collections.IEnumerator CheckWinZoneAfterSpawn(WinZone wz)
    {
        // Chờ 1 frame: WinZone.Awake() → SnapToGrid() đã chạy xong
        yield return null;

        wz?.CheckNow();
    }


    // ═══════════════════════════════════════════════════════════════════
    //  GIZMO
    // ═══════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;

        Color gizmoColor = _currentState switch
        {
            DoorState.Open   => _hasDisappeared
                                    ? new Color(0f, 1f, 0f, 0.05f)   // xanh lá nhạt = đã ẩn
                                    : new Color(0f, 1f, 0f, 0.35f),  // xanh lá = mở, đang chờ
            DoorState.Closed => new Color(1f, 0.3f, 0f, 0.45f),      // cam đỏ = đóng
            _                => new Color(0.8f, 0.8f, 0f, 0.2f)      // vàng = không luật
        };

        Entity ent = GetComponent<Entity>();
        Vector3 size = ent != null ? new Vector3(ent.gridWidth * cellSize, ent.gridHeight * cellSize, 0f) : Vector3.one * cellSize;
        Vector3 center = transform.position;

        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(center, size * 0.9f);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(center, size);

        var style = new GUIStyle
        {
            fontSize  = 9,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.LowerCenter
        };
        style.normal.textColor = _currentState == DoorState.Closed ? Color.red : Color.green;

        string stateLabel = _currentState switch
        {
            DoorState.Open   => _hasDisappeared ? "ĐÃ MỞ (ẩn)" : "MỞ — chờ player",
            DoorState.Closed => "ĐÓNG ✗",
            _                => "NONE"
        };

        if (spawnWinZoneOnOpen)
            stateLabel += _winZoneSpawned ? "\n[WinZone ✓]" : "\n[WinZone chờ]";

        UnityEditor.Handles.Label(
            center + Vector3.up * size.y * 0.55f,
            $"CỬA\n{stateLabel}", style);
    }
#endif
}
