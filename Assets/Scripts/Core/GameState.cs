using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// GameState - Lưu trữ trạng thái game tại một thời điểm để có thể Undo
/// </summary>
[System.Serializable]
public class GameState
{
    [System.Serializable]
    public class EntityState
    {
        public string entityId;  // Unique ID của entity
        public Vector2Int gridPosition;
        public bool isYou;
        public bool isNguoi;
        public bool isPush;
        public bool isStop;
        public bool isWin;
        
        public EntityState(Entity entity)
        {
            entityId = entity.GetInstanceID().ToString();
            gridPosition = entity.GridPosition;
            isYou = entity.isYou;
            isNguoi = entity.isNguoi;
            isPush = entity.isPush;
            isStop = entity.isStop;
            isWin = entity.isWin;
        }
        
        public void ApplyTo(Entity entity)
        {
            entity.SetGridPosition(gridPosition);
            entity.isYou = isYou;
            entity.isNguoi = isNguoi;
            entity.isPush = isPush;
            entity.isStop = isStop;
            entity.isWin = isWin;
        }
    }
    
    public List<EntityState> entityStates = new List<EntityState>();
    public int moveCount;  // Số bước đã đi
    
    /// <summary>
    /// Tạo snapshot của game hiện tại
    /// </summary>
    public static GameState CreateSnapshot(List<Entity> entities, int currentMoveCount)
    {
        GameState state = new GameState();
        state.moveCount = currentMoveCount;
        
        foreach (var entity in entities)
        {
            if (entity != null)
            {
                state.entityStates.Add(new EntityState(entity));
            }
        }
        
        return state;
    }
    
    /// <summary>
    /// Khôi phục state này vào game
    /// </summary>
    public void Restore(Dictionary<string, Entity> entityMap)
    {
        foreach (var entityState in entityStates)
        {
            if (entityMap.TryGetValue(entityState.entityId, out Entity entity))
            {
                entityState.ApplyTo(entity);
            }
        }
    }
}

