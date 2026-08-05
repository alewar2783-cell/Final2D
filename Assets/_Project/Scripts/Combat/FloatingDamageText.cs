// =============================================================================
//  FloatingDamageText.cs
//  ─────────────────────────────────────────────────────────────────────────────
//  PURPOSE (MOCKUP):
//    Animates a floating damage number that rises upward and fades out.
//
//  PREFAB SETUP:
//    1. Create an empty GameObject in World Space (NOT Screen Space Canvas).
//       Or use a World Space Canvas as parent.
//    2. Add a TextMeshPro - Text component as a child.
//    3. Attach this script to the root GameObject.
//    4. Drag the TMP text into the _text field.
//    5. Save as a prefab. Drag into FakeCombatController.damageTextPrefab.
//
//  ALTERNATIVE (Screen Space):
//    If you want it on a Screen Space canvas, set spawnPos using
//    Camera.main.WorldToScreenPoint() in FakeCombatController.SpawnDamageText().
// =============================================================================

using System.Collections;
using UnityEngine;
using TMPro;

public class FloatingDamageText : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    //  Inspector Fields
    // ─────────────────────────────────────────────────────────────────────────

    [Header("References")]
    [Tooltip("The TextMeshPro component that displays the damage number.")]
    [SerializeField] private TextMeshPro _text;

    [Header("Animation Settings")]
    [Tooltip("How far upward the text floats before disappearing.")]
    [SerializeField] private float floatDistance = 2.0f;

    [Tooltip("Total lifetime of the text object in seconds.")]
    [SerializeField] private float lifetime = 1.0f;

    [Tooltip("Curve controlling the vertical movement speed over the lifetime.")]
    [SerializeField] private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Colors")]
    [Tooltip("Color for small damage numbers (below colorThreshold).")]
    [SerializeField] private Color normalColor = Color.yellow;

    [Tooltip("Color for large / critical damage numbers (at or above colorThreshold).")]
    [SerializeField] private Color critColor = Color.red;

    [Tooltip("Damage value at which the color switches to critColor.")]
    [SerializeField] private int colorThreshold = 25;

    [Header("Scale Punch")]
    [Tooltip("The scale the text starts at (punches bigger for crits).")]
    [SerializeField] private float startScale = 1.0f;

    [Tooltip("Extra scale multiplier applied when damage >= colorThreshold.")]
    [SerializeField] private float critScaleMultiplier = 1.5f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Public API — called by FakeCombatController
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Sets the displayed damage value and starts the float animation.
    /// Call this immediately after Instantiate().
    /// </summary>
    public void SetDamage(int damage)
    {
        if (_text == null)
        {
            _text = GetComponentInChildren<TextMeshPro>();
            if (_text == null)
            {
                Debug.LogWarning("[FloatingDamageText] No TextMeshPro found. Destroying.");
                Destroy(gameObject);
                return;
            }
        }

        bool isCrit = damage >= colorThreshold;

        _text.text  = damage.ToString();
        _text.color = isCrit ? critColor : normalColor;

        float scale = isCrit ? startScale * critScaleMultiplier : startScale;
        transform.localScale = Vector3.one * scale;

        StartCoroutine(FloatAndFade());
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Animation Coroutine
    // ─────────────────────────────────────────────────────────────────────────

    private IEnumerator FloatAndFade()
    {
        Vector3 startPos = transform.position;
        Vector3 endPos   = startPos + Vector3.up * floatDistance;

        Color startColor = _text.color;
        Color endColor   = new Color(startColor.r, startColor.g, startColor.b, 0f);

        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / lifetime);

            // Move upward following the curve.
            transform.position = Vector3.Lerp(startPos, endPos, moveCurve.Evaluate(t));

            // Fade out in the second half of the lifetime.
            float fadeT = Mathf.Clamp01((t - 0.5f) / 0.5f);
            _text.color = Color.Lerp(startColor, endColor, fadeT);

            yield return null;
        }

        Destroy(gameObject);
    }
}
