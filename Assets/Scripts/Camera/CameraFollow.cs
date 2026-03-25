using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// CameraFollow - Camera theo dõi nhân vật có thuộc tính BẠN (isYou)
/// - Tự động tìm entity có isYou = true và bám theo
/// - Dừng theo dõi nếu entity đó có isStop = true
/// Attach script này vào Main Camera
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [Header("Follow Settings")]
    [Tooltip("Thời gian để camera đuổi kịp mục tiêu (giây). Dùng SmoothDamp cho cảm giác siêu mượt. Ví dụ: 0.15")]
    public float smoothTime = 0.15f;

    [Tooltip("Offset Z của camera (nên để âm, ví dụ -10)")]
    public float cameraZ = -10f;

    [Tooltip("Offset XY thêm vào so với target (để căn giữa, giữ nguyên Vector2.zero)")]
    public Vector2 offset = Vector2.zero;

    // Vận tốc hiện tại của camera (cần thiết cho SmoothDamp)
    private Vector3 _velocity = Vector3.zero;

    [Header("Boundary Clamp (tuỳ chọn)")]
    [Tooltip("Bật để giới hạn camera trong vùng nhất định")]
    public bool useBoundary;
    public Vector2 minBounds = new Vector2(-10f, -10f);
    public Vector2 maxBounds = new Vector2(10f, 10f);

    [Header("Debug")]
    [Tooltip("Hiển thị thông tin theo dõi trong Inspector")]
    public bool debugMode;

    [Header("Performance")]
    [Tooltip("Khoảng thời gian camera quét lại target isYou (giây). Tăng giá trị để giảm tải khi scene có nhiều entity.")]
    [Range(0f, 0.5f)]
    public float retargetInterval = 0.1f;

    // Entity hiện tại đang theo dõi
    private Entity _currentTarget;
    private float _nextRetargetTime;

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

    void LateUpdate()
    {
        if (ShouldRefreshTarget())
        {
            UpdateTarget();
            _nextRetargetTime = Time.time + retargetInterval;
        }

        if (_currentTarget == null) return;

        // Dừng theo dõi nếu target có thuộc tính DỪNG (isStop)
        if (_currentTarget.isStop)
        {
            return;
        }

        // Tính vị trí mong muốn
        Vector3 targetPosition = new Vector3(
            _currentTarget.transform.position.x + offset.x,
            _currentTarget.transform.position.y + offset.y,
            cameraZ
        );

        // Lấy min max an toàn (phòng trường hợp cấu hình nhầm min lớn hơn max)
        float minX = useBoundary ? Mathf.Min(minBounds.x, maxBounds.x) : 0;
        float maxX = useBoundary ? Mathf.Max(minBounds.x, maxBounds.x) : 0;
        float minY = useBoundary ? Mathf.Min(minBounds.y, maxBounds.y) : 0;
        float maxY = useBoundary ? Mathf.Max(minBounds.y, maxBounds.y) : 0;

        // Clamp nếu bật boundary
        if (useBoundary)
        {
            targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
            targetPosition.y = Mathf.Clamp(targetPosition.y, minY, maxY);
        }

        // Di chuyển mượt tới target
        if (smoothTime <= 0f)
        {
            transform.position = targetPosition;
        }
        else
        {
            // SmoothDamp: mượt tự nhiên, không bị giật vì chạy trong LateUpdate (sau Coroutine Update của entity)
            transform.position = Vector3.SmoothDamp(
                transform.position,
                targetPosition,
                ref _velocity,
                smoothTime
            );
        }

        // Ép vị trí thực tế của camera luôn nằm trong bounds sau khi đã SmoothDamp hoặc khi bị Wrap văng ra ngoài
        if (useBoundary)
        {
            Vector3 finalPos = transform.position;
            finalPos.x = Mathf.Clamp(finalPos.x, minX, maxX);
            finalPos.y = Mathf.Clamp(finalPos.y, minY, maxY);
            transform.position = finalPos;
        }

    }

    private bool ShouldRefreshTarget()
    {
        if (_currentTarget == null) return true;
        if (!_currentTarget.isYou || _currentTarget.isText) return true;
        return Time.time >= _nextRetargetTime;
    }

    /// <summary>
    /// Tìm entity đầu tiên có isYou = true và không có isStop = true
    /// </summary>
    private void UpdateTarget()
    {
        if (GameManager.Instance == null) return;

        List<Entity> entities = GameManager.Instance.GetAllEntitiesRaw();

        Entity bestTarget = null;

        foreach (var entity in entities)
        {
            if (entity == null) continue;
            if (!entity.isYou) continue;
            if (entity.isText) continue; // Bỏ qua cục chữ

            // Ưu tiên entity KHÔNG có isStop
            if (!entity.isStop)
            {
                bestTarget = entity;
                break;
            }
            // Backup: entity có isYou dù có isStop (camera sẽ dừng tại vị trí đó)
            if (bestTarget == null)
                bestTarget = entity;
        }

        _currentTarget = bestTarget;
    }

    /// <summary>
    /// Gọi từ ngoài để cập nhật ngay target (sau ParseRules)
    /// </summary>
    public void RefreshTarget()
    {
        UpdateTarget();
        _nextRetargetTime = Time.time + retargetInterval;
    }
}

