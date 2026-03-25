using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// DialogueTrigger - Khối trigger kích hoạt hộp thoại khi entity isYou bước vào ô lưới.
///
/// Nguyên lý: Giống WinZone — so sánh GridPosition sau mỗi bước đi
/// (GameManager.OnMoveProcessed), không dùng Physics Collider.
///
/// Cách thiết lập:
///   1. Tạo GameObject trống → Add Component → DialogueTrigger.
///   2. Tạo DialogueSequence asset (Assets → Create → Game → Dialogue Sequence).
///      Điền tên nhân vật, text, ảnh cho từng dòng.
///   3. Kéo asset vào trường "Dialogue Sequence" của DialogueTrigger.
///   4. Kéo GameObject vào đúng ô lưới muốn trigger.
///   5. Chỉnh canRepeat nếu muốn cho trigger lại nhiều lần.
/// </summary>
[ExecuteAlways]
public class DialogueTrigger : MonoBehaviour
{
    [Header("Entity Theo Doi")]
    [Tooltip("Bật để trigger với BẤT KỲ entity isYou nào.")]
    public bool watchAnyIsYou = true;

    [Tooltip("Loại entity được phép trigger (chỉ dùng khi watchAnyIsYou = false).")]
    public ObjectName watchedObjectName = ObjectName.Chi;

    // ─── Cấu hình Hội thoại ──────────────────────────────────────────────────
    [Header("Hội Thoại")]
    [Tooltip("Asset DialogueSequence chứa nội dung thoại.\n" +
             "Tạo bằng: Assets → Create → Game → Dialogue Sequence")]
    public DialogueSequence dialogueSequence;

    [Tooltip("Cho phép trigger lại sau khi đã xem xong.\n" +
             "Tắt = chỉ trigger 1 lần duy nhất trong màn chơi.")]
    public bool canRepeat = false;

    [Tooltip("Chờ trước khi mở hộp thoại (giây). 0 = hiện ngay lập tức.")]
    [Range(0f, 1f)]
    public float delayAfterMove = 0f;

    [Tooltip(
        "Bật: sau khi đọc xong toàn bộ hội thoại, khối trigger sẽ tự ẩn đi.\n" +
        "Tắt: khối trigger giữ nguyên sau khi đọc xong."
    )]
    public bool hideAfterDialogue = false;

    [Tooltip("Thời gian mờ dần ẩn (giây). 0 = ẩn ngay lập tức.")]
    [Range(0f, 2f)]
    public float hideFadeDuration = 0.5f;

    [Header("Kích hoạt Trigger Kế Tiếp")]
    [Tooltip("GameObject trigger sẽ được bật (SetActive=true) sau khi hội thoại này hoàn thành.")]
    public GameObject triggerToActivateOnComplete;

    [Tooltip("Danh sách object sẽ được bật (SetActive=true) sau khi hội thoại hoàn thành.")]
    public List<GameObject> objectsToActivateOnComplete = new List<GameObject>();

    [Header("Ẩn Object Sau Khi Hoàn Thành")]
    [Tooltip("Danh sách object sẽ bị ẩn (SetActive=false) sau khi đọc xong hội thoại.")]
    public List<GameObject> objectsToHideOnComplete = new List<GameObject>();

    // ─── Vị trí Grid ─────────────────────────────────────────────────────────
    [Header("Vị trí trên Lưới (Grid Position)")]
    [Tooltip("Tọa độ ô lưới. Tự động cập nhật khi bạn kéo thả trong Scene.")]
    [SerializeField]
    private Vector2Int _gridPos;

    [Header("Kích thước lưới (Grid Size)")]
    [Tooltip("Độ rộng của trigger (tính theo số ô).")]
    [Min(1)]
    public int gridWidth = 1;

    [Tooltip("Độ cao của trigger (tính theo số ô).")]
    [Min(1)]
    public int gridHeight = 1;

