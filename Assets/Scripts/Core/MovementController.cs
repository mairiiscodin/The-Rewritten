using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// MovementController - Quản lý logic di chuyển và đẩy entities
/// Tách biệt khỏi GameManager để dễ maintain và test
/// </summary>
public class MovementController : MonoBehaviour
{
    public static MovementController Instance { get; private set; }
    
    [Header("Movement Settings")]
    [Tooltip("Thời gian di chuyển mượt - dùng cho animation chạy")]
    public float moveDuration = 0.2f;
    
    // Cache entities tại mỗi vị trí grid để tối ưu performance
    private Dictionary<Vector2Int, List<Entity>> _gridCache = new Dictionary<Vector2Int, List<Entity>>();
    private static readonly List<Entity> _emptyEntities = new List<Entity>(0);
    private bool _cacheDirty = true;
    
    // Track coroutines đang chạy để có thể cancel khi cần
    private Dictionary<Entity, Coroutine> _activeMoves = new Dictionary<Entity, Coroutine>();
    
    // Lưu target world position của move đang chạy để snap về đó khi bị interrupt
    private Dictionary<Entity, Vector3> _pendingTargetWorld = new Dictionary<Entity, Vector3>();

    // Pool tạm để giảm cấp phát HashSet khi tính push chain
    private readonly Stack<HashSet<Vector2Int>> _cellSetPool = new Stack<HashSet<Vector2Int>>();
    private readonly Stack<HashSet<Entity>> _entitySetPool = new Stack<HashSet<Entity>>();
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// Invalidate cache để rebuild ở lần truy cập tiếp theo
    /// </summary>
    public void InvalidateCache()
    {
        _cacheDirty = true;
    }
    
    /// <summary>
    /// Build lại cache entities theo vị trí grid
    /// </summary>
    private void RebuildCache()
    {
        _gridCache.Clear();
        
        if (GameManager.Instance == null) return;
        
        var entities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var entity in entities)
        {
            if (entity == null) continue;
            
            // Một entity có thể chiếm nhiều ô, ta add entity vào danh sách của TẤT CẢ các ô nó chiếm
            foreach (var pos in entity.GetOccupiedPositions())
            {
                if (!_gridCache.TryGetValue(pos, out var listAtPos))
                {
                    listAtPos = new List<Entity>();
                    _gridCache[pos] = listAtPos;
                }
                listAtPos.Add(entity);
            }
        }
        
