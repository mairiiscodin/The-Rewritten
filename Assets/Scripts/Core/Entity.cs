using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Entity - Đại diện cho mọi đối tượng trong game
/// [ExecuteAlways] cho phép script chạy cả trong Edit Mode:
///   - OnValidate: tự động snap & cập nhật _gridPos khi chỉnh Inspector
///   - OnDrawGizmos: hiển thị label tọa độ ngay trong Scene view
/// </summary>
[ExecuteAlways]
public class Entity : MonoBehaviour, IGridEntity
{
    [Header("Đăng ký Danh Tính (Dành cho Cục Hình Ảnh - Object)")]
    [Tooltip("Nếu đây là cục nhân vật/đồ vật (KHÔNG PHẢI CHỮ), hãy chọn tên vật thể ở đây. Ví dụ: Chi, Da, Tuong...")]
    public ObjectName objectName = ObjectName.Empty;

    [Space(10)]
    [Header("Cấu hình CỤC CHỮ (Text Block)")]
    [Tooltip("Tick vào ô này nếu cái hình vuông này đóng vai trò là Chữ (như chữ CHI, LÀ, BẠN...).")]
    public bool isText;

    [Tooltip("Vật lý của khối chữ: Có thể bị đẩy + chặn đường. (Do manager tự quản lý, bạn không cần quan tâm)")]
    [HideInInspector] // Ẩn đi cho đỡ rối mắt User (newbie)
    public bool isTextPhysicsOn = true;

    [Tooltip("Chọn nhóm từ để thiết lập Cục Chữ này")]
    public TuLoai loaiTu = TuLoai.None;

    // Các biến từ vựng được tự động ẩn/hiện bằng CustomEditor phía dưới cùng file
    public TuNguoi tuNguoi;
    public TuVat tuVat;
    public TuNoi tuNoi;
    public ViNgu tuViNgu;
    public TrangThai tuTrangThai;

    [Space(10)]
    [Header("Hiệu Ứng & Hoạt Hình (Visuals)")]
    [Tooltip("Animator để điều khiển animation (kéo vào từ Inspector)")]
    [SerializeField]
    public Animator animator;

    [Header("Particle Effects")]
    [Tooltip("Particle system tạo hiệu ứng bụi khi di chuyển (tùy chọn)")]
    public ParticleSystem dustParticle;

    [Space(10)]
    [Header("Y Sorting Order")]
    [Tooltip("Order cơ bản của layer. Tăng để entity này luôn nằm trên layer khác (ví dụ: Text block đặt cao hơn object).")]
    public int ySortBaseOrder = 0;

    [Tooltip("Hệ số nhân Y. Mặc định 100 = mỗi 1 ô grid cách nhau 100 bậc order. Tăng nếu grid lớn hơn 1 unit.")]
    public float ySortScale = 100f;

    [Header("Tự Làm Mờ (See-Through)")]
    [Tooltip("Nếu bật, Entity này sẽ mờ đi để lộ Player khi Player đứng ở phía (Y cao hơn) bị che khuất.")]
    public bool fadeWhenBlocking = true;
    [Tooltip("Độ mờ khi che khuất Player (0 = vô hình, 1 = bthg). Máy sẽ tự giảm alpha đến mức này.")]
    [Range(0f, 1f)] public float fadeAlpha = 0.4f;
    [Tooltip("Tốc độ chuyển đổi độ mờ.")]
    public float fadeSpeed = 5f;

    [Tooltip("Khoảng thời gian kiểm tra che khuất (giây). Tăng giá trị để giảm tải khi nhiều entity.")]
    [Range(0f, 0.5f)]
    public float fadeCheckInterval = 0.08f;

    [Tooltip("Vẽ nhãn gizmo tên + tọa độ trong Scene view")]
    public bool showGizmoLabel = true;

    [Tooltip("Cho phép vẽ nhãn gizmo khi đang Play Mode")]
    public bool showGizmoLabelInPlayMode;

    // Cache SpriteRenderer để tránh GetComponent mỗi frame
    private SpriteRenderer _spriteRenderer;

#if UNITY_EDITOR
    private GUIStyle _gizmoLabelStyle;
#endif

    // Vị trí nằm trên lưới logic - hiển thị trong Inspector để dễ theo dõi
    [Header("Vị trí trên Lưới (Grid Position)")]
    [Tooltip("Tọa độ ô lưới của entity này. Tự động cập nhật khi bạn di chuyển object trong Scene. ReadOnly khi chạy game.")]
    [SerializeField]
    private Vector2Int _gridPos;

