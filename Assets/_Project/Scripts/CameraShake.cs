// =============================================================================
//  CameraShake.cs
//  ─────────────────────────────────────────────────────────────────────────────
//  PURPOSE:
//    Attaches to the Main Camera. Call Shake() from any script (e.g.
//    FakeCombatController) to trigger a trauma-based positional shake.
//
//  SETUP:
//    1. Attach this script to your Main Camera GameObject.
//    2. In FakeCombatController, add:
//         [SerializeField] private CameraShake _cameraShake;
//       then call: _cameraShake.Shake(0.2f, 0.15f);
//    3. Or use the static singleton: CameraShake.Instance.Shake(0.2f, 0.15f);
//
//  HOW IT WORKS (Trauma model):
//    Instead of shaking for a fixed duration, each hit adds "trauma" (0–1).
//    The actual shake magnitude = trauma². This means multiple rapid hits
//    stack naturally, and the shake decays smoothly — exactly like DD.
// =============================================================================

using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    //  Singleton (optional convenience — not required)
    // ─────────────────────────────────────────────────────────────────────────
    public static CameraShake Instance { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    //  Inspector Fields
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Shake Settings")]
    [Tooltip("How fast trauma decays per second. Higher = shorter shake.")]
    [SerializeField] private float traumaDecaySpeed = 2.5f;

    [Tooltip("Maximum positional offset in world units at full trauma.")]
    [SerializeField] private float maxOffset = 0.3f;

    [Tooltip("Maximum rotation offset in degrees at full trauma.")]
    [SerializeField] private float maxRoll = 5f;

    [Tooltip("Perlin noise frequency — higher = more chaotic shake.")]
    [SerializeField] private float frequency = 25f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────────────────────────────────

    private float _trauma = 0f;                // Current trauma level [0, 1]
    private float _seed;                        // Random seed so X/Y axes differ
    private Vector3 _originalLocalPosition;
    private Quaternion _originalLocalRotation;

    // ─────────────────────────────────────────────────────────────────────────
    //  Unity Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        Instance = this;
        _seed    = Random.value * 100f;

        // Cache the resting position so we always return to it correctly.
        _originalLocalPosition = transform.localPosition;
        _originalLocalRotation = transform.localRotation;
    }

    private void Update()
    {
        if (_trauma <= 0f) return;

        // shake² gives a more punchy feel — small hits barely shake,
        // big hits shake a lot.
        float shake = _trauma * _trauma;

        // Sample Perlin noise at different offsets for each axis so they
        // don't move in sync.
        float t = Time.time * frequency;

        float offsetX = maxOffset * shake * (Mathf.PerlinNoise(_seed + 0f,  t) * 2f - 1f);
        float offsetY = maxOffset * shake * (Mathf.PerlinNoise(_seed + 10f, t) * 2f - 1f);
        float roll    = maxRoll   * shake * (Mathf.PerlinNoise(_seed + 20f, t) * 2f - 1f);

        transform.localPosition = _originalLocalPosition + new Vector3(offsetX, offsetY, 0f);
        transform.localRotation = _originalLocalRotation * Quaternion.Euler(0f, 0f, roll);

        // Decay trauma over time.
        _trauma = Mathf.Max(0f, _trauma - traumaDecaySpeed * Time.deltaTime);

        // Snap back to rest when trauma is fully gone.
        if (_trauma <= 0f)
        {
            transform.localPosition = _originalLocalPosition;
            transform.localRotation = _originalLocalRotation;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Adds trauma to the camera. Trauma decays automatically.
    /// Multiple calls stack (clamped at 1).
    ///
    /// Recommended values for a Darkest Dungeon feel:
    ///   Light hit  → Shake(0.15f, 0.1f)
    ///   Heavy hit  → Shake(0.25f, 0.2f)
    ///   Death blow → Shake(0.4f,  0.3f)
    /// </summary>
    /// <param name="duration">
    ///   Not used directly — trauma decay speed controls duration.
    ///   This parameter converts your duration intent into a trauma amount:
    ///   longer requested duration = more trauma added.
    /// </param>
    /// <param name="magnitude">Added directly to trauma [0–1]. Try 0.1–0.4.</param>
    public void Shake(float duration, float magnitude)
    {
        // duration subtly scales the magnitude so the API matches what
        // callers expect: Shake(0.3f, 0.2f) feels longer than Shake(0.1f, 0.2f).
        float traumaToAdd = magnitude * Mathf.Clamp01(duration * 3f);
        _trauma = Mathf.Clamp01(_trauma + traumaToAdd);
    }

    /// <summary>
    /// Adds a raw trauma value directly. Use this for fine-tuned control.
    /// </summary>
    public void AddTrauma(float amount)
    {
        _trauma = Mathf.Clamp01(_trauma + amount);
    }
}
