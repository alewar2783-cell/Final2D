// =============================================================================
//  SmoothHealthBar.cs
//  ─────────────────────────────────────────────────────────────────────────────
//  PURPOSE:
//    Drives a UI health bar (Slider OR Image fill) with a smooth Lerp
//    animation when health decreases. Subscribes to HealthComponent events —
//    HealthComponent itself is NOT modified.
//
//    Optionally shows a "ghost bar" — a second, slower-moving bar (white/yellow)
//    that lags behind the real bar, exactly like Darkest Dungeon and Hades.
//
//  SETUP — choose ONE of two bar types:
//
//    Option A (UI Slider):
//      • Set barType = Slider
//      • Drag your Slider component into the 'healthSlider' field
//
//    Option B (Image fill):
//      • Set barType = ImageFill
//      • Drag your Image (Type = Filled) into the 'healthBarFill' field
//
//  Then:
//    1. Drag the HealthComponent of your enemy/character into 'healthSource'.
//    2. (Optional) Drag a second Image into 'ghostBarFill' for the lag effect.
//    3. Attach to any GameObject (e.g. the health bar's parent panel).
// =============================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SmoothHealthBar : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    //  Bar Type Enum
    // ─────────────────────────────────────────────────────────────────────────

    public enum BarType { Slider, ImageFill }

    // ─────────────────────────────────────────────────────────────────────────
    //  Inspector Fields
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Data Source")]
    [Tooltip("The HealthComponent this bar is watching. Drag the enemy/character here.")]
    [SerializeField] private HealthComponent healthSource;

    [Header("Bar Configuration")]
    [Tooltip("Slider: uses a Unity UI Slider component.\n" +
             "ImageFill: uses an Image with Image Type = Filled.")]
    [SerializeField] private BarType barType = BarType.ImageFill;

    [Tooltip("(Slider mode) The Slider component for the health bar.")]
    [SerializeField] private Slider healthSlider;

    [Tooltip("(ImageFill mode) The Image component with Type = Filled.")]
    [SerializeField] private Image healthBarFill;

    [Header("Smooth Settings")]
    [Tooltip("Seconds for the health bar to reach its new target value.\n" +
             "0.3–0.5s feels like Darkest Dungeon.")]
    [SerializeField] private float smoothTime = 0.4f;

    [Tooltip("The bar snaps immediately if the remaining distance is smaller than this.\n" +
             "Prevents the bar from crawling forever toward zero.")]
    [SerializeField] private float snapThreshold = 0.001f;

    [Header("Ghost Bar (optional — the lagging yellow bar)")]
    [Tooltip("A second Image (ImageFill) that lags behind the real bar.\n" +
             "Leave empty to disable.")]
    [SerializeField] private Image ghostBarFill;

    [Tooltip("How many seconds the ghost bar waits before starting to catch up.")]
    [SerializeField] private float ghostDelay = 0.4f;

    [Tooltip("How fast the ghost bar moves toward the real bar (lower = slower lag).")]
    [SerializeField] private float ghostSpeed = 0.8f;

    [Header("Color Feedback")]
    [Tooltip("Color of the fill when health is above the warning threshold.")]
    [SerializeField] private Color healthyColor = new Color(0.18f, 0.72f, 0.18f); // DD green

    [Tooltip("Color of the fill when health drops below warningThreshold.")]
    [SerializeField] private Color warningColor = new Color(0.85f, 0.65f, 0.0f);  // amber

    [Tooltip("Color of the fill when health drops below criticalThreshold.")]
    [SerializeField] private Color criticalColor = new Color(0.75f, 0.08f, 0.08f); // dark red

    [Tooltip("Normalized health (0–1) below which color shifts to warning.")]
    [SerializeField] private float warningThreshold = 0.5f;

    [Tooltip("Normalized health (0–1) below which color shifts to critical.")]
    [SerializeField] private float criticalThreshold = 0.25f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────────────────────────────────

    private float _displayValue   = 1f;  // The value currently shown on screen
    private float _targetValue    = 1f;  // Where the bar is animating toward
    private float _velocity       = 0f;  // SmoothDamp velocity reference

    private float _ghostValue     = 1f;  // Ghost bar's current displayed value
    private float _ghostTarget    = 1f;  // Where the ghost is heading
    private Coroutine _ghostDelayCo;

    // ─────────────────────────────────────────────────────────────────────────
    //  Unity Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (healthSource == null)
            Debug.LogWarning("[SmoothHealthBar] No HealthComponent assigned. Bar will not update.");
    }

    private void OnEnable()
    {
        if (healthSource == null) return;
        healthSource.OnHealthChanged += HandleHealthChanged;

        // Snap to current health immediately on enable (no animation on first frame).
        float initial = healthSource.GetNormalizedHealth();
        _displayValue = initial;
        _targetValue  = initial;
        _ghostValue   = initial;
        _ghostTarget  = initial;
        ApplyToBar(initial);
        ApplyToGhost(initial);
        UpdateColor(initial);
    }

    private void OnDisable()
    {
        if (healthSource != null)
            healthSource.OnHealthChanged -= HandleHealthChanged;
    }

    private void Update()
    {
        // ── Animate the main bar ─────────────────────────────────────────────
        if (!Mathf.Approximately(_displayValue, _targetValue))
        {
            _displayValue = Mathf.SmoothDamp(
                _displayValue, _targetValue,
                ref _velocity, smoothTime);

            // Snap when close enough to avoid infinite crawl.
            if (Mathf.Abs(_displayValue - _targetValue) < snapThreshold)
                _displayValue = _targetValue;

            ApplyToBar(_displayValue);
            UpdateColor(_displayValue);
        }

        // ── Animate the ghost bar ────────────────────────────────────────────
        if (ghostBarFill != null && !Mathf.Approximately(_ghostValue, _ghostTarget))
        {
            _ghostValue = Mathf.MoveTowards(_ghostValue, _ghostTarget, ghostSpeed * Time.deltaTime);
            ApplyToGhost(_ghostValue);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Event Handler
    // ─────────────────────────────────────────────────────────────────────────

    private void HandleHealthChanged(float normalizedHealth)
    {
        _targetValue = normalizedHealth;

        // Update the ghost bar's target after the delay.
        if (ghostBarFill != null)
        {
            if (_ghostDelayCo != null) StopCoroutine(_ghostDelayCo);
            _ghostDelayCo = StartCoroutine(GhostDelayRoutine(normalizedHealth));
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Ghost Bar Delay Coroutine
    // ─────────────────────────────────────────────────────────────────────────

    private IEnumerator GhostDelayRoutine(float newTarget)
    {
        // Wait before the ghost starts chasing the real bar.
        yield return new WaitForSeconds(ghostDelay);
        _ghostTarget = newTarget;
        _ghostDelayCo = null;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Value Application Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private void ApplyToBar(float value)
    {
        switch (barType)
        {
            case BarType.Slider:
                if (healthSlider != null)
                    healthSlider.value = value;
                break;
            case BarType.ImageFill:
                if (healthBarFill != null)
                    healthBarFill.fillAmount = value;
                break;
        }
    }

    private void ApplyToGhost(float value)
    {
        if (ghostBarFill != null)
            ghostBarFill.fillAmount = value;
    }

    private void UpdateColor(float normalizedHealth)
    {
        // Determine target color based on health thresholds.
        Color targetColor;
        if (normalizedHealth <= criticalThreshold)
            targetColor = criticalColor;
        else if (normalizedHealth <= warningThreshold)
            targetColor = warningColor;
        else
            targetColor = healthyColor;

        // Apply to the relevant bar component.
        switch (barType)
        {
            case BarType.Slider:
                // Get the fill rect's Image from the Slider.
                if (healthSlider != null && healthSlider.fillRect != null)
                {
                    var fillImage = healthSlider.fillRect.GetComponent<Image>();
                    if (fillImage != null) fillImage.color = targetColor;
                }
                break;
            case BarType.ImageFill:
                if (healthBarFill != null)
                    healthBarFill.color = targetColor;
                break;
        }
    }
}