    private readonly List<Vector2Int> _occupiedCache = new List<Vector2Int>(4);
    private Vector2Int _occupiedCacheBasePos;
    private int _occupiedCacheWidth = -1;
    private int _occupiedCacheHeight = -1;
    private bool _occupiedCacheDirty = true;
    
    [Header("Kích thước lưới (Grid Size)")]
    [Tooltip("Độ rộng của entity (tính bằng số ô). Mặc định là 1. Tăng để entity chiếm nhiều ô ngang.")]
    [Min(1)]
    public int gridWidth = 1;

    [Tooltip("Độ cao của entity (tính bằng số ô). Mặc định là 1. Tăng để entity chiếm nhiều ô dọc.")]
    [Min(1)]
    public int gridHeight = 1;
    
    /// <summary>
    /// Vị trí trên lưới - tự động cập nhật transform khi set
    /// </summary>
    public Vector2Int GridPosition 
    { 
        get => _gridPos;
        private set { _gridPos = value; }
    }

    [Space(10)]
    [Header("--- TRẠNG THÁI LUẬT GAME HIỆN TẠI ---")]
    [Tooltip("Bật để tự chọn trạng thái luật bằng tay và áp dụng ngay trong lúc chạy game.")]
    public bool useManualRuleState;

    [Tooltip("Các trạng thái luật hiện tại. Có thể chỉnh tay khi bật 'useManualRuleState'.")]
    public bool isYou;     // Luật: BẠN (Điều khiển được)
    public bool isNguoi;   // Luật: NGƯỜI (Phân loại cho trigger dialogue)
    public bool isPush;    // Luật: ĐẨY (Có thể đẩy)
    public bool isStop;    // Luật: DỪNG (Vật cản)
    public bool isWin;     // Luật: THẮNG (Tới đích)
    public bool isSach;    // Luật: SẠCH
    public bool isQuet;    // Luật: QUÉT

    [Space(6)]
    [Header("Chặn Theo Lớp (Layered Stop)")]
    [Tooltip(
        "Chỉ hiệu lực khi entity đang isStop = true.\n" +
        "Khi bật: thay vì chặn TOÀN BỘ các ô, entity chỉ chặn ở hàng BIÊN theo hướng tiếp cận.\n\n" +
        "Ví dụ Cây cao (gridHeight=2):\n" +
        "  - Player đến từ DƯỚI → chỉ hàng ô TRÊN CÙNG mới chặn\n" +
        "  - Player đến từ TRÊN → chỉ hàng ô DƯỚI CÙNG mới chặn\n" +
        "  - Player đến từ TRÁI/PHẢI → chặn bình thường (tất cả ô)\n\n" +
        "Tạo cảm giác player có thể đi 'phía trước' phần thân cây nhưng bị chặn bởi tán/gốc.")]
    public bool isLayeredStop = false;

    // IGridEntity implementation
    // isTextPhysicsOn kiểm soát vật lý ĐẨY của khối chữ (tách biệt với isText dùng cho luật)
    public bool CanBePushed => (isText && isTextPhysicsOn) || isPush;
    public bool IsSolid     => isStop;

    /// <summary>
    /// Lấy danh sách tất cả các ô tọa độ lưới mà entity này chiếm giữ.
    /// Đối với object 1x1, trả về 1 vị trí (chính là _gridPos).
    /// </summary>
    public List<Vector2Int> GetOccupiedPositions()
    {
        if (_occupiedCacheDirty
            || _occupiedCacheBasePos != _gridPos
            || _occupiedCacheWidth != gridWidth
            || _occupiedCacheHeight != gridHeight)
        {
            RebuildOccupiedCache();
        }

        return _occupiedCache;
    }