        _cacheDirty = false;
    }
    
    /// <summary>
    /// Lấy danh sách entities tại vị trí grid
    /// </summary>
    public List<Entity> GetEntitiesAt(Vector2Int gridPos)
    {
        if (_cacheDirty)
        {
            RebuildCache();
        }
        
        if (_gridCache.TryGetValue(gridPos, out List<Entity> entities))
        {
            return new List<Entity>(entities);
        }
        
        return new List<Entity>();
    }

    /// <summary>
    /// Lấy danh sách entity tại ô grid mà không tạo List mới.
    /// </summary>
    public bool TryGetEntitiesAt(Vector2Int gridPos, out List<Entity> entities)
    {
        if (_cacheDirty)
        {
            RebuildCache();
        }

        if (_gridCache.TryGetValue(gridPos, out entities))
        {
            return true;
        }

        entities = _emptyEntities;
        return false;
    }
    
    /// <summary>
    /// Di chuyển tất cả entities có isYou theo hướng
    /// </summary>
    public bool TryMovePlayers(Vector2Int direction)
    {
        if (GameManager.Instance == null) return false;
        
        var players = GetPlayerEntities();
        if (players.Count == 0)
        {
            return false;
        }
        
        bool anyoneMoved = false;
        bool pushedAnyBlock = false;
        // Dùng HashSet để theo dõi xem entity nào đã được đẩy rồi (trong trường hợp nhiều player đẩy nhau hoặc thành chuỗi)
        HashSet<Entity> movedThisTurn = new HashSet<Entity>();
        
        // Thi hành di chuyển cho từng player
        foreach (var player in players)
        {
            if (movedThisTurn.Contains(player)) continue;
            
            HashSet<Entity> groupToMove = new HashSet<Entity>();
            
            // Xây dựng nhóm tất cả entity cần di chuyển. Nếu trả về true tức là KHÔNG bị kẹt
            if (CalculatePushGroup(player, direction, groupToMove))
            {
                ExecutePushGroup(groupToMove, direction, setPusherCamera: player);
                anyoneMoved = true;

                if (ContainsPushedBlock(groupToMove))
                    pushedAnyBlock = true;
                
                foreach (var e in groupToMove)
                {
                    movedThisTurn.Add(e);
                }
            }
        }
        
        // Invalidate cache sau khi di chuyển
        if (anyoneMoved)
        {
            InvalidateCache();

            if (pushedAnyBlock)
                AudioSignals.EmitPlayerPushRequested();
            else
                AudioSignals.EmitPlayerMoveRequested();
        }
        
        return anyoneMoved;
    }

    private static bool ContainsPushedBlock(HashSet<Entity> groupToMove)
    {
        foreach (var entity in groupToMove)
        {
            if (entity != null && !entity.isYou)
                return true;
        }

        return false;
    }
    
    /// <summary>
    /// Lấy danh sách entities có isYou
    /// </summary>
    private List<Entity> GetPlayerEntities()
    {
        List<Entity> players = new List<Entity>();
        
        if (GameManager.Instance == null) return players;
        
        var entities = GameManager.Instance.GetAllEntitiesRaw();
        foreach (var entity in entities)
        {
            if (entity != null && entity.isYou)
            {
                players.Add(entity);
            }
        }
        
        return players;
    }
    
    /// <summary>
    /// Trả về chuỗi các entities có thể đẩy (theo tính kế thừa Sokoban).
    /// Hỗ trợ vật thể nhiều ô (multi-cell/rộng 2 ô)
    /// </summary>
    private bool CalculatePushGroup(Entity current, Vector2Int direction, HashSet<Entity> groupToMove)
    {
        if (current == null) return false;
        if (groupToMove.Contains(current)) return true; // Đã kiểm tra -> an toàn
        
        groupToMove.Add(current);
        
        Vector2Int targetPos = current.GridPosition + direction;

        var gridManager = GridManager.Instance;
        
        // Chặn khi ra biên grid — không wrap nữa
        if (gridManager != null)
        {
            for (int x = 0; x < current.gridWidth; x++)
            {
                for (int y = 0; y < current.gridHeight; y++)
                {
                    Vector2Int pos = targetPos + new Vector2Int(x, y);
                    if (!gridManager.IsValidPosition(pos))
                        return false; // Entity sẽ vượt khỏi biên → chặn toàn bộ nhóm
                }
            }
        }

        var currentTargetCells = RentCellSet();
        var blockers = RentEntitySet();

        try
        {
            // Tính trước tập ô current sẽ chiếm (dùng để kiểm tra layered stop)
            for (int x = 0; x < current.gridWidth; x++)
            {
                for (int y = 0; y < current.gridHeight; y++)
                {
                    currentTargetCells.Add(targetPos + new Vector2Int(x, y));
                }
            }

            // Kiểm tra tất cả các entity ở các vị trí mà 'current' sẽ chiếm giữ
            foreach (var pos in currentTargetCells)
            {
                if (!TryGetEntitiesAt(pos, out var entsAtPos))
                    continue;

                foreach (var block in entsAtPos)
                {
                    if (block != null && block != current)
                        blockers.Add(block);
                }
            }

            foreach (var block in blockers)
            {
                if (groupToMove.Contains(block)) continue;

                if (block.CanBePushed)
                {
                    // Nếu bị kẹt ở block tiếp theo -> cả dãy bị kẹt
                    if (!CalculatePushGroup(block, direction, groupToMove)) return false;
                }
                else if (block.IsSolid)
                {
                    if (IsBlockedBy(block, currentTargetCells, direction))
                        return false;
                    // LayeredStop không chặn tại ô này → bỏ qua, cho phép đi vào
                }
            }

            return true;
        }
        finally
        {
            ReturnCellSet(currentTargetCells);
            ReturnEntitySet(blockers);
        }
    }

    /// <summary>
    /// Kiểm tra được 'block' có thực sự chặn 'current' không, có xét Layered Stop.
    ///
    /// Entity thường (isLayeredStop=false): luôn chặn khi IsSolid.
    /// Entity layered (isLayeredStop=true): chỉ chặn khi ô target của current trùng
    ///   với solid cells của block theo hướng tiếp cận.
    /// </summary>
    private bool IsBlockedBy(Entity block, HashSet<Vector2Int> currentTargetCells, Vector2Int direction)
    {
        if (!block.isLayeredStop)
            return true; // Chặn bình thường

        // LayeredStop: lấy ô biên của block theo hướng tiếp cận
        var solidCells = RentCellSet();
        block.GetSolidCellsNonAlloc(direction, solidCells);

        try
        {
            // Chỉ chặn nếu current định đi vào ô nào đang là solid
            foreach (var sc in solidCells)
                if (currentTargetCells.Contains(sc)) return true;

            return false; // Không có ô solid nào bị chồng → player đi qua được
        }
        finally
        {
            ReturnCellSet(solidCells);
        }
    }

    private HashSet<Vector2Int> RentCellSet()
    {
        if (_cellSetPool.Count > 0)
            return _cellSetPool.Pop();

        return new HashSet<Vector2Int>();
    }

    private void ReturnCellSet(HashSet<Vector2Int> set)
    {
        if (set == null) return;
        set.Clear();
        _cellSetPool.Push(set);
    }

    private HashSet<Entity> RentEntitySet()
    {
        if (_entitySetPool.Count > 0)
            return _entitySetPool.Pop();

        return new HashSet<Entity>();
    }

    private void ReturnEntitySet(HashSet<Entity> set)
    {
        if (set == null) return;
        set.Clear();
        _entitySetPool.Push(set);
    }

    /// <summary>
    /// Thực thi lệnh Push lên toàn bộ group và bắt đầu Coroutine di chuyển mượt
    /// </summary>
    private void ExecutePushGroup(HashSet<Entity> groupToMove, Vector2Int direction, Entity setPusherCamera = null)
    {
        foreach (var entity in groupToMove)
        {
            Vector2Int targetPos = entity.GridPosition + direction;
            
            // Set vị trí logic
            entity.SetGridPosition(targetPos);
            
            // Ngắt animation trước đó — snap về đích cũ để tránh giật
            if (_activeMoves.ContainsKey(entity) && _activeMoves[entity] != null)
            {
                StopCoroutine(_activeMoves[entity]);
                if (_pendingTargetWorld.TryGetValue(entity, out Vector3 prevTarget))
                    entity.transform.position = prevTarget;
                _activeMoves.Remove(entity);
                _pendingTargetWorld.Remove(entity);
            }

            _activeMoves[entity] = StartCoroutine(SmoothMove(entity, targetPos, direction));
        }
    }
    
    // Giữ API TryPushEntity cũ nếu có các script khác đang gọi
    public bool TryPushEntity(Entity pusher, Vector2Int direction)
    {
        HashSet<Entity> groupToMove = new HashSet<Entity>();
        if (CalculatePushGroup(pusher, direction, groupToMove))
        {
            ExecutePushGroup(groupToMove, direction, pusher);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Hủy chuyển động mượt đang chạy của 1 entity (nếu có)
    /// và đồng bộ transform về đúng GridPosition hiện tại.
    /// Dùng cho các cơ chế teleport/respawn để tránh bị coroutine cũ kéo ngược vị trí.
    /// </summary>
    public void CancelActiveMove(Entity entity)
    {
        if (entity == null) return;

        if (_activeMoves.TryGetValue(entity, out Coroutine moveRoutine) && moveRoutine != null)
        {
            StopCoroutine(moveRoutine);
        }

        _activeMoves.Remove(entity);
        _pendingTargetWorld.Remove(entity);

        if (GridManager.Instance != null)
            entity.transform.position = GridManager.Instance.GridToWorld(entity.GridPosition) + entity.GetCenterOffset();
        else
            entity.transform.position = new Vector3(entity.GridPosition.x, entity.GridPosition.y, 0f) + entity.GetCenterOffset();

        entity.SetMovingAnimation(false);
    }

    
    /// <summary>
     /// Di chuyển mượt entity với animation
     /// </summary>
    private System.Collections.IEnumerator SmoothMove(Entity entity, Vector2Int targetPos, Vector2Int direction)
    {
        if (entity == null) yield break;

        // Bắt đầu animation và dust effect
        entity.SetMovingAnimation(true, direction);

        Vector3 startWorldPos = entity.transform.position;
        Vector3 targetWorldPos = GridManager.Instance != null
            ? GridManager.Instance.GridToWorld(targetPos) + entity.GetCenterOffset()
            : new Vector3(targetPos.x, targetPos.y, 0f) + entity.GetCenterOffset();

        // Lưu target để khi bị interrupt có thể snap về đúng vị trí
        _pendingTargetWorld[entity] = targetWorldPos;

        float elapsed = 0f;

        // Di chuyển mượt trong thời gian moveDuration
        while (elapsed < moveDuration)
        {
            if (entity == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            // Sử dụng SmoothStep để tạo gia tốc (easing in-out), nhân vật đi sẽ cảm giác có đà, mượt hơn nhiều so với linear t
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            entity.transform.position = Vector3.Lerp(startWorldPos, targetWorldPos, smoothT);
            // yield return null (end of Update) thay vì WaitForEndOfFrame
            // → entity và camera đều được cập nhật trong cùng frame, không bị lệch pha → không giật
            yield return null;
        }

        // Đảm bảo vị trí cuối cùng chính xác
        if (entity != null)
        {
            entity.transform.position = targetWorldPos;

            // Dừng animation
            entity.SetMovingAnimation(false);

            // Cleanup
            if (_activeMoves.ContainsKey(entity))
                _activeMoves.Remove(entity);
            if (_pendingTargetWorld.ContainsKey(entity))
                _pendingTargetWorld.Remove(entity);
        }
    }
}
