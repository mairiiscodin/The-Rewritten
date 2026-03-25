using UnityEngine;

[CreateAssetMenu(fileName = "GridConfig", menuName = "Game/Grid Config")]
public class GridConfig : ScriptableObject
{
    [Header("Kích thước Lưới")]
    [Tooltip("Kích thước mỗi ô vuông trong Unity units")]
    public float cellSize = 1f;
    
    [Tooltip("Số ô theo chiều ngang (X)")]
    public int gridWidth = 20;
    
    [Tooltip("Số ô theo chiều dọc (Y)")]
    public int gridHeight = 15;
    
    [Tooltip("Vị trí gốc (0,0) của lưới. Để tự động căn giữa (0,0), bật 'autoCenter' bên dưới")]
    public Vector2 gridOrigin = Vector2.zero;
    
    [Tooltip("Tự động căn giữa lưới tại vị trí (0,0) của thế giới")]
    public bool autoCenter = true;
    
    [Header("Hiển thị Lưới")]
    [Tooltip("Màu của đường lưới")]
    public Color gridColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
    
    [Tooltip("Màu của đường lưới khi được chọn/highlight")]
    public Color gridHighlightColor = new Color(1f, 1f, 0f, 0.5f);
    
    [Tooltip("Độ dày của đường lưới")]
    public float gridLineWidth = 0.02f;
    
    [Tooltip("Có hiển thị số thứ tự ô không")]
    public bool showGridCoordinates = true;
    
    /// <summary>
    /// Lấy gốc thực tế của lưới (có tính autoCenter)
    /// </summary>
    public Vector2 GetEffectiveOrigin()
    {
        if (autoCenter)
        {
            return new Vector2(
                -(gridWidth * cellSize) / 2f,
                -(gridHeight * cellSize) / 2f
            );
        }
        return gridOrigin;
    }
    
    /// <summary>
    /// Chuyển từ vị trí thế giới sang vị trí lưới (grid coordinates)
    /// FIX: Đã sửa lỗi offset - bây giờ grid position (0,0) sẽ map đúng với origin
    /// </summary>
    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        Vector2 origin = GetEffectiveOrigin();
        
        // Tính toán vị trí tương đối so với origin
        float relativeX = worldPos.x - origin.x;
        float relativeY = worldPos.y - origin.y;
        
        // Chuyển đổi sang grid coordinates
        // Không cần trừ cellSize/2 vì GridToWorld cũng không cộng nữa
        int gridX = Mathf.FloorToInt(relativeX / cellSize);
        int gridY = Mathf.FloorToInt(relativeY / cellSize);
        
        return new Vector2Int(gridX, gridY);
    }
    
    /// <summary>
    /// Chuyển từ vị trí lưới sang vị trí thế giới (center of cell)
    /// FIX: Đã sửa lỗi offset - bây giờ grid position (0,0) sẽ map đúng với origin
    /// </summary>
    public Vector3 GridToWorld(Vector2Int gridPos)
    {
        Vector2 origin = GetEffectiveOrigin();
        
        // Tính vị trí world - góc dưới-trái của cell
        // Sau đó cộng thêm cellSize/2 để ra center
        return new Vector3(
            origin.x + gridPos.x * cellSize + cellSize / 2f,
            origin.y + gridPos.y * cellSize + cellSize / 2f,
            0f
        );
    }
    
    /// <summary>
    /// Snap vị trí thế giới vào gần nhất trên lưới
    /// </summary>
    public Vector3 SnapToGrid(Vector3 worldPos)
    {
        return GridToWorld(WorldToGrid(worldPos));
    }
    
    /// <summary>
    /// Kiểm tra vị trí lưới có nằm trong phạm vi lưới không
    /// </summary>
    public bool IsValidGridPosition(Vector2Int gridPos)
    {
        return gridPos.x >= 0 && gridPos.x < gridWidth &&
               gridPos.y >= 0 && gridPos.y < gridHeight;
    }
    
    /// <summary>
    /// Lấy vị trí giới hạn của lưới (min và max)
    /// </summary>
    public Bounds GetGridBounds()
    {
        Vector2 origin = GetEffectiveOrigin();
        Vector3 center = new Vector3(
            origin.x + (gridWidth * cellSize) / 2f,
            origin.y + (gridHeight * cellSize) / 2f,
            0f
        );
        Vector3 size = new Vector3(gridWidth * cellSize, gridHeight * cellSize, 0.1f);
        return new Bounds(center, size);
    }
    
    /// <summary>
    /// Debug: In ra thông tin chuyển đổi
    /// </summary>
    public void LogConversion(Vector3 worldPos, Vector2Int gridPos)
    {
        Vector3 backToWorld = GridToWorld(gridPos);
    }
}
