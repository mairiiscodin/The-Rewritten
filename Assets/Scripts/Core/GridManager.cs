using UnityEngine;

/// <summary>
/// GridManager - Quản lý hệ thống lưới và hiển thị trong Scene
/// Đã refactor: Fix lỗi offset, thêm validation và entity tracking
/// </summary>
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }
    
    [Header("Cấu hình Lưới")]
    [Tooltip("Kéo GridConfig từ Project vào đây")]
    public GridConfig config;
    
    [Header("Hiển thị trong Editor")]
    [Tooltip("Luôn hiển thị lưới trong Scene view")]
    public bool alwaysShowGrid = true;
    
    [Tooltip("Chỉ hiển thị lưới khi GameObject được chọn")]
    public bool showOnlyWhenSelected = false;
    
    [Tooltip("Hiển thị số tọa độ tại mỗi ô")]
    public bool showCoordinates = true;

    [Tooltip("Bỏ qua bớt nhãn tọa độ để giảm lag (1 = hiện mọi ô)")]
    [Min(1)]
    public int coordinateLabelStep = 1;

    [Tooltip("Giới hạn tổng số nhãn tọa độ được vẽ")]
    [Min(0)]
    public int maxCoordinateLabels = 400;
    
    [Tooltip("Highlight ô đang được chọn trong Scene")]
    public bool highlightSelectedCell = true;
    
    [Header("Debug")]
    [Tooltip("Log debug info")]
    public bool debugLogs = false;

#if UNITY_EDITOR
    private GUIStyle _coordinateLabelStyle;
#endif
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        
        // Tạo default config nếu chưa có
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<GridConfig>();
        }
    }
    
    /// <summary>
    /// Chuyển từ world position sang grid position
    /// </summary>
    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        return config.WorldToGrid(worldPos);
    }
    
    /// <summary>
    /// Chuyển từ grid position sang world position (center of cell)
    /// </summary>
    public Vector3 GridToWorld(Vector2Int gridPos)
    {
        return config.GridToWorld(gridPos);
    }
    
    /// <summary>
    /// Snap object vào vị trí lưới gần nhất
    /// </summary>
    public Vector3 SnapToGrid(Vector3 worldPos)
    {
        return config.SnapToGrid(worldPos);
    }
    
    /// <summary>
    /// Kiểm tra vị trí có hợp lệ trong lưới không
    /// </summary>
    public bool IsValidPosition(Vector2Int gridPos)
    {
        return config.IsValidGridPosition(gridPos);
    }
    
    /// <summary>
    /// Lấy kích thước mỗi ô
    /// </summary>
    public float GetCellSize()
    {
        return config != null ? config.cellSize : 1f;
    }
    
    /// <summary>
    /// Kiểm tra xem vị trí có nằm trong bounds của grid không
    /// </summary>
    public bool IsWithinBounds(Vector2Int gridPos)
    {
        return config.IsValidGridPosition(gridPos);
    }
    
    /// <summary>
    /// Lấy vị trí giới hạn của lưới (min và max)
    /// </summary>
    public Bounds GetGridBounds()
    {
        return config.GetGridBounds();
    }
    
    /// <summary>
    /// Lấy tất cả các vị trí hợp lệ trong grid
    /// </summary>
    public Vector2Int GetGridDimensions()
    {
        return new Vector2Int(config.gridWidth, config.gridHeight);
    }
    
    #region Gizmos - Hiển thị trong Scene view
    
    private void OnDrawGizmos()
    {
        if (!alwaysShowGrid || config == null) return;
        DrawGrid();
    }
    
    private void OnDrawGizmosSelected()
    {
        if (showOnlyWhenSelected && config != null)
        {
            DrawGrid();
        }
    }
    
    private void DrawGrid()
    {
        float cellSize = config.cellSize;
        int width = config.gridWidth;
        int height = config.gridHeight;
        Vector2 origin = config.GetEffectiveOrigin();
        Color gridColor = config.gridColor;
        
        Gizmos.color = gridColor;
        
        // Vẽ đường dọc
        for (int x = 0; x <= width; x++)
        {
            Vector3 start = new Vector3(origin.x + x * cellSize, origin.y, 0f);
            Vector3 end = new Vector3(origin.x + x * cellSize, origin.y + height * cellSize, 0f);
            Gizmos.DrawLine(start, end);
        }
        
        // Vẽ đường ngang
        for (int y = 0; y <= height; y++)
        {
            Vector3 start = new Vector3(origin.x, origin.y + y * cellSize, 0f);
            Vector3 end = new Vector3(origin.x + width * cellSize, origin.y + y * cellSize, 0f);
            Gizmos.DrawLine(start, end);
        }
        
        // Vẽ viền ngoài (đậm hơn)
        Gizmos.color = new Color(gridColor.r, gridColor.g, gridColor.b, gridColor.a * 2f);
        Vector3 bottomLeft = new Vector3(origin.x, origin.y, 0f);
        Vector3 bottomRight = new Vector3(origin.x + width * cellSize, origin.y, 0f);
        Vector3 topLeft = new Vector3(origin.x, origin.y + height * cellSize, 0f);
        Vector3 topRight = new Vector3(origin.x + width * cellSize, origin.y + height * cellSize, 0f);
        
        Gizmos.DrawLine(bottomLeft, bottomRight);
        Gizmos.DrawLine(bottomRight, topRight);
        Gizmos.DrawLine(topRight, topLeft);
        Gizmos.DrawLine(topLeft, bottomLeft);
        
        // Vẽ tọa độ số
        if (showCoordinates && config.showGridCoordinates)
        {
            DrawGridCoordinates();
        }
    }
    
    private void DrawGridCoordinates()
    {
        #if UNITY_EDITOR
        int step = Mathf.Max(1, coordinateLabelStep);
        int width = config.gridWidth;
        int height = config.gridHeight;

        int labelsX = (width + step - 1) / step;
        int labelsY = (height + step - 1) / step;
        int totalLabels = labelsX * labelsY;

        if (maxCoordinateLabels > 0 && totalLabels > maxCoordinateLabels)
        {
            if (debugLogs)
            {
                Debug.Log($"[GridManager] Skip coordinate labels ({totalLabels}) > maxCoordinateLabels ({maxCoordinateLabels}).");
            }
            return;
        }

        if (_coordinateLabelStyle == null)
        {
            _coordinateLabelStyle = new GUIStyle
            {
                normal = { textColor = Color.white },
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter
            };
        }

        for (int x = 0; x < width; x += step)
        {
            for (int y = 0; y < height; y += step)
            {
                Vector3 worldPos = GridToWorld(new Vector2Int(x, y));
                UnityEditor.Handles.Label(worldPos, $"{x},{y}", _coordinateLabelStyle);
            }
        }
        #endif
    }
    
    #endregion
}
