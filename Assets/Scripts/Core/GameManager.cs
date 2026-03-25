using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GameManager - Quản lý entities và rules.
/// Input/movement đã tách ra InputHandler/MovementController.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private List<Entity> _entities = new List<Entity>();

    /// <summary>
    /// Bắn sau mỗi lần di chuyển được xử lý xong.
    /// WinZone và các hệ thống khác subscribe vào đây.
    /// </summary>
    public static event System.Action OnMoveProcessed;

    /// <summary>
    /// Bắn sau mỗi lần ParseRules hoàn tất và đã sync luật vào entity.
    /// Dùng cho các trigger dựa trên luật (vd: đổi scene khi luật cụ thể active).
    /// </summary>
    public static event System.Action OnRulesParsed;

    [Header("Luật Đang Active")]
    public HashSet<ObjectName> PlayerTypes = new HashSet<ObjectName>();
    public HashSet<ObjectName> NguoiTypes  = new HashSet<ObjectName>();
    public HashSet<ObjectName> PushTypes   = new HashSet<ObjectName>();
    public HashSet<ObjectName> StopTypes   = new HashSet<ObjectName>();
    public HashSet<ObjectName> WinTypes    = new HashSet<ObjectName>();
    public HashSet<ObjectName> SachTypes   = new HashSet<ObjectName>();
    public HashSet<ObjectName> QuetTypes   = new HashSet<ObjectName>();

    // Luật trạng thái cửa
    public HashSet<ObjectName> DoorOpenTypes  = new HashSet<ObjectName>();
    public HashSet<ObjectName> DoorCloseTypes = new HashSet<ObjectName>();

    [Header("Cài Đặt Game")]
    [Tooltip("Mặc định tất cả khối chữ sẽ có luật ĐẨY và DỪNG (như Baba Is You)")]
    public bool textBlocksAlwaysPushable = true;

    [Tooltip("Nếu bật, tự động đặt CHỊ là BẠN khi không có luật BẠN nào")]
    public bool autoEnableChiAsPlayer = true;

    [Tooltip("Tự động snap tất cả entities về grid khi start")]
    public bool autoSnapOnStart = true;

    [Header("Gợi ý Mấp Mé")]
    [Tooltip("Bật để hiện hộp thoại nhắc khi xếp chữ bị mấp mé.")]
    public bool showMisalignmentHint = true;

    [Header("Respawn")]
    [Tooltip("ObjectName sẽ được respawn khi chạm nguy hiểm (dùng khi không bật respawnCurrentControlledPlayer).")]
    public ObjectName fishObjectName = ObjectName.Ca;

    [Tooltip("Bật để respawn theo nhân vật đang được điều khiển (isYou), thay vì cố định theo ObjectName.")]
    public bool respawnCurrentControlledPlayer = false;

    [Tooltip("ObjectName nguy hiểm. Mặc định là Cua")]
    public ObjectName fishHazardObjectName = ObjectName.Cua;

    [Tooltip("Vị trí grid spawn của Cá trong scene hiện tại")]
    public Vector2Int fishRespawnGridPosition = Vector2Int.zero;

    [Tooltip("Thời gian khóa input khi Cá bị kẹp và respawn")]
    [Range(0f, 0.5f)]
    public float fishRespawnLockDuration = 0.08f;

    [Tooltip("DialogueSequence hiện khi có khối ngôn từ mới bị mấp mé. Để trống = không hiện hint.")]
    public DialogueSequence misalignmentHintDialogue;

    [Header("Gợi ý Xung Đột")]
    [Tooltip("Bật để hiện hộp thoại nhắc khi có luật xung đột (đóng+mở, đẩy+chặn...).")]
    public bool showConflictHint = true;

    [Tooltip("DialogueSequence hiện khi có ObjectName mới bị xung đột luật. Để trống = không hiện.")]
    public DialogueSequence conflictHintDialogue;

    // Theo dõi entity mấp mé hiện tại (chỉ nhắc khi có entity mới)
    private HashSet<Entity>     _currentlyMisaligned  = new HashSet<Entity>();
    // Theo dõi ObjectName xung đột hiện tại (chỉ nhắc khi có cái mới)
    private HashSet<ObjectName> _currentlyConflicted  = new HashSet<ObjectName>();
    private HashSet<(ObjectName hunter, ObjectName prey)> _activeKepRules = new HashSet<(ObjectName hunter, ObjectName prey)>();
    private HashSet<ObjectName> _activeKepPlayerHunters = new HashSet<ObjectName>();
    private HashSet<(ObjectName hunter, ObjectName prey)> _activeMoRules = new HashSet<(ObjectName hunter, ObjectName prey)>();
    private readonly Dictionary<Entity, Vector2Int> _initialRespawnPositions = new Dictionary<Entity, Vector2Int>();
    private bool _isFishRespawning;

    // =========================================================================
    //  LIFECYCLE
    // =========================================================================

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        RefreshEntityList();

        if (autoSnapOnStart)
            SnapAllEntitiesToGrid();

        CacheInitialRespawnPositions();

        ParseRules();

        if (UndoManager.Instance != null)
            UndoManager.Instance.RebuildEntityMap(_entities);

        if (InputHandler.Instance != null)
        {
            InputHandler.Instance.OnMoveInput       += OnMoveInput;
            InputHandler.Instance.OnRestartInput    += OnRestartInput;
            InputHandler.Instance.OnSnapToGridInput += OnSnapToGridInput;
            InputHandler.Instance.OnUndoInput       += OnUndoInput;
        }
    }

    void OnDestroy()
    {
        if (InputHandler.Instance != null)
        {
            InputHandler.Instance.OnMoveInput       -= OnMoveInput;
            InputHandler.Instance.OnRestartInput    -= OnRestartInput;
            InputHandler.Instance.OnSnapToGridInput -= OnSnapToGridInput;
            InputHandler.Instance.OnUndoInput       -= OnUndoInput;
        }
    }

    // =========================================================================
    //  ENTITY MANAGEMENT
    // =========================================================================

    public void AddEntity(Entity entity)
    {
        if (entity == null || _entities.Contains(entity))
            return;

        _entities.Add(entity);

        if (!_initialRespawnPositions.ContainsKey(entity))
            _initialRespawnPositions[entity] = entity.GridPosition;
    }

    public void RemoveEntity(Entity entity)
    {
        if (entity != null)
        {
            _entities.Remove(entity);
            _initialRespawnPositions.Remove(entity);
        }
    }

    public List<Entity> GetAllEntities() => new List<Entity>(_entities);

    /// <summary>
    /// Trả về danh sách entity gốc để duyệt KHÔNG cấp phát bộ nhớ.
    /// Không được Add/Remove trực tiếp từ danh sách này ở bên ngoài GameManager.
    /// </summary>
    public List<Entity> GetAllEntitiesRaw() => _entities;

    /// <summary>
    /// Lấy danh sách entities đang mang thuộc tính NGƯỜI (NguoiTypes).
    /// </summary>
    public List<Entity> GetNguoiEntities()
    {
        var result = new List<Entity>();
        foreach (var e in _entities)
            if (e != null && !e.isText && NguoiTypes.Contains(e.objectName))
                result.Add(e);
        return result;
    }

    public void RefreshEntityList()
    {
        _entities = new List<Entity>(FindObjectsByType<Entity>(FindObjectsSortMode.None));
    }

    private void CacheInitialRespawnPositions()
    {
        _initialRespawnPositions.Clear();

        foreach (var entity in _entities)
        {
            if (entity == null)
                continue;

            _initialRespawnPositions[entity] = entity.GridPosition;
        }
    }

    // =========================================================================
    //  INPUT HANDLERS
    // =========================================================================

    private void OnMoveInput(Vector2Int direction)
    {
        GameState snapshotBeforeMove = null;
        if (UndoManager.Instance != null)
            snapshotBeforeMove = GameState.CreateSnapshot(_entities, UndoManager.Instance.MoveCount);

        if (MovementController.Instance != null)
        {
            bool moved = MovementController.Instance.TryMovePlayers(direction);
            if (moved)
            {
                if (UndoManager.Instance != null)
                    UndoManager.Instance.SaveSnapshot(snapshotBeforeMove);

                MovementController.Instance.InvalidateCache();
                ParseRules();
                CheckInteractions();
                OnMoveProcessed?.Invoke();
            }
        }
    }

    private void OnRestartInput()
    {
        if (UndoManager.Instance != null)
            UndoManager.Instance.ClearHistory();
        SceneTransition.Reload();
    }

    private void OnUndoInput()
    {
        if (UndoManager.Instance != null)
        {
            bool undone = UndoManager.Instance.Undo();
            if (undone)
            {
                if (MovementController.Instance != null)
                    MovementController.Instance.InvalidateCache();
                ParseRules();
            }
        }
    }

    private void OnSnapToGridInput()
    {
        SnapAllEntitiesToGrid();
    }

    public void SnapAllEntitiesToGrid()
    {
        foreach (var e in _entities)
            if (e != null) { e.SnapToGrid(); }

        if (MovementController.Instance != null)
            MovementController.Instance.InvalidateCache();
    }

    // =========================================================================
    //  INTERACTIONS
    // =========================================================================

    private void CheckInteractions()
    {
        if (MovementController.Instance == null) return;
        if (_isFishRespawning) return;

        HashSet<Entity> fishToRespawn = null;

        foreach (var e in _entities)
        {
            if (e == null) continue;
            var myPositions = e.GetOccupiedPositions();

            // 1. BẠN chạm THẮNG
            if (e.isYou)
            {
                foreach (var pos in myPositions)
                {
                    if (!MovementController.Instance.TryGetEntitiesAt(pos, out var entitiesAtPos))
                        continue;

                    foreach (var other in entitiesAtPos)
                    {
                        if (other != null && other != e && other.isWin)
                        {
                            return;
                        }
                    }
                }
            }

            // 2. QUÉT chạm BẨN
            if (e.isQuet)
            {
                foreach (var pos in myPositions)
                {
                    if (!MovementController.Instance.TryGetEntitiesAt(pos, out var entitiesAtPos))
                        continue;

                    foreach (var other in entitiesAtPos)
                    {
                        if (other != null && other != e)
                        {
                            DirtyObject dirtyObj = other.GetComponent<DirtyObject>();
                            if (dirtyObj != null && !dirtyObj.IsCleaned)
                                dirtyObj.OnQuetEntityTouch(e);
                        }
                    }
                }
            }

            // 3. Entity mục tiêu chạm hazard + có luật "Hazard KEP Target" -> respawn
            if (IsRespawnTarget(e))
            {
                bool touchedHazard = false;

                foreach (var pos in myPositions)
                {
                    if (!MovementController.Instance.TryGetEntitiesAt(pos, out var entitiesAtPos))
                        continue;

                    foreach (var other in entitiesAtPos)
                    {
                        if (other != null
                            && other != e
                            && other.objectName == fishHazardObjectName
                            && (HasActiveKepRule(other.objectName, e.objectName)
                                || HasActiveKepPlayerRule(other.objectName, e)))
                        {
                            touchedHazard = true;
                            break;
                        }
                    }

                    if (touchedHazard)
                        break;
                }

                if (touchedHazard)
                {
                    fishToRespawn ??= new HashSet<Entity>();
                    fishToRespawn.Add(e);
                }
            }
        }

        if (fishToRespawn != null && fishToRespawn.Count > 0)
        {
            StartCoroutine(RespawnFishEntitiesRoutine(fishToRespawn));
        }
    }

    private IEnumerator RespawnFishEntitiesRoutine(HashSet<Entity> fishes)
    {
        _isFishRespawning = true;

        if (InputHandler.Instance != null)
            InputHandler.Instance.DisableInput();

        var validFishes = new List<Entity>();
        var originalScales = new Dictionary<Entity, Vector3>();

        foreach (var fish in fishes)
        {
            if (fish == null) continue;

            if (MovementController.Instance != null)
                MovementController.Instance.CancelActiveMove(fish);

            fish.SetMovingAnimation(false);
            validFishes.Add(fish);
            originalScales[fish] = fish.transform.localScale;
            fish.transform.localScale = Vector3.zero;
        }

        if (fishRespawnLockDuration > 0f)
            yield return new WaitForSeconds(fishRespawnLockDuration);

        foreach (var fish in validFishes)
        {
            fish.SetGridPosition(ResolveFishRespawnPosition(fish));

            if (originalScales.TryGetValue(fish, out Vector3 originalScale))
                fish.transform.localScale = originalScale;
            else
                fish.transform.localScale = Vector3.one;

            if (fish.dustParticle != null)
                fish.dustParticle.Emit(10);

            StartCoroutine(PlayRespawnPop(fish.transform, fish.transform.localScale));
        }

        if (MovementController.Instance != null)
            MovementController.Instance.InvalidateCache();

        if (InputHandler.Instance != null)
            InputHandler.Instance.EnableInput();

        _isFishRespawning = false;
    }

    private Vector2Int ResolveFishRespawnPosition(Entity entity)
    {
        if (entity != null && _initialRespawnPositions.TryGetValue(entity, out Vector2Int initialPos))
            return initialPos;

        return fishRespawnGridPosition;
    }

    private bool IsRespawnTarget(Entity entity)
    {
        if (entity == null || !entity.isYou)
            return false;

        if (respawnCurrentControlledPlayer)
            return true;

        return entity.objectName == fishObjectName;
    }

    private IEnumerator PlayRespawnPop(Transform target, Vector3 originalScale)
    {
        if (target == null) yield break;

        Vector3 popScale = originalScale * 1.15f;
        float duration = 0.08f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (target == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            target.localScale = Vector3.Lerp(popScale, originalScale, t);
            yield return null;
        }

        if (target != null)
            target.localScale = originalScale;
    }

    // =========================================================================
    //  RULE PARSING  — Cốt lõi hệ thống luật
    // =========================================================================

    /// <summary>
    /// Đọc mọi đoạn Văn Bản Chữ theo ngữ pháp: CHỦ + LÀ/ĐANG + VỊ.
    /// Kiểm tra CẢ 4 HƯỚNG quanh mỗi từ nối (trái, phải, trên, dưới).
    /// Với mỗi từ nối, thử tất cả cặp (hướng_chủ_ngữ ≠ hướng_vị_ngữ).
    /// → Hỗ trợ xếp ngang, dọc, hoặc bất kỳ hướng nào đều được.
    /// </summary>
    public void ParseRules()
    {
        PlayerTypes.Clear();
        NguoiTypes.Clear();
        PushTypes.Clear();
        StopTypes.Clear();
        WinTypes.Clear();
        SachTypes.Clear();
        QuetTypes.Clear();
        DoorOpenTypes.Clear();
        DoorCloseTypes.Clear();
        _activeKepRules.Clear();
        _activeKepPlayerHunters.Clear();
        _activeMoRules.Clear();

        // Thu thập tất cả khối chữ (text entity)
        var texts = new List<Entity>();
        foreach (var e in _entities)
            if (e != null && e.isText)
                texts.Add(e);

        // ─── 4 hướng ────────────────────────────────────────────────────────
        var dirs     = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };

        var textAtPos = new Dictionary<Vector2Int, Entity>(texts.Count * 2);
        foreach (var t in texts)
        {
            if (t == null) continue;
            foreach (var pos in t.GetOccupiedPositions())
            {
                if (!textAtPos.ContainsKey(pos))
                    textAtPos.Add(pos, t);
            }
        }

        // ─── Duyệt từng từ nối (LÀ / ĐANG / KẸP / MỔ) ─────────────────────────
        bool trackMisalignment = showMisalignmentHint && misalignmentHintDialogue != null;
        var thisMisaligned = trackMisalignment ? new HashSet<Entity>() : null;

        foreach (var tCenter in texts)
        {
            bool isLA   = tCenter.loaiTu == TuLoai.TuNoi && tCenter.tuNoi == TuNoi.LA;
            bool isDANG = tCenter.loaiTu == TuLoai.TuNoi && tCenter.tuNoi == TuNoi.DANG;
            bool isKEP  = tCenter.loaiTu == TuLoai.TuNoi && tCenter.tuNoi == TuNoi.KEP;
            bool isMO   = tCenter.loaiTu == TuLoai.TuNoi && tCenter.tuNoi == TuNoi.MO;
            if (!isLA && !isDANG && !isKEP && !isMO) continue;

            // Lấy entity lân cận tại 4 hướng, truyền collector để nhận entity bị loại
            var neighborSets = new HashSet<Entity>[4];
            for (int i = 0; i < 4; i++)
            {
                neighborSets[i] = GetNeighborsInDirection(tCenter, dirs[i], textAtPos, thisMisaligned);
            }

            if (isKEP)
            {
                // Cú pháp có hướng: [DanhTừ] KẸP [DanhTừ]
                // Hỗ trợ đủ 4 hướng trên 2 trục.
                ApplyKepRules(neighborSets[0], neighborSets[1]);
                ApplyKepRules(neighborSets[1], neighborSets[0]);
                ApplyKepRules(neighborSets[3], neighborSets[2]);
                ApplyKepRules(neighborSets[2], neighborSets[3]);
                continue;
            }

            if (isMO)
            {
                // Cú pháp có hướng: [DanhTừ] MỔ [DanhTừ]
                ApplyMoRules(neighborSets[0], neighborSets[1]);
                ApplyMoRules(neighborSets[1], neighborSets[0]);
                ApplyMoRules(neighborSets[3], neighborSets[2]);
                ApplyMoRules(neighborSets[2], neighborSets[3]);
                continue;
            }

            // Duyệt mọi cặp (nounDirIdx, wordDirIdx) với nounDirIdx ≠ wordDirIdx
            for (int nounDirIdx = 0; nounDirIdx < 4; nounDirIdx++)
            {
                foreach (var nounEnt in neighborSets[nounDirIdx])
                {
                    if (!IsNounWord(nounEnt) && !IsRoleWord(nounEnt)) continue;

                    for (int wordDirIdx = 0; wordDirIdx < 4; wordDirIdx++)
                    {
                        if (wordDirIdx == nounDirIdx) continue;
                        foreach (var wordEnt in neighborSets[wordDirIdx])
                        {
                            if (wordEnt == nounEnt) continue;
                            EvaluateSentence(nounEnt, wordEnt, isLA, isDANG);
                        }
                    }
                }
            }
        }

        // ─── Cứu cánh ─────────────────────────────────────────────────────
        if (autoEnableChiAsPlayer && PlayerTypes.Count == 0)
        {
            PlayerTypes.Add(ObjectName.Chi);
        }
        if (NguoiTypes.Count == 0)
        {
            NguoiTypes.Add(ObjectName.Chi);
        }

        // ─── So sánh với lượt trước, hiện hint nếu có entity MỚI bị mấp mé ──────────
        bool hasNewMisaligned = false;
        if (trackMisalignment)
        {
            foreach (var e in thisMisaligned)
            {
                if (!_currentlyMisaligned.Contains(e))
                {
                    hasNewMisaligned = true;
                    break;
                }
            }

            _currentlyMisaligned = thisMisaligned;
        }
        else
        {
            _currentlyMisaligned.Clear();
        }

        if (hasNewMisaligned
            && showMisalignmentHint
            && misalignmentHintDialogue != null
            && DialogueManager.Instance != null
            && !DialogueManager.Instance.IsShowing)
        {
            DialogueManager.Instance.StartDialogue(misalignmentHintDialogue);
        }

        // ─── Giải quyết xung đột luật đối nghịch ─────────────────────────────────
        bool trackConflictHint = showConflictHint && conflictHintDialogue != null;
        var thisConflicted = trackConflictHint ? new HashSet<ObjectName>() : null;
        ResolveConflict(DoorOpenTypes, DoorCloseTypes, "ĐANG MỞ",  "ĐANG ĐÓNG", thisConflicted);
        ResolveConflict(PushTypes,     StopTypes,      "LÀ ĐẨY",   "LÀ DỪNG",  thisConflicted);
        ResolveConflict(PlayerTypes,   StopTypes,      "LÀ BẠN",   "LÀ DỪNG",  thisConflicted);

        // Show hint nếu có ObjectName mới xung đột
        bool hasNewConflict = false;
        if (trackConflictHint)
        {
            foreach (var obj in thisConflicted)
                if (!_currentlyConflicted.Contains(obj)) { hasNewConflict = true; break; }
            _currentlyConflicted = thisConflicted;
        }
        else
        {
            _currentlyConflicted.Clear();
        }

        if (hasNewConflict && showConflictHint
            && conflictHintDialogue != null
            && DialogueManager.Instance != null
            && !DialogueManager.Instance.IsShowing)
        {
            DialogueManager.Instance.StartDialogue(conflictHintDialogue);
        }

        SyncRulesToEntities();
        OnRulesParsed?.Invoke();

        if (CameraFollow.Instance != null)
            CameraFollow.Instance.RefreshTarget();
    }

    /// <summary>
    /// Đánh giá cặp (Chủ Ngữ, Vị Ngữ/Trạng Thái) quanh từ nối LÀ/ĐANG.
    /// </summary>
    private void EvaluateSentence(Entity nounEnt, Entity wordEnt,
                                  bool isLA, bool isDANG)
    {
        if (nounEnt == null || wordEnt == null) return;

        bool isNoun  = IsNounWord(nounEnt);
        bool isRole  = IsRoleWord(nounEnt);
        bool isProp  = IsPropertyWord(wordEnt);
        bool isState = IsStateWord(wordEnt);
        bool isNoun2 = IsNounWord(wordEnt);

        if (isLA)
        {
            if (isNoun && isProp)
            {
                ApplyRule(nounEnt, wordEnt);
            }
            else if (isRole && isNoun2)
            {
                ApplyRoleRule(nounEnt, wordEnt);
            }
        }
        else if (isDANG)
        {
            if (isNoun && isState)
            {
                ApplyDoorRule(nounEnt, wordEnt);
            }
        }
    }

    // =========================================================================
    //  CONFLICT RESOLUTION
    // =========================================================================

    /// <summary>
    /// Hủy cả 2 luật đối nghịch khi cùng 1 ObjectName có mặt trong cả setA lẫn setB.
    /// Phần tử xung đột được thêm vào <paramref name="collectedOut"/> để tracking hint.
    /// </summary>
    private void ResolveConflict(HashSet<ObjectName> setA, HashSet<ObjectName> setB,
                                 string nameA, string nameB,
                                 HashSet<ObjectName> collectedOut)
    {
        var conflict = new HashSet<ObjectName>(setA);
        conflict.IntersectWith(setB);

        foreach (var obj in conflict)
        {
            setA.Remove(obj);
            setB.Remove(obj);
            collectedOut?.Add(obj);
        }
    }

    private void ApplyKepRules(HashSet<Entity> hunterCandidates, HashSet<Entity> preyCandidates)
    {
        foreach (var hunterEnt in hunterCandidates)
        {
            if (!IsNounWord(hunterEnt)) continue;

            ObjectName hunter = GetNounFromEntity(hunterEnt);
            if (hunter == ObjectName.Empty) continue;

            foreach (var preyEnt in preyCandidates)
            {
                if (IsNounWord(preyEnt))
                {
                    ObjectName prey = GetNounFromEntity(preyEnt);
                    if (prey == ObjectName.Empty) continue;

                    _activeKepRules.Add((hunter, prey));
                }
                else if (IsPlayerRoleWord(preyEnt))
                {
                    _activeKepPlayerHunters.Add(hunter);
                }
            }
        }
    }

    private bool HasActiveKepRule(ObjectName hunter, ObjectName prey)
    {
        return _activeKepRules.Contains((hunter, prey));
    }

    private bool HasActiveKepPlayerRule(ObjectName hunter, Entity preyEntity)
    {
        if (preyEntity == null || !preyEntity.isYou)
            return false;

        return _activeKepPlayerHunters.Contains(hunter);
    }

    private void ApplyMoRules(HashSet<Entity> hunterCandidates, HashSet<Entity> preyCandidates)
    {
        foreach (var hunterEnt in hunterCandidates)
        {
            if (!IsNounWord(hunterEnt)) continue;

            ObjectName hunter = GetNounFromEntity(hunterEnt);
            if (hunter == ObjectName.Empty) continue;

            foreach (var preyEnt in preyCandidates)
            {
                if (!IsNounWord(preyEnt)) continue;

                ObjectName prey = GetNounFromEntity(preyEnt);
                if (prey == ObjectName.Empty) continue;

                _activeMoRules.Add((hunter, prey));
            }
        }
    }

    public bool HasActiveMoRule(ObjectName hunter, ObjectName prey)
    {
        return _activeMoRules.Contains((hunter, prey));
    }

    // =========================================================================
    //  SYNC RULES → ENTITIES
    // =========================================================================

    private void SyncRulesToEntities()
    {
        foreach (var e in _entities)
        {
            if (e == null) continue;

            if (e.useManualRuleState)
                continue;

            // Reset tất cả trạng thái
            e.isYou   = false;
            e.isNguoi = false;
            e.isWin   = false;
            e.isSach  = false;
            e.isQuet  = false;

            if (e.isText)
            {
                // ── Khối Chữ: tự động có luật ĐẨY + DỪNG nếu config GameManager cho phép ──
                // Gán trực tiếp, KHÔNG đi qua bước "reset false rồi gán lại"
                bool autoPush = textBlocksAlwaysPushable && e.isTextPhysicsOn;
                e.isPush = autoPush;
                e.isStop = autoPush;
            }
            else
            {
                // ── Object thường: reset push/stop, sau đó gán theo luật ──
                e.isPush = false;
                e.isStop = false;

                if (PlayerTypes.Contains(e.objectName)) e.isYou   = true;
                if (NguoiTypes.Contains(e.objectName))  e.isNguoi = true;
                if (WinTypes.Contains(e.objectName))    e.isWin   = true;
                if (SachTypes.Contains(e.objectName))   e.isSach  = true;
                if (QuetTypes.Contains(e.objectName))   e.isQuet  = true;

                // Luật cửa có ưu tiên cao hơn DỪNG / ĐẨY thông thường
                if (DoorOpenTypes.Contains(e.objectName))
                {
                    e.isStop = false;
                    e.isPush = false;
                }
                else if (DoorCloseTypes.Contains(e.objectName))
                {
                    e.isStop = true;
                    e.isPush = false;
                }
                else
                {
                    e.isStop = StopTypes.Contains(e.objectName);
                    e.isPush = PushTypes.Contains(e.objectName);
                }

                bool hasDoorRule = DoorOpenTypes.Contains(e.objectName)
                                || DoorCloseTypes.Contains(e.objectName);
                if (IsInherentlyNguoi(e.objectName) && !e.isYou && !e.isStop && !e.isPush && !hasDoorRule)
                {
                    e.isNguoi = true;
                    e.isPush  = true;
                }
            }
        }
    }

    public void NotifyManualRuleStateChanged(Entity entity)
    {
        if (MovementController.Instance != null)
            MovementController.Instance.InvalidateCache();

        if (CameraFollow.Instance != null)
            CameraFollow.Instance.RefreshTarget();

    }

    // =========================================================================
    //  HELPERS — Áp dụng luật cụ thể
    // =========================================================================

    private void ApplyRule(Entity nounEnt, Entity propertyEnt)
    {
        ObjectName obj = GetNounFromEntity(nounEnt);
        if (obj == ObjectName.Empty) return;

        switch (propertyEnt.tuViNgu)
        {
            case ViNgu.BAN:   PlayerTypes.Add(obj); break;
            case ViNgu.DAY:   PushTypes.Add(obj);   break;
            case ViNgu.DUNG:  StopTypes.Add(obj);   break;
            case ViNgu.THANG: WinTypes.Add(obj);    break;
            case ViNgu.SACH:  SachTypes.Add(obj);   break;
            case ViNgu.QUET:  QuetTypes.Add(obj);   break;
        }
    }

    private void ApplyRoleRule(Entity roleEnt, Entity nounEnt)
    {
        ObjectName obj = GetNounFromEntity(nounEnt);
        if (obj == ObjectName.Empty) return;

        if (roleEnt.loaiTu == TuLoai.ViNgu_LuatLe && roleEnt.tuViNgu == ViNgu.BAN)
        {
            PlayerTypes.Add(obj);
        }
        else if (roleEnt.loaiTu == TuLoai.ChuNgu_Nguoi && roleEnt.tuNguoi == TuNguoi.Nguoi)
        {
            PlayerTypes.Add(obj);
            NguoiTypes.Add(obj);
        }
    }

    private void ApplyDoorRule(Entity nounEnt, Entity stateEnt)
    {
        ObjectName obj = GetNounFromEntity(nounEnt);
        if (obj == ObjectName.Empty) return;

        if (stateEnt.loaiTu == TuLoai.TrangThai && stateEnt.tuTrangThai == TrangThai.MO)
        {
            DoorOpenTypes.Add(obj);
        }
        else if (stateEnt.loaiTu == TuLoai.TrangThai && stateEnt.tuTrangThai == TrangThai.DONG)
        {
            DoorCloseTypes.Add(obj);
        }
    }

    // =========================================================================
    //  HELPERS — Tra cứu
    // =========================================================================

    private ObjectName GetNounFromEntity(Entity e)
    {
        if (e.loaiTu == TuLoai.ChuNgu_Nguoi)
        {
            if (System.Enum.TryParse<ObjectName>(e.tuNguoi.ToString(), out var n)) return n;
        }
        else if (e.loaiTu == TuLoai.ChuNgu_Vat)
        {
            if (System.Enum.TryParse<ObjectName>(e.tuVat.ToString(), out var n)) return n;
        }
        return ObjectName.Empty;
    }

    private string GetWordString(Entity e)
    {
        switch (e.loaiTu)
        {
            case TuLoai.ChuNgu_Nguoi: return e.tuNguoi.ToString();
            case TuLoai.ChuNgu_Vat:   return e.tuVat.ToString();
            case TuLoai.TuNoi:        return e.tuNoi.ToString();
            case TuLoai.ViNgu_LuatLe: return e.tuViNgu.ToString();
            case TuLoai.TrangThai:    return e.tuTrangThai.ToString();
            default:                  return "Empty";
        }
    }

    private static Entity GetTextAt(Vector2Int pos, Dictionary<Vector2Int, Entity> textAtPos)
    {
        textAtPos.TryGetValue(pos, out var found);
        return found;
    }

    /// <summary>
    /// Lấy các entity text nằm kề với <paramref name="center"/> theo hướng <paramref name="dir"/>,
    /// theo luật "khớp mặt hoàn toàn" (không mấp mé):
    ///
    ///   1. Tính faceSet = tập ô sát ngoài mặt của center theo hướng dir.
    ///   2. Tìm ứng viên: entity có ít nhất 1 ô nằm trong faceSet.
    ///   3. Lọc "mấp mé": xét tất cả ô của ứng viên nằm trên cùng "lớp mặt"
    ///      (cùng tọa độ sâu với faceSet). Nếu bất kỳ ô nào vượt ra ngoài faceSet
    ///      → entity bị loại (mấp mé).
    ///
    /// Kết quả:
    ///   - Entity 1×1: hợp lệ khi ô duy nhất nằm trong faceSet (linh hoạt).
    ///   - Entity 2×1 (song song mặt): hợp lệ khi CẢ 2 ô đều trong faceSet (khít hoàn toàn).
    ///   - Entity 2×1 (mấp mé 1 ô): bị loại.
    /// </summary>
    private HashSet<Entity> GetNeighborsInDirection(Entity center, Vector2Int dir,
                                                    Dictionary<Vector2Int, Entity> textAtPos,
                                                    HashSet<Entity> misalignedOut = null)
    {
        var centerCells = center.GetOccupiedPositions();
        var centerCellSet = new HashSet<Vector2Int>(centerCells);

        // ── 1. Tính faceSet: ô sát ngoài mặt center theo hướng dir ────────
        var faceSet = new HashSet<Vector2Int>();
        foreach (var cell in centerCells)
        {
            var fc = cell + dir;
            if (!centerCellSet.Contains(fc))
                faceSet.Add(fc);
        }
        if (faceSet.Count == 0) return new HashSet<Entity>();

        // ── 2. Tìm ứng viên (ít nhất 1 ô trong faceSet) ──────────────────
        var candidates = new HashSet<Entity>();
        foreach (var fc in faceSet)
        {
            var ent = GetTextAt(fc, textAtPos);
            if (ent != null && ent != center)
                candidates.Add(ent);
        }

        // ── 3. Lấy tọa độ "lớp mặt" ──────────────────────────────────────
        // Tất cả ô trong faceSet đều cùng độ sâu theo trục của dir:
        //   dir ngang (LEFT/RIGHT): trục sâu = x  → lấy .x
        //   dir dọc   (UP/DOWN):   trục sâu = y  → lấy .y
        int faceLayerCoord;
        {
            var anyFace = Vector2Int.zero;
            foreach (var f in faceSet) { anyFace = f; break; }
            faceLayerCoord = (dir.x != 0) ? anyFace.x : anyFace.y;
        }

        // ── 4. Lọc: layer cells của ứng viên phải CHÍNH XÁC BẰNG faceSet ──
        // Không thiếu ô (mấp mé nhỏ), không thừa ô (mấp mé to).
        // Ví dụ: ĐANG (2 ô) → faceSet gồm 2 ô → entity kề phải có đúng 2 ô ở lớp đó.
        //        ĐANG (1 ô) → faceSet gồm 1 ô → entity kề phải có đúng 1 ô ở lớp đó.
        var result = new HashSet<Entity>();
        foreach (var cand in candidates)
        {
            // Thu thập tất cả ô của ứng viên tại faceLayerCoord
            var entLayerCells = new HashSet<Vector2Int>();
            foreach (var ec in cand.GetOccupiedPositions())
            {
                int ecDepth = (dir.x != 0) ? ec.x : ec.y;
                if (ecDepth == faceLayerCoord)
                    entLayerCells.Add(ec);
            }

            // Phải bằng đúng faceSet (SetEquals = không thiếu, không thừa)
            if (entLayerCells.SetEquals(faceSet))
            {
                result.Add(cand);
            }
            else
            {
                misalignedOut?.Add(cand); // báo lên ParseRules để track
            }
        }

        return result;
    }

    #region Obsolete — Giữ lại cho compatibility
    [System.Obsolete("Use MovementController.GetEntitiesAt instead")]
    private List<Entity> GetEntitiesAt(Vector2Int pos)
    {
        if (MovementController.Instance != null)
            return MovementController.Instance.GetEntitiesAt(pos);

        var found = new List<Entity>();
        foreach (var e in _entities)
            if (e != null && e.GetOccupiedPositions().Contains(pos))
                found.Add(e);
        return found;
    }
    #endregion

    // =========================================================================
    //  CLASSIFIERS — Phân loại từ (Open-Closed Principle)
    // =========================================================================

    /// <summary>
    /// True nếu entity là Danh Từ (Chủ Ngữ vật thể) —
    /// loaiTu là ChuNgu_Vat hoặc ChuNgu_Nguoi (ngoại trừ từ "NGƯỜI" đóng vai Role).
    /// </summary>
    private bool IsNounWord(Entity e)
    {
        // "NGƯỜI" đóng vai Role (NGƯỜI LÀ …), không phải Danh Từ vật thể
        if (e.loaiTu == TuLoai.ChuNgu_Nguoi && e.tuNguoi == TuNguoi.Nguoi) return false;
        return GetNounFromEntity(e) != ObjectName.Empty;
    }

    /// <summary>
    /// True nếu entity là Vai Trò (NGƯỜI / BẠN) — dùng trong câu NGƯỜI LÀ [DanhTừ].
    /// </summary>
    private bool IsRoleWord(Entity e)
    {
        return (e.loaiTu == TuLoai.ChuNgu_Nguoi && e.tuNguoi == TuNguoi.Nguoi) ||
               (e.loaiTu == TuLoai.ViNgu_LuatLe && e.tuViNgu == ViNgu.BAN);
    }

    private bool IsPlayerRoleWord(Entity e)
    {
        if (e == null)
            return false;

        return (e.loaiTu == TuLoai.ChuNgu_Nguoi && e.tuNguoi == TuNguoi.Nguoi)
            || (e.loaiTu == TuLoai.ViNgu_LuatLe && e.tuViNgu == ViNgu.BAN);
    }

    /// <summary>True nếu entity là Thuộc Tính sau câu LÀ — loaiTu = ViNgu_LuatLe.</summary>
    private bool IsPropertyWord(Entity e) => e.loaiTu == TuLoai.ViNgu_LuatLe;

    /// <summary>True nếu entity là Trạng Thái sau câu ĐANG — loaiTu = TrangThai.</summary>
    private bool IsStateWord(Entity e) => e.loaiTu == TuLoai.TrangThai;

    /// <summary>
    /// True nếu objectName THỰC CHẤT là "người" (không cần luật viết tay).
    /// Cách: thử parse ObjectName.ToString() sang TuNguoi enum.
    /// Ví dụ: ObjectName.Chi → "Chi" → TuNguoi.Chi → true.
    ///         ObjectName.Da  → "Da"  → không có trong TuNguoi → false.
    /// Lưu ý: loại TuNguoi.Nguoi và TuNguoi.None vì đó là role/placeholder, không phải tên vật thể.
    /// </summary>
    private bool IsInherentlyNguoi(ObjectName objectName)
    {
        if (objectName == ObjectName.Empty) return false;
        if (!System.Enum.TryParse<TuNguoi>(objectName.ToString(), out TuNguoi result)) return false;
        // Loại placeholder không phải nhân vật thực
        return result != TuNguoi.None && result != TuNguoi.Nguoi;
    }
}

