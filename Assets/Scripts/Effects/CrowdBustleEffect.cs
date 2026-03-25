using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Creates a lively crowd look with subtle idle motion + gentle alpha breathing.
/// Attach on parent object that contains crowd SpriteRenderers.
/// </summary>
public class CrowdBustleEffect : MonoBehaviour
{
    [Header("Targets")]
    [Tooltip("Auto collect SpriteRenderer children on Awake.")]
    public bool autoFindChildren = true;

    [Tooltip("Optional manual list. If empty and autoFindChildren=true, children are used.")]
    public List<SpriteRenderer> members = new List<SpriteRenderer>();

    [Header("Alpha Breathing")]
    [Tooltip("Do lech alpha quanh alpha goc (khong nhap nhay tat/bat).")]
    [Range(0f, 0.5f)]
    public float alphaPulseAmount = 0.12f;

    [Tooltip("Toc do alpha breathing cua tung member.")]
    public Vector2 alphaPulseSpeedRange = new Vector2(0.7f, 1.8f);

    [Header("Idle Motion")]
    [Tooltip("Vertical bob amount in local space units.")]
    [Min(0f)]
    public float bobAmountY = 0.03f;

    [Tooltip("Horizontal sway amount in local space units.")]
    [Min(0f)]
    public float swayAmountX = 0.015f;

    [Tooltip("Idle speed range for each member.")]
    public Vector2 motionSpeedRange = new Vector2(1.2f, 3.2f);

    [Tooltip("Small scale pulse for crowd breathing feel.")]
    [Range(0f, 0.2f)]
    public float scalePulseAmount = 0.04f;

    private class MemberState
    {
        public SpriteRenderer Renderer;
        public Transform Transform;
        public Vector3 BaseLocalPosition;
        public Vector3 BaseLocalScale;
        public float Phase;
        public float MotionSpeed;
        public float BaseAlpha;
        public float AlphaPhase;
        public float AlphaSpeed;
    }

    private readonly List<MemberState> _states = new List<MemberState>();
    private bool _initialized;

    private void Awake()
    {
        BuildMembers();
    }

    private void OnEnable()
    {
        if (!_initialized)
            BuildMembers();
    }

    private void OnDisable()
    {
        RestoreMembers();
    }

    private void Update()
    {
        if (_states.Count == 0)
            return;

        float now = Time.time;
        for (int i = 0; i < _states.Count; i++)
        {
            MemberState state = _states[i];
            if (state == null || state.Renderer == null || state.Transform == null)
                continue;

            float alphaWave = Mathf.Sin(now * state.AlphaSpeed + state.AlphaPhase) * alphaPulseAmount;
            float alpha = Mathf.Clamp01(state.BaseAlpha + alphaWave);
            Color color = state.Renderer.color;
            color.a = alpha;
            state.Renderer.color = color;

            float t = now * state.MotionSpeed + state.Phase;
            float x = Mathf.Sin(t * 0.75f) * swayAmountX;
            float y = Mathf.Sin(t) * bobAmountY;
            state.Transform.localPosition = state.BaseLocalPosition + new Vector3(x, y, 0f);

            float scalePulse = 1f + Mathf.Sin(t * 1.25f) * scalePulseAmount;
            state.Transform.localScale = state.BaseLocalScale * scalePulse;
        }
    }

    [ContextMenu("Rebuild Members")]
    public void BuildMembers()
    {
        _states.Clear();

        if (autoFindChildren)
        {
            var found = GetComponentsInChildren<SpriteRenderer>(true);
            members.Clear();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null)
                    members.Add(found[i]);
            }
        }

        for (int i = 0; i < members.Count; i++)
        {
            SpriteRenderer sr = members[i];
            if (sr == null)
                continue;

            var state = new MemberState
            {
                Renderer = sr,
                Transform = sr.transform,
                BaseLocalPosition = sr.transform.localPosition,
                BaseLocalScale = sr.transform.localScale,
                Phase = Random.Range(0f, 999f),
                MotionSpeed = Random.Range(motionSpeedRange.x, motionSpeedRange.y),
                BaseAlpha = sr.color.a,
                AlphaPhase = Random.Range(0f, 999f),
                AlphaSpeed = Random.Range(alphaPulseSpeedRange.x, alphaPulseSpeedRange.y)
            };

            _states.Add(state);
        }

        _initialized = true;
    }

    [ContextMenu("Restore Members")]
    public void RestoreMembers()
    {
        for (int i = 0; i < _states.Count; i++)
        {
            MemberState state = _states[i];
            if (state == null)
                continue;

            if (state.Transform != null)
            {
                state.Transform.localPosition = state.BaseLocalPosition;
                state.Transform.localScale = state.BaseLocalScale;
            }

            if (state.Renderer != null)
            {
                Color c = state.Renderer.color;
                c.a = state.BaseAlpha;
                state.Renderer.color = c;
            }
        }
    }
}