    private void RebuildOccupiedCache()
    {
        _occupiedCache.Clear();
        _occupiedCache.Capacity = Mathf.Max(_occupiedCache.Capacity, gridWidth * gridHeight);

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                _occupiedCache.Add(_gridPos + new Vector2Int(x, y));
            }
        }

        _occupiedCacheBasePos = _gridPos;
        _occupiedCacheWidth = gridWidth;
        _occupiedCacheHeight = gridHeight;
        _occupiedCacheDirty = false;
    }

    private void MarkOccupiedCacheDirty()
    {
        _occupiedCacheDirty = true;
    }

    /// <summary>
    /// Trả về tập ô THỰC SỰ chặn đường dựa theo hướng đi.
    ///
    /// Entity thường (isLayeredStop=false): chặn tất cả các ô nó chiếm theo mọi hướng.
    /// Entity layered (isLayeredStop=true, vd: Cây cao chiếm Y=17 và Y=18):
    ///   - Ngang (Trái/Phải): Xuyên mọi ô (qua Y=17 thì đứng trước che gốc rễ, qua Y=18 thì lấp ló dưới tán lá).
    ///   - Đi lên (Up) vào: Được vào Y=17 (đứng chung gốc), nhưng không cho cày mặt dọc lên Y=18. Nghĩa là Y > minY bị chặn.
    ///   - Đi xuống (Down) vào: Được xẹt qua ngọn Y=18 (như dạo trong lá), nhưng tuột xuống rễ Y=17 bị vấp. Nghĩa là Y == minY bị chặn.
    /// </summary>
    public HashSet<Vector2Int> GetSolidCells(Vector2Int approachDir)
    {
        var solid = new HashSet<Vector2Int>();
        GetSolidCellsNonAlloc(approachDir, solid);
        return solid;
    }

    public void GetSolidCellsNonAlloc(Vector2Int approachDir, HashSet<Vector2Int> result)
    {
        if (result == null) return;

        result.Clear();
        var all = GetOccupiedPositions();

        if (!isLayeredStop)
        {
            foreach (var p in all)
                result.Add(p);
            return;
        }

        // Hướng Trái ngang / Phải ngang hoàn toàn không chặn
        if (approachDir == Vector2Int.left || approachDir == Vector2Int.right)
            return;

        int minY = int.MaxValue;
        foreach (var p in all)
            if (p.y < minY) minY = p.y;

        if (approachDir == Vector2Int.up)
        {
            // Đi từ dưới LÊN: Bị chặn vào các tầng tán lá ở trên. (Được đứng cùng minY với gốc)
            foreach (var p in all)
                if (p.y > minY) result.Add(p);
        }
        else if (approachDir == Vector2Int.down)
        {
            // Đi từ trên XUỐNG: Bị chặn rễ gốc (không thể tuột từ trên tán rụng xuống chân).
            foreach (var p in all)
                if (p.y == minY) result.Add(p);
        }
    }
    
    /// <summary>
    /// Lấy danh sách các ô tọa độ mà entity sẽ chiếm giữ nếu gốc nằm ở basePos.
    /// Rất hữu ích khi check tương lai (lúc nháp bước đi).
    /// </summary>
    public List<Vector2Int> GetOccupiedPositions(Vector2Int basePos)
    {
        if (basePos == _gridPos)
            return GetOccupiedPositions();

        List<Vector2Int> list = new List<Vector2Int>(gridWidth * gridHeight);
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                list.Add(basePos + new Vector2Int(x, y));
            }
        }
        return list;
    }

    void Awake()
    {
        // Khởi tạo vị trí từ transform hiện tại
        InitializeGridPosition();
        float currentY = Mathf.Repeat(transform.rotation.eulerAngles.y, 360f);
        _isHorizontallyFlipped = currentY > 90f && currentY < 270f;
        _lastManualRuleState = useManualRuleState;
    }

    void Start()
    {
        // Báo danh với GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddEntity(this);
        }
        
        // Cấu hình dust particle dựa trên moveDuration
        ConfigureDustParticle();
    }
    
    /// <summary>
    /// Cấu hình dust particle để phù hợp với moveDuration
    /// </summary>
    private void ConfigureDustParticle()
    {
        if (dustParticle == null) return;
        
        var emission = dustParticle.emission;
        
        // Đảm bảo dust tắt emission ban đầu (không tắt GameObject để tránh khựng)
        emission.enabled = false;
        
        // NOTE: Không tự động thay đổi startLifetime, startSize hay các thông số khác
        // Để người dùng tự cấu hình trong Inspector
    }
    
    /// <summary>
    /// Khởi tạo grid position từ vị trí world hiện tại.
    /// Ưu tiên dùng GridManager.Instance (Play Mode), sau đó fallback
    /// sang tìm GridConfig trực tiếp (Edit Mode / khi GridManager chưa khởi động).
    /// </summary>
    private void InitializeGridPosition()
    {
        if (GridManager.Instance != null)
        {
            _gridPos = GridManager.Instance.WorldToGrid(transform.position);
            // Không gọi UpdateTransformPosition ở đây để tránh lệch vị trí
        }
        else
        {
            // Fallback: tìm GridConfig trực tiếp để chuyển đổi tọa độ
            GridConfig cfg = FindGridConfigInEditor();
            if (cfg != null)
            {
                _gridPos = cfg.WorldToGrid(transform.position);
            }
            else
            {
                _gridPos = new Vector2Int(
                    Mathf.RoundToInt(transform.position.x), 
                    Mathf.RoundToInt(transform.position.y)
                );
            }
        }
    }
    
    /// <summary>
    /// Tìm GridConfig trong project để dùng trong Edit Mode.
    /// Trả về null nếu không tìm thấy.
    /// NOTE: Resources.FindObjectsOfTypeAll hoạt động với các asset đang được load trong Editor.
    /// </summary>
    private GridConfig FindGridConfigInEditor()
    {
#if UNITY_EDITOR
        // Tìm GridManager trong scene trước - cách nhanh nhất
        GridManager gm = FindFirstObjectByType<GridManager>();
        if (gm != null && gm.config != null)
            return gm.config;
        
        // Fallback: tìm tất cả GridConfig asset đang load
        GridConfig[] configs = Resources.FindObjectsOfTypeAll<GridConfig>();
        if (configs != null && configs.Length > 0)
            return configs[0];
#endif
        return null;
    }

    /// <summary>
    /// Context menu để snap entity về grid ngay từ Inspector (chuột phải vào component).
    /// </summary>
    [ContextMenu("Snap to Grid Now")]
    public void SnapToGridFromMenu() => SnapToGrid();
    
