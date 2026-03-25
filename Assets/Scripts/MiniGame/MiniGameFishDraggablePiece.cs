using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Kéo thả một mảnh hình trong phạm vi chỉ định.
/// Báo trạng thái kéo cho MiniGameFish để ẩn/hiện ô điền từ.
/// </summary>
public class MiniGameFishDraggablePiece : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Drag Settings")]
    [Tooltip("Vùng giới hạn kéo thả")]
    public RectTransform moveBounds;

    [Tooltip("Kéo mảnh lên trên cùng khi bắt đầu drag")]
    public bool bringToFrontOnDrag = true;

    private RectTransform _rectTransform;
    private RectTransform _parentRect;
    private MiniGameFish _owner;
    private Vector2 _dragOffset;
    private Vector2 _startAnchoredPosition;
    private bool _isDragging;

    public void SetOwner(MiniGameFish owner)
    {
        _owner = owner;
    }

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _parentRect = transform.parent as RectTransform;

        if (_rectTransform != null)
            _startAnchoredPosition = _rectTransform.anchoredPosition;

        if (_owner == null)
            _owner = GetComponentInParent<MiniGameFish>(true);
    }

    public void ResetToStartPosition()
    {
        if (_rectTransform == null)
            _rectTransform = GetComponent<RectTransform>();

        if (_rectTransform != null)
            _rectTransform.anchoredPosition = _startAnchoredPosition;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_owner == null)
            _owner = GetComponentInParent<MiniGameFish>(true);

        if (_rectTransform == null)
            return;

        if (_parentRect == null)
            _parentRect = transform.parent as RectTransform;

        if (_parentRect == null)
            return;

        if (bringToFrontOnDrag)
            _rectTransform.SetAsLastSibling();

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parentRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
        {
            _dragOffset = _rectTransform.anchoredPosition - localPoint;
        }
        else
        {
            _dragOffset = Vector2.zero;
        }

        _isDragging = true;
        _owner?.NotifyPieceDragState(true);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging || _rectTransform == null || _parentRect == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parentRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
        {
            return;
        }

        Vector2 targetAnchoredPos = localPoint + _dragOffset;
        _rectTransform.anchoredPosition = ClampToBounds(targetAnchoredPos);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        EndDrag();
    }

    private void OnDisable()
    {
        EndDrag();
    }

    private void EndDrag()
    {
        if (!_isDragging)
            return;

        _isDragging = false;
        _owner?.NotifyPieceDragState(false);
    }

    private Vector2 ClampToBounds(Vector2 anchoredTarget)
    {
        if (moveBounds == null || _rectTransform == null || _parentRect == null)
            return anchoredTarget;

        Vector3[] worldCorners = new Vector3[4];
        moveBounds.GetWorldCorners(worldCorners);

        Vector2 boundsMin = _parentRect.InverseTransformPoint(worldCorners[0]);
        Vector2 boundsMax = _parentRect.InverseTransformPoint(worldCorners[2]);

        Rect pieceRect = _rectTransform.rect;
        float leftPadding = pieceRect.width * _rectTransform.pivot.x;
        float rightPadding = pieceRect.width * (1f - _rectTransform.pivot.x);
        float bottomPadding = pieceRect.height * _rectTransform.pivot.y;
        float topPadding = pieceRect.height * (1f - _rectTransform.pivot.y);

        float minX = boundsMin.x + leftPadding;
        float maxX = boundsMax.x - rightPadding;
        float minY = boundsMin.y + bottomPadding;
        float maxY = boundsMax.y - topPadding;

        if (minX > maxX)
        {
            float centerX = (boundsMin.x + boundsMax.x) * 0.5f;
            minX = centerX;
            maxX = centerX;
        }

        if (minY > maxY)
        {
            float centerY = (boundsMin.y + boundsMax.y) * 0.5f;
            minY = centerY;
            maxY = centerY;
        }

        anchoredTarget.x = Mathf.Clamp(anchoredTarget.x, minX, maxX);
        anchoredTarget.y = Mathf.Clamp(anchoredTarget.y, minY, maxY);
        return anchoredTarget;
    }
}
