using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// UndoManager - Quản lý lịch sử di chuyển để có thể Undo (Ctrl+Z)
/// </summary>
public class UndoManager : MonoBehaviour
{
    public static UndoManager Instance { get; private set; }
    
    [Header("Undo Settings")]
    [Tooltip("Số bước tối đa có thể undo (0 = không giới hạn)")]
    [Min(0)]
    public int maxUndoSteps = 100;
    
    [Tooltip("Hiển thị debug info")]
    public bool showDebugInfo = false;
    
    // Danh sách lịch sử undo: phần tử cuối là bước mới nhất
    private readonly List<GameState> _undoHistory = new List<GameState>();
    
    // Map entity ID -> Entity để restore nhanh
    private Dictionary<string, Entity> _entityMap = new Dictionary<string, Entity>();
    
    // Số bước đã đi
    private int _moveCount = 0;
    
    public int MoveCount => _moveCount;
    public int UndoStackSize => _undoHistory.Count;
    public bool CanUndo => _undoHistory.Count > 0;
    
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
    /// Rebuild entity map
    /// </summary>
    public void RebuildEntityMap(List<Entity> entities)
    {
        _entityMap.Clear();
        
        foreach (var entity in entities)
        {
            if (entity != null)
            {
                string id = entity.GetInstanceID().ToString();
                _entityMap[id] = entity;
            }
        }
        
        if (showDebugInfo)
        {
        }
    }
    
    /// <summary>
    /// Lưu state hiện tại trước khi di chuyển
    /// </summary>
    public void SaveState(List<Entity> entities)
    {
        GameState snapshot = GameState.CreateSnapshot(entities, _moveCount);
        SaveSnapshot(snapshot);
    }

    /// <summary>
    /// Lưu snapshot đã tạo sẵn vào undo stack.
    /// Chỉ nên gọi khi chắc chắn vừa có một lượt di chuyển hợp lệ.
    /// </summary>
    public void SaveSnapshot(GameState snapshot)
    {
        if (snapshot == null)
            return;

        // Thêm bước mới nhất vào cuối danh sách
        _undoHistory.Add(snapshot);

        // Giới hạn số bước undo: chỉ giữ maxUndoSteps bước gần nhất
        if (maxUndoSteps > 0 && _undoHistory.Count > maxUndoSteps)
        {
            int overflow = _undoHistory.Count - maxUndoSteps;
            _undoHistory.RemoveRange(0, overflow);
        }

        _moveCount++;

        if (showDebugInfo)
        {
        }
    }
    
    /// <summary>
    /// Undo - Quay lại bước trước
    /// </summary>
    public bool Undo()
    {
        if (_undoHistory.Count == 0)
        {
            return false;
        }
        
        // Lấy state mới nhất rồi xóa khỏi lịch sử
        int lastIndex = _undoHistory.Count - 1;
        GameState previousState = _undoHistory[lastIndex];
        _undoHistory.RemoveAt(lastIndex);
        
        // Restore state
        previousState.Restore(_entityMap);
        
        _moveCount = previousState.moveCount;
        
        if (showDebugInfo)
        {
        }
        
        return true;
    }
    
    /// <summary>
    /// Clear toàn bộ undo history
    /// </summary>
    public void ClearHistory()
    {
        _undoHistory.Clear();
        _moveCount = 0;
        
        if (showDebugInfo)
        {
        }
    }
    
    /// <summary>
    /// Reset move count (dùng khi restart level)
    /// </summary>
    public void ResetMoveCount()
    {
        _moveCount = 0;
    }
    
    void OnGUI()
    {
        if (!showDebugInfo) return;
        
        // Hiển thị info ở góc trên bên phải
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 16;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.UpperRight;
        
        string info = $"Moves: {_moveCount}\nUndo Stack: {_undoHistory.Count}/{(maxUndoSteps > 0 ? maxUndoSteps.ToString() : "∞")}";
        GUI.Label(new Rect(Screen.width - 200, 10, 190, 50), info, style);
    }
}