    // ─── Gizmo ───────────────────────────────────────────────────────────────
    [Header("Gizmo")]
    [Tooltip("Màu hiển thị vùng trigger trong Scene view.")]
    public Color gizmoColor = new Color(0.3f, 0.8f, 1f, 0.4f);

    // ─── Trạng thái nội bộ ───────────────────────────────────────────────────
    private bool _hasTriggered             = false; // Cờ "đã trigger 1 lần"
    private bool _isActive                 = false; // Cờ "đang trong quá trình trigger"
    private bool _waitingForPlayerToLeave  = false; // Ngăn loop liên tục khi canRepeat = true

    // ─── Event ───────────────────────────────────────────────────────────────
    /// <summary>
    /// Bắn ngay khi người chơi đọc xong toàn bộ hội thoại.
    /// Các script bên ngoài (VD: TextHintManager) subscribe vào đây để biết
    /// khi dialogue hoàn thành mà không cần coupling trực tiếp.
    /// </summary>
    public event System.Action OnCompleted;

    // =========================================================================
    //  Unity Lifecycle
    // =========================================================================

    void Awake()
    {
        SnapToGrid();
    }

    void Start()
    {
        EnsureLinkedTriggerStartsHidden();

        // Chờ 1 frame để GameManager.Start() chạy xong (Entity đã đăng ký, rules đã parse).
        // Sau đó kiểm tra ngay: nếu player đã đứng sẵn trên ô này → trigger luôn.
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
        EnsureLinkedTriggerStartsHidden();

        if (dialogueSequence == null)
        {
            Debug.LogWarning($"[DialogueTrigger] '{gameObject.name}': " +
                             "Chưa gán DialogueSequence! Hãy kéo asset vào Inspector.");
        }
    }
#endif

    // =========================================================================
    //  Grid Logic (giống WinZone — snap về ô lưới trong cả Edit Mode lẫn Play Mode)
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

    // =========================================================================
    //  Trigger Logic
    // =========================================================================

    /// <summary>
    /// Gọi mỗi khi GameManager xử lý xong 1 bước đi.
    /// Kiểm tra xem có entity isYou nào đứng tại ô này không.
    /// </summary>
    private void OnMoveProcessed()
    {
        if (!Application.isPlaying)  return;
        if (_isActive)               return; // Đang hiện thoại → bỏ qua
        if (_hasTriggered && !canRepeat) return; // Đã trigger + không lặp → bỏ qua
        if (GameManager.Instance == null) return;

        bool isOnTile = IsPlayerOnTile();

        if (isOnTile)
        {
            // Chỉ trigger nếu không phải đang đợi player đi ra ngoài (để tránh loop vô tận)
            if (!_waitingForPlayerToLeave)
            {
                StartCoroutine(TriggerDialogue());
            }
        }
        else
        {
            // Player đã rời khởi ô → reset cờ để lần sau đi vào lại có thể trigger
            _waitingForPlayerToLeave = false;
        }
    }

