using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// WarningRedBlink
/// - Creates a red warning blink effect for SpriteRenderer or UI Graphic.
/// - Works by ping-ponging color between base color and warning red.
/// </summary>
public class WarningRedBlink : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Optional SpriteRenderer target. Auto-find on Awake if empty.")]
    public SpriteRenderer targetSprite;

    [Tooltip("Optional UI Graphic target. Auto-find on Awake if empty.")]
    public Graphic targetGraphic;

    [Header("Warning Color")]
    [Tooltip("Color used when warning reaches peak.")]
    public Color warningColor = new Color(1f, 0.2f, 0.2f, 1f);

    [Tooltip("How strong the red blend is (0..1).")]
    [Range(0f, 1f)]
    public float intensity = 1f;

    [Header("Timing")]
    [Tooltip("Blink speed in cycles per second.")]
    [Min(0.1f)]
    public float blinkSpeed = 6f;

    [Tooltip("Run effect automatically on Start.")]
    public bool playOnStart = false;

    [Tooltip("If > 0, auto stop after this duration.")]
    [Min(0f)]
    public float autoStopAfterSeconds = 0f;

    [Tooltip("Use unscaled time (useful when game is paused).")]
    public bool useUnscaledTime = false;

    private Color _baseColor;
    private bool _hasBaseColor;
    private bool _isPlaying;
    private Coroutine _blinkRoutine;

    public bool IsPlaying => _isPlaying;

    private void Awake()
    {
        if (targetSprite == null)
            targetSprite = GetComponent<SpriteRenderer>();

        if (targetGraphic == null)
            targetGraphic = GetComponent<Graphic>();

        CacheBaseColor();
    }

    private void Start()
    {
        if (playOnStart)
            Play();
    }

    private void OnDisable()
    {
        Stop();
    }

    [ContextMenu("Play Warning Blink")]
    public void Play()
    {
        if (_isPlaying)
            return;

        CacheBaseColor();
        _isPlaying = true;
        _blinkRoutine = StartCoroutine(BlinkLoop());
    }

    [ContextMenu("Stop Warning Blink")]
    public void Stop()
    {
        _isPlaying = false;

        if (_blinkRoutine != null)
        {
            StopCoroutine(_blinkRoutine);
            _blinkRoutine = null;
        }

        RestoreBaseColor();
    }

    public void TriggerOnce(float duration)
    {
        if (duration <= 0f)
            return;

        Stop();
        CacheBaseColor();
        _isPlaying = true;
        _blinkRoutine = StartCoroutine(BlinkForDuration(duration));
    }

    private IEnumerator BlinkForDuration(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            elapsed += dt;
            ApplyBlink(elapsed);
            yield return null;
        }

        Stop();
    }

    private IEnumerator BlinkLoop()
    {
        float elapsed = 0f;

        while (_isPlaying)
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            elapsed += dt;
            ApplyBlink(elapsed);

            if (autoStopAfterSeconds > 0f && elapsed >= autoStopAfterSeconds)
            {
                Stop();
                yield break;
            }

            yield return null;
        }
    }

    private void ApplyBlink(float elapsed)
    {
        if (!_hasBaseColor)
            return;

        float wave = Mathf.PingPong(elapsed * blinkSpeed, 1f);
        float t = wave * intensity;
        Color mixed = Color.Lerp(_baseColor, warningColor, t);
        SetTargetColor(mixed);
    }

    private void CacheBaseColor()
    {
        if (targetSprite != null)
        {
            _baseColor = targetSprite.color;
            _hasBaseColor = true;
            return;
        }

        if (targetGraphic != null)
        {
            _baseColor = targetGraphic.color;
            _hasBaseColor = true;
            return;
        }

        _hasBaseColor = false;
    }

    private void SetTargetColor(Color color)
    {
        if (targetSprite != null)
            targetSprite.color = color;

        if (targetGraphic != null)
            targetGraphic.color = color;
    }

    private void RestoreBaseColor()
    {
        if (!_hasBaseColor)
            return;

        SetTargetColor(_baseColor);
    }
}