#if UNITY_EDITOR
    void OnValidate()
    {
        // Dùng delegate đặt lại để tránh vòng lặp
        UnityEditor.EditorApplication.delayCall -= DoDelayCall;
        UnityEditor.EditorApplication.delayCall += DoDelayCall;
    }

    private void DoDelayCall()
    {
        if (this == null || gameObject == null) return;
        if (!gameObject.scene.IsValid()) return; // KHÔNG sửa Prefab

        // Tự động gán luật là ĐẨY và DỪNG cho Text Block ngay trong Inspector
        if (isText && isTextPhysicsOn && !useManualRuleState)
        {
            isPush = true;
            isStop = true;
        }

        // Luôn snap & cập nhật _gridPos: cả Edit Mode lẫn Play Mode
        SnapToGrid();

        if (Application.isPlaying && GameManager.Instance != null)
        {
            if (useManualRuleState)
                GameManager.Instance.NotifyManualRuleStateChanged(this);
            else
                GameManager.Instance.ParseRules();
        }

        _lastManualRuleState = useManualRuleState;
    }
#endif
    
    public Vector3 GetCenterOffset()
    {
        float cellSize = 1f;
        if (GridManager.Instance != null)
        {
            cellSize = GridManager.Instance.GetCellSize();
        }
        else
        {
            GridConfig cfg = FindGridConfigInEditor();
            if (cfg != null) cellSize = cfg.cellSize;
        }
        return new Vector3((gridWidth - 1) * cellSize * 0.5f, (gridHeight - 1) * cellSize * 0.5f, 0f);
    }

    /// <summary>
    /// Snap entity về vị trí lưới chuẩn.
    /// Tự động tìm GridConfig nếu GridManager.Instance chưa có (Edit Mode).
    /// </summary>
    public void SnapToGrid()
    {
        Vector3 centerOffset = GetCenterOffset();
        
        if (GridManager.Instance != null)
        {
            _gridPos = GridManager.Instance.WorldToGrid(transform.position - centerOffset);
            MarkOccupiedCacheDirty();
            UpdateTransformPosition();
            return;
        }
        
        // Fallback cho Edit Mode: tìm GridConfig trực tiếp
        GridConfig cfg = FindGridConfigInEditor();
        if (cfg != null)
        {
            _gridPos = cfg.WorldToGrid(transform.position - centerOffset);
            MarkOccupiedCacheDirty();
            transform.position = cfg.GridToWorld(_gridPos) + centerOffset;
        }
        else
        {
            // Không có GridConfig: snap về số nguyên gần nhất
            _gridPos = new Vector2Int(
                Mathf.RoundToInt(transform.position.x - centerOffset.x), 
                Mathf.RoundToInt(transform.position.y - centerOffset.y)
            );
            MarkOccupiedCacheDirty();
            transform.position = new Vector3(_gridPos.x, _gridPos.y, 0f) + centerOffset;
        }
    }
    
    /// <summary>
    /// Di chuyển entity đến vị trí target trên grid
    /// </summary>
    public void SetGridPosition(Vector2Int targetPos)
    {
        _gridPos = targetPos;
        MarkOccupiedCacheDirty();
        UpdateTransformPosition();
    }
    
    /// <summary>
    /// Cập nhật vị trí transform dựa trên grid position.
    /// Tự động fallback sang GridConfig khi GridManager.Instance chưa có.
    /// </summary>
    private void UpdateTransformPosition()
    {
        Vector3 centerOffset = GetCenterOffset();
        
        if (GridManager.Instance != null)
        {
            transform.position = GridManager.Instance.GridToWorld(_gridPos) + centerOffset;
            return;
        }
        
        // Fallback cho Edit Mode
        GridConfig cfg = FindGridConfigInEditor();
        if (cfg != null)
        {
            transform.position = cfg.GridToWorld(_gridPos) + centerOffset;
        }
        else
        {
            transform.position = new Vector3(_gridPos.x, _gridPos.y, 0f) + centerOffset;
        }
    }
    
    /// <summary>
    /// Di chuyển entity theo hướng (cho compatibility với code cũ)
    /// </summary>
    public void Move(Vector2Int direction)
    {
        SetGridPosition(_gridPos + direction);
    }
    
    // Flag tránh gọi SetBool("isMoving", true) lặp lại mỗi frame → không restart animator
    private bool _isPlayingMoveAnim;
    private bool _lastManualRuleState;
    private bool _cachedShouldFade;
    private float _nextFadeCheckTime;
    private bool _isHorizontallyFlipped;

    /// <summary>
    /// Gọi mỗi frame khi đang giữ phím. Chỉ set isMoving=true một lần duy nhất,
    /// các frame sau chỉ cập nhật hướng → animator loop walk không bị restart.
    /// </summary>
    public void StartMoveAnimation(Vector2Int direction)
    {
        if (dustParticle != null)
        {
            var emission = dustParticle.emission;
            emission.enabled = true;
            if (direction != Vector2Int.zero)
                UpdateDustRotation(direction);
        }

        if (animator != null)
        {
            if (!_isPlayingMoveAnim)
            {
                animator.SetBool("isMoving", true);
                _isPlayingMoveAnim = true;
            }

            if (direction != Vector2Int.zero)
            {
                animator.SetFloat("InputX", direction.x);
                animator.SetFloat("InputY", direction.y);
                animator.SetFloat("LastInputX", direction.x);
                animator.SetFloat("LastInputY", direction.y);
            }
        }
        
        // Flip object theo hướng ngang (Cá, Chim), không phụ thuộc Animator.
        if (direction.x != 0 && (objectName == ObjectName.Ca || objectName == ObjectName.Chim))
        {
            bool shouldFlip = direction.x < 0;
            ApplyHorizontalFlip(shouldFlip);
            
            // Đảo ngược dust rotation để bù lại rotation của parent
            if (dustParticle != null)
            {
                dustParticle.transform.localRotation = Quaternion.Euler(0f, shouldFlip ? 180f : 0f, 0f);
            }
        }
    }

    private void ApplyHorizontalFlip(bool shouldFlip)
    {
        if (_isHorizontallyFlipped == shouldFlip)
            return;

        Vector3 rotation = transform.rotation.eulerAngles;
        rotation.y += shouldFlip ? 180f : -180f;
        transform.rotation = Quaternion.Euler(rotation);
        _isHorizontallyFlipped = shouldFlip;
    }

    /// <summary>
    /// Gọi khi thả phím. Chuyển animator về idle.
    /// </summary>
    public void StopMoveAnimation()
    {
        _isPlayingMoveAnim = false;

        if (dustParticle != null)
        {
            var emission = dustParticle.emission;
            emission.enabled = false;
        }

        if (animator != null)
            animator.SetBool("isMoving", false);
    }

    /// <summary>
    /// Giữ lại để tương thích với code cũ.
    /// </summary>
    public void SetMovingAnimation(bool isMoving, Vector2Int direction = default)
    {
        if (isMoving) StartMoveAnimation(direction);
        else StopMoveAnimation();
    }
    
    /// <summary>
    /// Cập nhật rotation của dust particle theo hướng di chuyển
    /// Dust sẽ xuất hiện ở phía sau entity (ngược hướng di chuyển)
    /// </summary>
    private void UpdateDustRotation(Vector2Int direction)
    {
        if (dustParticle == null) return;
        
        var shape = dustParticle.shape;
        
        // Tính góc rotation - dust xuất hiện ở phía sau (ngược hướng di chuyển)
        // Right (D): dust ở bên trái (behind) -> rotation = 90
        // Left (A): dust ở bên phải -> rotation = -90  
        // Up (W): dust ở dưới -> rotation = 180
        // Down (S): dust ở trên -> rotation = 0
        float angle = 0f;
        if (direction == Vector2Int.right) angle = 90f;
        else if (direction == Vector2Int.left) angle = -90f;
        else if (direction == Vector2Int.up) angle = 180f;
        else if (direction == Vector2Int.down) angle = 0f;
        
        // Áp dụng rotation cho shape
        shape.rotation = new Vector3(0f, 0f, angle);
    }

    /// <summary>
    /// LateUpdate chạy SAU Update → entity đã di chuyển xong trong frame này.
    /// Ta mới đọc Y để tính sortingOrder → tránh hiện tượng order lệch 1 frame.
    /// Công thức: order = ySortBaseOrder + Round(-Y × ySortScale)
    ///   Y càng THẤP → -Y càng DƯƠNG LỚN → order CAO → hiện PHÍA TRƯỚC
    ///   Y càng CAO  → -Y càng ÂM      → order THẤP → ẩn PHÍA SAU
    /// </summary>
    void LateUpdate()
    {
        HandleManualRuleModeChange();
        ApplyYSortingOrder();
    }

    private void HandleManualRuleModeChange()
    {
        if (!Application.isPlaying) return;
        if (_lastManualRuleState == useManualRuleState) return;

        _lastManualRuleState = useManualRuleState;

        if (GameManager.Instance == null) return;

        if (useManualRuleState)
            GameManager.Instance.NotifyManualRuleStateChanged(this);
        else
            GameManager.Instance.ParseRules();
    }

    private void ApplyYSortingOrder()
    {
        // Lazy-cache: nếu chưa có (Edit Mode không gọi Awake đúng lúc), thử tìm lại.
        // GetComponentInChildren: tìm cả trên root lẫn child object.
        if (_spriteRenderer == null)
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (_spriteRenderer == null) return;
        
        int order = ySortBaseOrder + Mathf.RoundToInt(-transform.position.y * ySortScale);
        
        // Bonus order cho những entity đang được Player điều khiển (isYou)
        // Cộng 10 để ưu tiên nằm trên cùng hàng Y so với các vật thể khác chưa có isYou.
        if (isYou) order += 10;
        
        _spriteRenderer.sortingOrder = order;

        // Bỏ qua tự thay đổi Alpha nếu khối này là Khối Chữ! (Nhường toàn quyền quản lý hình ảnh tàng hình cho TextHintManager)
        if (isText) return;

        // Xử lý giảm Alpha tự động nếu bị Player núp ở phía sau (Y cao hơn, bị che khuất tầm nhìn)
        if (Application.isPlaying && fadeWhenBlocking && isLayeredStop && !isYou)
        {
            DoFadeCheckThrottled();
        }
        else if (Application.isPlaying && _spriteRenderer.color.a < 1f)
        {
            // Nếu không dùng fade mà đang mờ, hồi phục lại 100%
            RestoreAlpha();
        }
    }

    /// <summary>
    /// Kiểm tra xem có Player nào trùng ô nhưng lại nằm phía sau Entity này không (Y to hơn).
    /// Nếu có, Entity này phải mờ đi. Nếu không, phục hồi 100% độ sáng.
    /// </summary>
    private void DoFadeCheckThrottled()
    {
        if (fadeCheckInterval <= 0f || Time.time >= _nextFadeCheckTime)
        {
            _cachedShouldFade = ComputeShouldFade();
            _nextFadeCheckTime = Time.time + fadeCheckInterval;
        }

        float targetAlpha = _cachedShouldFade ? fadeAlpha : 1f;
        var color = _spriteRenderer.color;

        if (Mathf.Abs(color.a - targetAlpha) > 0.01f)
        {
            color.a = Mathf.MoveTowards(color.a, targetAlpha, Time.deltaTime * fadeSpeed);
            _spriteRenderer.color = color;
        }
    }

    private bool ComputeShouldFade()
    {
        // Chỉ những lúc GameManager và MovementController đã boot thì mới kiểm tra
        if (MovementController.Instance != null && GameManager.Instance != null)
        {
            int myOrder = ySortBaseOrder + Mathf.RoundToInt(-transform.position.y * ySortScale);

            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    Vector2Int cell = _gridPos + new Vector2Int(x, y);

                    if (!MovementController.Instance.TryGetEntitiesAt(cell, out var entsInCell))
                        continue;

                    foreach (var e in entsInCell)
                    {
                        if (e != null && e.isYou)
                        {
                            int playerOrder = e.ySortBaseOrder + Mathf.RoundToInt(-e.transform.position.y * e.ySortScale) + 10;
                            if (myOrder > playerOrder)
                                return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    private void RestoreAlpha()
    {
        var color = _spriteRenderer.color;
        if (color.a < 1f)
        {
            color.a = Mathf.MoveTowards(color.a, 1f, Time.deltaTime * fadeSpeed);
            _spriteRenderer.color = color;
        }
    }

    #region Gizmos - Hiển thị trong Scene
    void OnDrawGizmos()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Color baseColor = GetGizmoColor();

        // transform.position now includes center offset!
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);
        Vector3 worldCenter = transform.position;

        // ── Fill mờ bên trong (giống WinZone / DialogueTrigger) ──────────────
        Gizmos.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.30f);
        Gizmos.DrawCube(worldCenter, size * 0.85f);

        // ── Viền rõ bên ngoài ─────────────────────────────────────────────────
        Gizmos.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f);
        Gizmos.DrawWireCube(worldCenter, size * 0.95f);

        #if UNITY_EDITOR
        if (showGizmoLabel && (!Application.isPlaying || showGizmoLabelInPlayMode))
        {
            if (_gizmoLabelStyle == null)
            {
                _gizmoLabelStyle = new GUIStyle
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.LowerCenter
                };
            }

            _gizmoLabelStyle.normal.textColor = baseColor;
            string label = $"{objectName}\n({_gridPos.x},{_gridPos.y})";
            UnityEditor.Handles.Label(worldCenter + Vector3.up * cellSize * 0.5f * gridHeight, label, _gizmoLabelStyle);
        }
        #endif
    }

    void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;

        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);
        Vector3 worldCenter = transform.position;

        // ── Viền ngoài lớn hơn khi được chọn (giống WinZone / DialogueTrigger) ─
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(worldCenter, size * 1.1f);

        // ── Mũi tên 4 hướng di chuyển có thể (đặc trưng riêng của Entity) ─────
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawLine(worldCenter, worldCenter + Vector3.up    * cellSize * gridHeight * 0.5f);
        Gizmos.DrawLine(worldCenter, worldCenter + Vector3.down  * cellSize * gridHeight * 0.5f);
        Gizmos.DrawLine(worldCenter, worldCenter + Vector3.left  * cellSize * gridWidth * 0.5f);
        Gizmos.DrawLine(worldCenter, worldCenter + Vector3.right * cellSize * gridWidth * 0.5f);
    }

    Color GetGizmoColor()
    {
        if (isYou || isNguoi)  return Color.green;
        if (isStop) return Color.red;
        if (isPush) return Color.cyan;
        if (isWin)  return Color.yellow;
        if (isText) return Color.white;
        return Color.gray;
    }

    #endregion
    
    #region Obsolete - Giữ lại cho compatibility
    [System.Obsolete("Use GridPosition instead")]
    public Vector2Int gridPos 
    { 
        get => _gridPos; 
        set => _gridPos = value; 
    }
    
    [System.Obsolete("Use SetGridPosition instead")]
    public void MoveTo(Vector2Int targetPos)
    {
        SetGridPosition(targetPos);
    }
    #endregion
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(Entity))]
[UnityEditor.CanEditMultipleObjects]
public class EntityEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        UnityEditor.EditorGUILayout.LabelField("Đăng ký Danh Tính (Dành cho Object)", UnityEditor.EditorStyles.boldLabel);
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("objectName"), new GUIContent("Tên Object (Hình)"));

        UnityEditor.EditorGUILayout.Space(10);
        UnityEditor.EditorGUILayout.LabelField("Cấu hình CỤC CHỮ (Text Block)", UnityEditor.EditorStyles.boldLabel);
        
        UnityEditor.SerializedProperty isTextProp = serializedObject.FindProperty("isText");
        UnityEditor.EditorGUILayout.PropertyField(isTextProp, new GUIContent("Đây là Chữ?"));

        if (isTextProp.boolValue)
        {
            UnityEditor.SerializedProperty loaiTuProp = serializedObject.FindProperty("loaiTu");
            UnityEditor.EditorGUILayout.PropertyField(loaiTuProp, new GUIContent("1. Phân Loại Từ"));

            TuLoai loaiTuValue = (TuLoai)loaiTuProp.enumValueIndex;
            switch(loaiTuValue)
            {
                case TuLoai.ChuNgu_Nguoi:
                    UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("tuNguoi"), new GUIContent("2. Chọn Từ Người"));
                    break;
                case TuLoai.ChuNgu_Vat:
                    UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("tuVat"), new GUIContent("2. Chọn Từ Vật"));
                    break;
                case TuLoai.TuNoi:
                    UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("tuNoi"), new GUIContent("2. Chọn Từ Nối"));
                    break;
                case TuLoai.ViNgu_LuatLe:
                    UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("tuViNgu"), new GUIContent("2. Chọn Luật Lệ"));
                    break;
                case TuLoai.TrangThai:
                    UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("tuTrangThai"), new GUIContent("2. Chọn Trạng Thái"));
                    break;
            }
        }

        UnityEditor.EditorGUILayout.Space(10);
        UnityEditor.EditorGUILayout.LabelField("Hiệu Ứng & Visuals", UnityEditor.EditorStyles.boldLabel);
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("animator"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("dustParticle"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("showGizmoLabel"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("showGizmoLabelInPlayMode"));

        UnityEditor.EditorGUILayout.Space(10);
        UnityEditor.EditorGUILayout.LabelField("Cấu hình Grid (Lưới)", UnityEditor.EditorStyles.boldLabel);
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("_gridPos"), new GUIContent("Vị trí Grid"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("gridWidth"), new GUIContent("Chiều ngang"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("gridHeight"), new GUIContent("Chiều dọc"));

        // ── Layered Stop (thiết lập bởi Level Designer, không phải auto rule) ──────
        UnityEditor.EditorGUILayout.Space(10);
        UnityEditor.EditorGUILayout.LabelField("Chặn Theo Lớp", UnityEditor.EditorStyles.boldLabel);
        UnityEditor.EditorGUILayout.PropertyField(
            serializedObject.FindProperty("isLayeredStop"),
            new GUIContent("Chặn Theo Lớp (Layered Stop)"));

        // Cảnh báo nếu bật layeredStop nhưng entity chỉ cao 1 ô (không có effect)
        var layeredProp = serializedObject.FindProperty("isLayeredStop");
        var heightProp  = serializedObject.FindProperty("gridHeight");
        if (layeredProp.boolValue && heightProp.intValue < 2)
        {
            UnityEditor.EditorGUILayout.HelpBox(
                "⚠ Layered Stop chỉ có tác dụng khi Chiều Dọc (gridHeight) ≥ 2!",
                UnityEditor.MessageType.Warning);
        }

        UnityEditor.EditorGUILayout.Space(10);
        UnityEditor.EditorGUILayout.LabelField("--- TRẠNG THÁI LUẬT HIỆN TẠI ---", UnityEditor.EditorStyles.boldLabel);
        var manualRuleProp = serializedObject.FindProperty("useManualRuleState");
        UnityEditor.EditorGUILayout.PropertyField(manualRuleProp, new GUIContent("Tự Chọn Trạng Thái Luật"));

        UnityEngine.GUI.enabled = manualRuleProp.boolValue;
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("isYou"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("isNguoi"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("isPush"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("isStop"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("isWin"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("isSach"));
        UnityEditor.EditorGUILayout.PropertyField(serializedObject.FindProperty("isQuet"));
        UnityEngine.GUI.enabled = true;

        serializedObject.ApplyModifiedProperties();
    }
}
#endif
