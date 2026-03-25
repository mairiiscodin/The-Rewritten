using UnityEngine;
using UnityEngine.EventSystems;

public class MiniGameUIDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("Vùng giới hạn kéo. Để trống = không giới hạn.")]
    public RectTransform moveBounds;

    [Tooltip("Đưa object lên trên cùng khi bắt đầu kéo.")]
    public bool bringToFrontOnDrag = true;

    private RectTransform _rectTransform;
    private RectTransform _parentRect;
    private Vector2 _dragOffset;
    private bool _isDragging;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _parentRect = transform.parent as RectTransform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_rectTransform == null)
            _rectTransform = GetComponent<RectTransform>();

        if (_parentRect == null)
            _parentRect = transform.parent as RectTransform;

        if (_rectTransform == null || _parentRect == null)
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

        Vector2 targetPos = localPoint + _dragOffset;
        _rectTransform.anchoredPosition = ClampToBounds(targetPos);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        _isDragging = false;
    }

    private void OnDisable()
    {
        _isDragging = false;
    }

    private Vector2 ClampToBounds(Vector2 anchoredTarget)
    {
        if (moveBounds == null || _rectTransform == null || _parentRect == null)
            return anchoredTarget;

        Vector3[] worldCorners = new Vector3[4];
        moveBounds.GetWorldCorners(worldCorners);

        Vector2 boundsMin = _parentRect.InverseTransformPoint(worldCorners[0]);
        Vector2 boundsMax = _parentRect.InverseTransformPoint(worldCorners[2]);

        Rect itemRect = _rectTransform.rect;
        float leftPadding = itemRect.width * _rectTransform.pivot.x;
        float rightPadding = itemRect.width * (1f - _rectTransform.pivot.x);
        float bottomPadding = itemRect.height * _rectTransform.pivot.y;
        float topPadding = itemRect.height * (1f - _rectTransform.pivot.y);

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