    private bool IsPlayerOnTile()
    {
        if (GameManager.Instance == null) return false;

        var triggerCells = new System.Collections.Generic.HashSet<Vector2Int>(GetOccupiedPositions());
        
        // Chỉ entity đang được điều khiển (isYou) mới có thể trigger
        var allEntities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var entity in allEntities)
        {
            if (!IsWatchedEntity(entity))
                continue;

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

    /// <summary>
    /// Kiểm tra và trigger ngay nếu player đang đứng trên ô này.
    /// Dùng cho:
    ///   - Khởi tạo scene (Start → InitAfterFrame → CheckNow)
    ///   - Gọi từ bên ngoài (VD: khi trigger được kích hoạt động)
    /// </summary>
    public void CheckNow()
    {
        if (!Application.isPlaying) return;
        if (_isActive)              return;
        if (_hasTriggered && !canRepeat) return;
        if (GameManager.Instance == null) return;

        if (IsPlayerOnTile() && !_waitingForPlayerToLeave)
        {
            StartCoroutine(TriggerDialogue());
        }
    }

    /// <summary>
    /// Coroutine: chờ animation di chuyển xong → tắt input → hiện thoại → bật input.
    /// </summary>
    private IEnumerator TriggerDialogue()
    {
        _isActive     = true;
        _hasTriggered = true;
        
        // Đánh dấu phải đợi player đi ra mới được trigger lần tiếp theo (tránh loop ngay lập tức)
        _waitingForPlayerToLeave = true;

        // Chờ animation di chuyển mượt kết thúc
        if (delayAfterMove > 0f)
            yield return new WaitForSeconds(delayAfterMove);

        // Tắt input — người chơi không di chuyển được trong lúc đọc thoại
        InputHandler.Instance?.DisableInput();

        // Đảm bảo DialogueManager tồn tại
        if (DialogueManager.Instance == null)
        {
            // Tạo mới → AddComponent sẽ gọi Awake() ngay lập tức trong Unity
            // nhưng _uiReady sẽ được set TRONG Awake() nên cần yield 1 frame
            // để đảm bảo SetupUI() hoàn thành trước khi gọi StartDialogue.
            new UnityEngine.GameObject("[DialogueManager]")
                .AddComponent<DialogueManager>();

            yield return null;  // ← Chờ 1 frame: Awake + SetupUI chạy xong
        }

        if (DialogueManager.Instance == null)
        {
            Debug.LogError("[DialogueTrigger] Không thể tạo DialogueManager! Bật lại input.");
            InputHandler.Instance?.EnableInput();
            _isActive = false;
            yield break;
        }

        DialogueManager.Instance.StartDialogue(dialogueSequence, OnDialogueComplete);
    }

    /// <summary>Callback khi người chơi đọc hết thoại.</summary>
    private void OnDialogueComplete()
    {
        _isActive = false;

        InputHandler.Instance?.EnableInput();

        ActivateLinkedTriggerOnComplete();
        if (objectsToHideOnComplete != null && objectsToHideOnComplete.Count > 0)
            StartCoroutine(FadeAndHideLinkedObjectsOnComplete());

        if (hideAfterDialogue)
        {
            StartCoroutine(FadeAndHide());
        }

        OnCompleted?.Invoke();
    }

    private void ActivateLinkedTriggerOnComplete()
    {
        if (objectsToActivateOnComplete != null && objectsToActivateOnComplete.Count > 0)
        {
            foreach (var obj in objectsToActivateOnComplete)
            {
                if (obj == null)
                    continue;

                if (!obj.activeSelf)
                    obj.SetActive(true);
            }
        }

        if (triggerToActivateOnComplete == null)
            return;

        if (!triggerToActivateOnComplete.activeSelf)
            triggerToActivateOnComplete.SetActive(true);
    }

    private void EnsureLinkedTriggerStartsHidden()
    {
        if (objectsToActivateOnComplete != null && objectsToActivateOnComplete.Count > 0)
        {
            foreach (var obj in objectsToActivateOnComplete)
            {
                if (obj == null || obj == gameObject)
                    continue;

                if (obj.activeSelf)
                    obj.SetActive(false);
            }
        }

        if (triggerToActivateOnComplete == null)
            return;

        if (triggerToActivateOnComplete == gameObject)
            return;

        if (triggerToActivateOnComplete.activeSelf)
            triggerToActivateOnComplete.SetActive(false);
    }

    private IEnumerator FadeAndHideLinkedObjectsOnComplete()
    {
        if (objectsToHideOnComplete == null || objectsToHideOnComplete.Count == 0)
            yield break;

        var spritesToFade = new List<SpriteRenderer>();
        var spriteStartColors = new List<Color>();
        var graphicsToFade = new List<Graphic>();
        var graphicStartColors = new List<Color>();
        var activeObjects = new List<GameObject>();

        foreach (var obj in objectsToHideOnComplete)
        {
            if (obj == null || !obj.activeSelf)
                continue;

            activeObjects.Add(obj);

            var spriteRenderers = obj.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in spriteRenderers)
            {
                if (sr == null)
                    continue;

                spritesToFade.Add(sr);
                spriteStartColors.Add(sr.color);
            }

            var graphics = obj.GetComponentsInChildren<Graphic>(true);
            foreach (var graphic in graphics)
            {
                if (graphic == null)
                    continue;

                graphicsToFade.Add(graphic);
                graphicStartColors.Add(graphic.color);
            }
        }

        if (hideFadeDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < hideFadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / hideFadeDuration);

                for (int i = 0; i < spritesToFade.Count; i++)
                {
                    if (spritesToFade[i] == null)
                        continue;

                    Color c = spriteStartColors[i];
                    spritesToFade[i].color = new Color(c.r, c.g, c.b, Mathf.Lerp(c.a, 0f, t));
                }

                for (int i = 0; i < graphicsToFade.Count; i++)
                {
                    if (graphicsToFade[i] == null)
                        continue;

                    Color c = graphicStartColors[i];
                    graphicsToFade[i].color = new Color(c.r, c.g, c.b, Mathf.Lerp(c.a, 0f, t));
                }

                yield return null;
            }
        }

        foreach (var obj in activeObjects)
        {
            if (obj != null && obj.activeSelf)
                obj.SetActive(false);
        }
    }

    /// <summary>
    /// Fade out SpriteRenderer rồi ẩn hoàn toàn GameObject của trigger.
    /// Sau khi ẩn, khối không còn trigger được nữa (gameObject inactive).
    /// </summary>
    private IEnumerator FadeAndHide()
    {
        var sr = GetComponent<SpriteRenderer>();

        if (sr != null && hideFadeDuration > 0f)
        {
            // Fade out SpriteRenderer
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

        // Tắt toàn bộ GameObject → OnDisable hủy subscribe OnMoveProcessed
        // → khối không bao giờ trigger thêm nữa
        gameObject.SetActive(false);
    }

    // =========================================================================
    //  Gizmos — Hiển thị ô trigger trong Scene view
    // =========================================================================

    void OnDrawGizmos()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);

        // Hình vuông màu xanh dương (phân biệt với WinZone vàng)
        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(transform.position, size * 0.85f);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(transform.position, size * 0.95f);

