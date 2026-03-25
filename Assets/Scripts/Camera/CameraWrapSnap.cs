using UnityEngine;

/// <summary>
/// CameraWrapSnap - Script riêng xử lý camera khi nhân vật wrap qua biên lưới.
///
/// VẤN ĐỀ: Khi player wrap (ví dụ từ trái → phải), CameraFollow sẽ lerp
/// liên tục từ vị trí cũ sang vị trí mới → camera "quét" cả màn hình rất xấu.
///
/// GIẢI PHÁP: Script này lắng nghe sự kiện wrap và TELEPORT tức thì camera
/// đến vị trí entry của player (1 ô bên ngoài cạnh đối diện), sau đó
/// CameraFollow tiếp tục smooth follow bình thường từ vị trí mới.
///
/// CÁCH DÙNG: Attach vào cùng GameObject với CameraFollow (Main Camera).
/// Tick checkbox "snapOnWrap" để bật tính năng.
/// </summary>
[RequireComponent(typeof(CameraFollow))]
public class CameraWrapSnap : MonoBehaviour
{
    public static CameraWrapSnap Instance { get; private set; }

    [Header("Cài đặt Wrap Camera")]
    [Tooltip(
        "Bật: Camera teleport tức thì đến vị trí player khi wrap qua biên.\n" +
        "Tắt: Camera lerp dần (sẽ thấy hiệu ứng quét màn hình xấu)."
    )]
    public bool snapOnWrap = true;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);
        }
    }

    /// <summary>
    /// Gọi từ MovementController ngay sau khi player.transform.position
    /// được đặt sang cạnh đối diện (entryWorld).
    /// Nếu snapOnWrap = true: camera teleport tức thì đến đó.
    /// Nếu snapOnWrap = false: không làm gì, CameraFollow tự lerp (chậm).
    /// </summary>
    /// <param name="playerEntryWorldPos">
    /// Vị trí world mà player vừa được teleport đến (entryWorld).
    /// </param>
    public void OnPlayerWrapped(Vector3 playerEntryWorldPos)
    {
        if (!snapOnWrap) return;

        // Teleport camera đến đúng vị trí player mới, giữ nguyên Z
        transform.position = new Vector3(
            playerEntryWorldPos.x,
            playerEntryWorldPos.y,
            transform.position.z
        );
    }
}
