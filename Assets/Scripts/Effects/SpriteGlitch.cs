using System.Collections;
using UnityEngine;

/// <summary>
/// SpriteGlitch — Hiệu ứng glitch chuyển đổi giữa 2 sprite.
///
/// Các hiệu ứng có thể bật:
///   • Flicker   : đổi sprite bất ngờ trong một vài frame ngắn rồi trở lại
///   • Shake     : rung nhẹ transform theo trục X (trượt ngang kiểu CRT)
///   • ColorSplit: tách kênh màu (giả lập chromatic aberration bằng cách flash màu tint)
///
/// Cách dùng:
///   1. Gắn vào GameObject có SpriteRenderer.
///   2. Kéo spriteA (sprite bình thường) và spriteB (sprite glitch) vào Inspector.
///   3. Chỉnh các thông số glitch theo ý muốn.
///   4. Gọi SetGlitchEnabled(true/false) từ code để bật/tắt động.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteGlitch : MonoBehaviour
{
    // =========================================================================
    //  INSPECTOR
    // =========================================================================

    [Header("Sprites")]
    [Tooltip("Sprite bình thường (trạng thái mặc định).")]
    public Sprite spriteA;

    [Tooltip("Sprite glitch (xuất hiện trong các khoảnh khắc nhiễu).")]
    public Sprite spriteB;

    [Header("Thời gian Glitch")]
    [Tooltip("Khoảng thời gian ngẫu nhiên giữa các lần glitch (giây, min).")]
    public float intervalMin = 1.5f;

    [Tooltip("Khoảng thời gian ngẫu nhiên giữa các lần glitch (giây, max).")]
    public float intervalMax = 4f;

    [Tooltip("Thời gian mỗi lần glitch kéo dài (giây, min).")]
    public float burstDurationMin = 0.05f;

    [Tooltip("Thời gian mỗi lần glitch kéo dài (giây, max).")]
    public float burstDurationMax = 0.25f;

    [Tooltip("Số lần flicker nhanh trong 1 lần glitch (bao nhiêu lần đổi sprite).")]
    [Range(1, 10)]
    public int flickerCount = 3;

    [Header("Hiệu ứng Shake (rung ngang)")]
    [Tooltip("Bật rung nhẹ transform theo X khi glitch.")]
    public bool enableShake = true;

    [Tooltip("Biên độ rung theo X (Unity units).")]
    [Range(0f, 0.5f)]
    public float shakeAmplitude = 0.06f;

    [Header("Hiệu ứng Color Tint")]
    [Tooltip("Bật flash màu tint trong lúc glitch (giả lập chromatic aberration).")]
    public bool enableColorTint = true;

    [Tooltip("Màu tint khi glitch (thường dùng đỏ hoặc xanh lá với alpha thấp).")]
    public Color glitchTintColor = new Color(0.8f, 0.1f, 0.1f, 0.6f);

    [Header("Trạng thái")]
    [Tooltip("BẬT = glitch chạy ngay khi scene bắt đầu.")]
    public bool playOnStart = true;

    // =========================================================================
    //  PRIVATE
    // =========================================================================

    private SpriteRenderer _sr;
    private Vector3        _originLocalPos;
    private Color          _originColor;
    private bool           _glitchEnabled = false;
    private Coroutine      _glitchCoroutine;

    // =========================================================================
    //  LIFECYCLE
    // =========================================================================

    void Awake()
    {
        _sr             = GetComponent<SpriteRenderer>();
        _originLocalPos = transform.localPosition;
        _originColor    = _sr.color;

        // Đặt sprite ban đầu = spriteA
        if (spriteA != null)
            _sr.sprite = spriteA;
    }

    void Start()
    {
        if (playOnStart)
            SetGlitchEnabled(true);
    }

    void OnDisable()
    {
        // Dọn dẹp: reset về trạng thái gốc khi bị tắt
        ResetToNormal();
    }

    // =========================================================================
    //  PUBLIC API
    // =========================================================================

    /// <summary>
    /// Bật hoặc tắt hiệu ứng glitch.
    /// Gọi từ code bên ngoài khi cần điều khiển động.
    /// </summary>
    public void SetGlitchEnabled(bool enabled)
    {
        _glitchEnabled = enabled;

        if (enabled)
        {
            if (_glitchCoroutine != null) StopCoroutine(_glitchCoroutine);
            _glitchCoroutine = StartCoroutine(GlitchLoop());
        }
        else
        {
            if (_glitchCoroutine != null)
            {
                StopCoroutine(_glitchCoroutine);
                _glitchCoroutine = null;
            }
            ResetToNormal();
        }
    }

    /// <summary>
    /// Kích hoạt 1 lần glitch ngay tức thì (không cần chờ interval).
    /// Dùng khi muốn trigger glitch theo sự kiện game.
    /// </summary>
    public void TriggerOnce()
    {
        StartCoroutine(GlitchBurst());
    }

    // =========================================================================
    //  COROUTINES
    // =========================================================================

    /// <summary>
    /// Vòng lặp chính: chờ random interval → kích hoạt 1 lần burst glitch → lặp lại.
    /// </summary>
    private IEnumerator GlitchLoop()
    {
        while (_glitchEnabled)
        {
            // Chờ khoảng thời gian ngẫu nhiên giữa các lần glitch
            float waitTime = Random.Range(intervalMin, intervalMax);
            yield return new WaitForSeconds(waitTime);

            if (_glitchEnabled)
                yield return StartCoroutine(GlitchBurst());
        }
    }

    /// <summary>
    /// Một lần burst glitch:
    ///   Flicker nhanh giữa spriteA ↔ spriteB, kèm shake + color tint.
    /// </summary>
    private IEnumerator GlitchBurst()
    {
        float burstDuration = Random.Range(burstDurationMin, burstDurationMax);
        float elapsed       = 0f;
        int   flickersDone  = 0;
        float timePerFlick  = burstDuration / (flickerCount * 2f);

        bool onSpriteB = false;

        // Bật tint ngay đầu burst
        if (enableColorTint && _sr != null)
            _sr.color = glitchTintColor;

        while (elapsed < burstDuration)
        {
            // Đổi sprite theo từng flick
            if (flickersDone < flickerCount * 2)
            {
                onSpriteB = (flickersDone % 2 == 0);
                SetSprite(onSpriteB ? spriteB : spriteA);
                flickersDone++;
            }

            // Rung ngang
            if (enableShake)
            {
                float offsetX = Random.Range(-shakeAmplitude, shakeAmplitude);
                transform.localPosition = _originLocalPos + new Vector3(offsetX, 0f, 0f);
            }

            elapsed += timePerFlick;
            yield return new WaitForSeconds(timePerFlick);
        }

        // Kết thúc burst: về lại trạng thái bình thường
        ResetToNormal();
    }

    // =========================================================================
    //  HELPERS
    // =========================================================================

    private void SetSprite(Sprite sprite)
    {
        if (_sr != null && sprite != null)
            _sr.sprite = sprite;
    }

    /// <summary>
    /// Reset về sprite A, vị trí gốc, màu gốc.
    /// </summary>
    private void ResetToNormal()
    {
        if (_sr != null)
        {
            if (spriteA != null) _sr.sprite = spriteA;
            _sr.color = _originColor;
        }
        transform.localPosition = _originLocalPos;
    }
}