#if UNITY_EDITOR
        bool missingSeq  = dialogueSequence == null;
        int  lineCount   = missingSeq ? 0 : dialogueSequence.lines?.Count ?? 0;

        GUIStyle style = new GUIStyle();
        style.normal.textColor = missingSeq ? Color.red : new Color(0.3f, 0.9f, 1f);
        style.fontSize         = 10;
        style.fontStyle        = FontStyle.Bold;
        style.alignment        = TextAnchor.LowerCenter;

        string seqInfo = missingSeq
            ? "⚠ Chưa gán Sequence!"
            : $"'{dialogueSequence.name}' ({lineCount} dòng)";

        string watchTag = watchAnyIsYou ? "ANY isYou" : watchedObjectName.ToString();
        string repeatTag = canRepeat ? " [lặp]" : " [1 lần]";
        string hideTag   = hideAfterDialogue ? " [ẩn sau]" : "";

        UnityEditor.Handles.Label(
            transform.position + Vector3.up * cellSize * 0.55f * gridHeight,
            $"DIALOGUE\n({_gridPos.x},{_gridPos.y})\n{watchTag}\n{seqInfo}{repeatTag}{hideTag}",
            style);
#endif
    }

    void OnDrawGizmosSelected()
    {
        float cellSize = GridManager.Instance != null ? GridManager.Instance.GetCellSize() : 1f;
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0f);
        Gizmos.color = new Color(0.3f, 0.9f, 1f, 1f);
        Gizmos.DrawWireCube(transform.position, size * 1.15f);
    }
}
