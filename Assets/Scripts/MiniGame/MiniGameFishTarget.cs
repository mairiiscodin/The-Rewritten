using UnityEngine;

/// <summary>
/// Gắn lên object Thóc để cấu hình màn mini game sẽ mở khi Chim chạm vào.
/// </summary>
public class MiniGameFishTarget : MonoBehaviour
{
    [Tooltip("Index mini game cần mở (theo thứ tự list trong BirdPeckMiniGameController)")]
    public int stageIndex = 0;

    [Tooltip("Keyword riêng cho target này. Để trống sẽ dùng keyword của stage")]
    public string keywordOverride = "";

    [Tooltip("Nếu bật, target này chỉ cho kích hoạt 1 lần sau khi win")]
    public bool triggerOnlyOnce = true;

    [Tooltip("Ẩn object Thóc sau khi hoàn thành minigame")]
    public bool hideOnCompleted = true;

    [Tooltip("Object sẽ bị ẩn khi hoàn thành. Để trống sẽ dùng chính object này")]
    public GameObject objectToHideOnCompleted;

    private bool _completed;

    public bool CanTrigger => !triggerOnlyOnce || !_completed;

    public void MarkCompleted()
    {
        _completed = true;

        if (!hideOnCompleted)
            return;

        GameObject target = objectToHideOnCompleted != null ? objectToHideOnCompleted : gameObject;
        if (target != null)
            target.SetActive(false);
    }

    public void ResetTarget()
    {
        _completed = false;
    }
}
