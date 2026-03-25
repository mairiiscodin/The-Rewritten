using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// SceneLoader - Kích hoạt chuyển scene với hiệu ứng fade đen.
///
/// Cách dùng phổ biến:
///   A) Tự động chuyển khi scene load (VD: màn loading, giới thiệu):
///      Gắn vào bất kỳ GameObject nào trong scene → điền sceneName trong Inspector.
///      Khi scene đó load xong, Start() sẽ gọi ChangeScene() ngay.
///
///   B) Gọi từ Button/Event:
///      Gắn vào GameObject → kéo vào Button.OnClick → chọn SceneLoader.ChangeScene().
///
/// Lưu ý:
///   Scene đích phải có trong Build Settings (File → Build Settings).
/// </summary>
public class SceneLoader : MonoBehaviour
{
    [Tooltip("Tên scene muốn chuyển đến. Phải khớp chính xác với tên trong Build Settings.")]
    [SerializeField] private string sceneName;

    [Tooltip("Tự động chuyển scene khi script Start (khi GameObject được kích hoạt).\n" +
             "Tắt nếu bạn muốn gọi ChangeScene() thủ công qua Button/Event.")]
    [SerializeField] private bool autoChangeOnStart = true;

    private void Start()
    {
        if (autoChangeOnStart)
        {
            ChangeScene();
        }
    }

    /// <summary>
    /// Gọi hàm này để chuyển scene với hiệu ứng fade đen.
    /// Có thể kéo vào Button.OnClick hoặc gọi từ code khác.
    /// </summary>
    public void ChangeScene()
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError($"[SceneLoader] '{gameObject.name}': sceneName chưa được điền! " +
                           "Hãy nhập tên scene trong Inspector.");
            return;
        }

        // Dùng SceneTransition.Load() thay vì SceneManager.LoadScene() trực tiếp
        // → Tự động tìm hoặc tạo SceneTransitionManager → FadeOut → Load → FadeIn
        SceneTransition.Load(sceneName);
    }
}