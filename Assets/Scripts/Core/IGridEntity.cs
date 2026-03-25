using UnityEngine;

/// <summary>
/// Interface cho tất cả các entity trên grid
/// </summary>
public interface IGridEntity
{
    Vector2Int GridPosition { get; }
    void SetGridPosition(Vector2Int newPosition);
    void SnapToGrid();
    bool CanBePushed { get; }
    bool IsSolid { get; }
}
