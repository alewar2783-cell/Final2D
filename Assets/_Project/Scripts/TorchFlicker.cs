// =============================================================================
//  TorchFlicker.cs
//  ─────────────────────────────────────────────────────────────────────────────
//  PURPOSE:
//    Simulates a dungeon torch flicker. Fully autonomous in Update().
//    Works in THREE modes — pick whichever fits your setup:
//
//      Mode A — UI Image (CanvasGroup alpha):
//        Attach to a UI Panel/Image that represents the torch glow overlay.
//        Set flickerTarget = UIAlpha.
//
//      Mode B — SpriteRenderer (alpha + scale):
//        Attach to a 2D sprite GameObject (e.g. a torch glow sprite).
//        Set flickerTarget = SpriteAlpha.
//
//      Mode C — UnityEngine.Rendering.Universal.Light2D (intensity):
//        Attach to a GameObject with a Light2D component.
//        Set flickerTarget = Light2DIntensity.
//
//  SETUP:
//    1. Attach to your torch/glow GameObject.
//    2. Select the FlickerTarget in the Inspector.
//    3. Tune the min/max values and speed to taste.
//    4. Press Play — it runs entirely on its own.
// =============================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_2D_LIGHT
using UnityEngine.Rendering.Universal;
#endif

public class TorchFlicker : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    //  Flicker Mode Enum
    // ─────────────────────────────────────────────────────────────────────────

    public enum FlickerTarget
    {
        UIAlpha,          // CanvasGroup.alpha — best for a UI vignette/glow
        SpriteAlpha,      // SpriteRenderer.color.a + optional scale pulse
        Light2DIntensity  // UnityEngine.Rendering.Universal.Light2D.intensity
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Inspector Fields
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Flicker Mode")]
    [Tooltip("Choose what this script animates.")]
    [SerializeField] private FlickerTarget flickerTarget = FlickerTarget.UIAlpha;

    [Header("Alpha / Intensity Range")]
    [Tooltip("Minimum value (alpha 0–1 or Light2D intensity 0–n).")]
    [SerializeField] private float minValue = 0.55f;

    [Tooltip("Maximum value (alpha 0–1 or Light2D intensity 0–n).")]
    [SerializeField] private float maxValue = 1.0f;

    [Header("Speed")]
    [Tooltip("How quickly the flicker transitions between targets (units/sec).")]
    [SerializeField] private float flickerSpeed = 3.5f;

    [Tooltip("How often (seconds) a new random target value is chosen.\n" +
             "Lower = jittery candle. Higher = slow breathing glow.")]
    [SerializeField] private float retargetInterval = 0.08f;

    [Header("Scale Pulse (SpriteAlpha mode only)")]
    [Tooltip("Whether to also pulse the transform scale in sync with alpha.")]
    [SerializeField] private bool pulseScale = true;

    [Tooltip("Scale when alpha is at minimum.")]
    [SerializeField] private float minScale = 0.92f;

    [Tooltip("Scale when alpha is at maximum.")]
    [SerializeField] private float maxScale = 1.08f;

    [Header("Occasional Stutter")]
    [Tooltip("Probability (0–1) per retarget that a brief 'stutter' dip occurs,\n" +
             "simulating a gust of air over the torch.")]
    [SerializeField][Range(0f, 1f)] private float stutterChance = 0.08f;

    [Tooltip("The alpha/intensity the stutter drops to instantly.")]
    [SerializeField] private float stutterDropValue = 0.1f;

    [Tooltip("Duration of the stutter dip in seconds.")]
    [SerializeField] private float stutterDuration = 0.06f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────────────────────────────────

    // Component references (auto-found in Awake)
    private CanvasGroup _canvasGroup;
    private SpriteRenderer _spriteRenderer;

#if UNITY_2D_LIGHT
    private Light2D _light2D;
#endif

    private float _currentValue;
    private float _targetValue;
    private float _retargetTimer;
    private bool _isStuttering;

    // ─────────────────────────────────────────────────────────────────────────
    //  Unity Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        // Auto-find the relevant component based on chosen mode.
        switch (flickerTarget)
        {
            case FlickerTarget.UIAlpha:
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                _currentValue = _canvasGroup.alpha;
                break;

            case FlickerTarget.SpriteAlpha:
                _spriteRenderer = GetComponent<SpriteRenderer>();
                if (_spriteRenderer == null)
                    Debug.LogWarning("[TorchFlicker] SpriteAlpha mode selected but no SpriteRenderer found.");
                _currentValue = _spriteRenderer != null ? _spriteRenderer.color.a : 1f;
                break;

            case FlickerTarget.Light2DIntensity:
#if UNITY_2D_LIGHT
                _light2D = GetComponent<Light2D>();
                if (_light2D == null)
                    Debug.LogWarning("[TorchFlicker] Light2DIntensity mode selected but no Light2D found.");
                _currentValue = _light2D != null ? _light2D.intensity : maxValue;
#else
                Debug.LogWarning("[TorchFlicker] Light2DIntensity mode requires URP with 2D Renderer. " +
                                 "Switch to UIAlpha or SpriteAlpha mode instead.");
#endif
                break;
        }

        _targetValue = Random.Range(minValue, maxValue);
    }

    private void Update()
    {
        if (_isStuttering) return;

        // Count down to the next random target selection.
        _retargetTimer -= Time.deltaTime;
        if (_retargetTimer <= 0f)
        {
            _retargetTimer = retargetInterval + Random.Range(-retargetInterval * 0.3f, retargetInterval * 0.3f);

            // Occasionally trigger a stutter (gust effect).
            if (Random.value < stutterChance)
            {
                StartCoroutine(StutterRoutine());
                return;
            }

            // Pick a new target value with slight bias toward max (torch tends to
            // burn bright most of the time, dipping occasionally).
            _targetValue = Random.value < 0.25f
                ? Random.Range(minValue, (minValue + maxValue) * 0.5f)   // dim
                : Random.Range((minValue + maxValue) * 0.5f, maxValue);  // bright
        }

        // Smoothly move toward target.
        _currentValue = Mathf.MoveTowards(_currentValue, _targetValue, flickerSpeed * Time.deltaTime);

        ApplyValue(_currentValue);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Value Application
    // ─────────────────────────────────────────────────────────────────────────

    private void ApplyValue(float value)
    {
        switch (flickerTarget)
        {
            case FlickerTarget.UIAlpha:
                if (_canvasGroup != null)
                    _canvasGroup.alpha = value;
                break;

            case FlickerTarget.SpriteAlpha:
                if (_spriteRenderer != null)
                {
                    Color c = _spriteRenderer.color;
                    c.a = value;
                    _spriteRenderer.color = c;

                    if (pulseScale)
                    {
                        // Map alpha range → scale range so they breathe together.
                        float t = Mathf.InverseLerp(minValue, maxValue, value);
                        float s = Mathf.Lerp(minScale, maxScale, t);
                        transform.localScale = new Vector3(s, s, 1f);
                    }
                }
                break;

            case FlickerTarget.Light2DIntensity:
#if UNITY_2D_LIGHT
                if (_light2D != null)
                    _light2D.intensity = value;
#endif
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Stutter Coroutine — simulates a gust snuffing the flame briefly
    // ─────────────────────────────────────────────────────────────────────────

    private IEnumerator StutterRoutine()
    {
        _isStuttering = true;

        float previousValue = _currentValue;

        // Instantly drop to near-zero.
        _currentValue = stutterDropValue;
        ApplyValue(_currentValue);

        yield return new WaitForSeconds(stutterDuration);

        // Snap back to a bright value for a dramatic flare-back effect.
        _currentValue = maxValue;
        _targetValue  = Random.Range(minValue + 0.2f, maxValue);
        ApplyValue(_currentValue);

        _isStuttering = false;
    }
}
