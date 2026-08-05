// =============================================================================
//  FakeCombatController.cs
//  ─────────────────────────────────────────────────────────────────────────────
//  PURPOSE (MOCKUP / VIDEO RECORDING):
//    Monolithic "fake combat" script. Click an enemy to trigger:
//      1. The enemy plays its Attack animation trigger.
//      2. A random damage number is subtracted from its HealthComponent.
//      3. The SpriteRenderer flashes red for feedback.
//      4. A floating damage text prefab spawns above the enemy.
//
//  SETUP:
//    1. Attach to any enemy Sprite GameObject.
//    2. Assign references in the Inspector.
//    3. Make sure the GameObject has a 2D Collider (for OnMouseDown).
// =============================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class FakeCombatController : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────────────
    //  Inspector Fields
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Camera Shake")]
    [Tooltip("Drag the CameraShake component from the Main Camera here.")]
    [SerializeField] private CameraShake cameraShake;

    [Tooltip("Shake magnitude for a normal hit (try 0.1–0.2).")]
    [SerializeField] private float hitShakeMagnitude = 0.15f;

    [Tooltip("Shake magnitude for a kill blow (try 0.3–0.5).")]
    [SerializeField] private float deathShakeMagnitude = 0.4f;

    [Header("References")]
    [Tooltip("The HealthComponent on this enemy. Auto-found if left empty.")]
    [SerializeField] private HealthComponent healthComponent;

    [Tooltip("The SpriteRenderer to flash red on hit. Auto-found if left empty.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip("The Animator to trigger Attack/Idle animations. Auto-found if left empty.")]
    [SerializeField] private Animator animator;

    [Header("Health Bar UI")]
    [Tooltip("Drag the Image component used as the health bar FILL here. " +
             "Set its Image Type to 'Filled' in the Inspector.")]
    [SerializeField] private Image healthBarFill;

    [Header("Floating Damage Text")]
    [Tooltip("Prefab with a TextMeshPro component and FloatingDamageText script.")]
    [SerializeField] private GameObject damageTextPrefab;

    [Tooltip("Spawn point for the floating text. If null, spawns 1.5 units above this transform.")]
    [SerializeField] private Transform damageTextSpawnPoint;

    [Header("Damage Settings")]
    [Tooltip("Minimum damage dealt per click.")]
    [SerializeField] private int minDamage = 10;

    [Tooltip("Maximum damage dealt per click.")]
    [SerializeField] private int maxDamage = 35;

    [Header("Flash Settings")]
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private float flashDuration = 0.15f;

    [Header("Animation Trigger Names")]
    [SerializeField] private string attackTrigger = "Attack";

    [Header("Click Cooldown")]
    [Tooltip("Seconds to wait between clicks to prevent spam.")]
    [SerializeField] private float clickCooldown = 0.5f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Private State
    // ─────────────────────────────────────────────────────────────────────────

    private Color _originalColor;
    private Coroutine _flashCoroutine;
    private bool _isDead = false;
    private bool _onCooldown = false;

    // ─────────────────────────────────────────────────────────────────────────
    //  Unity Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        // Auto-find components if not manually assigned.
        if (healthComponent == null) healthComponent = GetComponent<HealthComponent>();
        if (spriteRenderer  == null) spriteRenderer  = GetComponentInChildren<SpriteRenderer>();
        if (animator        == null) animator        = GetComponentInChildren<Animator>();

        if (spriteRenderer != null)
            _originalColor = spriteRenderer.color;
    }

    private void OnEnable()
    {
        if (healthComponent != null)
        {
            healthComponent.OnHealthChanged += HandleHealthChanged;
            healthComponent.OnDied          += HandleDeath;
        }
    }

    private void OnDisable()
    {
        if (healthComponent != null)
        {
            healthComponent.OnHealthChanged -= HandleHealthChanged;
            healthComponent.OnDied          -= HandleDeath;
        }
    }

    private void Start()
    {
        // Sync health bar to full on startup.
        if (healthBarFill != null)
            healthBarFill.fillAmount = 1f;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Click Handler — The Main Entry Point
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Called by Unity when the player clicks this GameObject.
    /// Requires a 2D Collider on the GameObject (e.g. BoxCollider2D).
    /// </summary>
    private void OnMouseDown()
    {
        if (_isDead || _onCooldown) return;

        int damage = Random.Range(minDamage, maxDamage + 1);

        // 1. Trigger the Attack animation.
        TriggerAttackAnimation();

        // 2. Deal damage (fires OnHealthChanged + OnDied via HealthComponent events).
        healthComponent.TakeDamage(damage);

        // 3. Flash the sprite red.
        StartFlash();

        // 4. Spawn floating damage text.
        SpawnDamageText(damage);

        // 5. Camera shake — falls back to Instance singleton if not assigned.
        CameraShake shake = cameraShake != null ? cameraShake : CameraShake.Instance;
        shake?.Shake(0.2f, hitShakeMagnitude);

        // 6. Start click cooldown.
        StartCoroutine(CooldownRoutine());
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Event Handlers
    // ─────────────────────────────────────────────────────────────────────────

    private void HandleHealthChanged(float normalizedHealth)
    {
        // Update the health bar fill amount directly.
        if (healthBarFill != null)
            healthBarFill.fillAmount = normalizedHealth;
    }

    private void HandleDeath()
    {
        _isDead = true;

        // Stop any running flash so we don't restore color after death tint.
        if (_flashCoroutine != null)
        {
            StopCoroutine(_flashCoroutine);
            _flashCoroutine = null;
        }

        // Tint the sprite dark to show it's defeated.
        if (spriteRenderer != null)
            spriteRenderer.color = new Color(0.25f, 0.25f, 0.25f, 0.7f);

        // Play a Death animation trigger if it exists.
        if (animator != null)
            animator.SetTrigger("Death");

        // Heavy camera shake on death.
        CameraShake shake = cameraShake != null ? cameraShake : CameraShake.Instance;
        shake?.Shake(0.4f, deathShakeMagnitude);

        Debug.Log($"[FakeCombatController] {gameObject.name} has died.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Private Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private void TriggerAttackAnimation()
    {
        if (animator == null) return;
        animator.SetTrigger(attackTrigger);
    }

    private void StartFlash()
    {
        if (spriteRenderer == null) return;

        if (_flashCoroutine != null)
            StopCoroutine(_flashCoroutine);

        _flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(flashDuration);
        // Only restore if still alive (HandleDeath sets a different color).
        if (!_isDead)
            spriteRenderer.color = _originalColor;
        _flashCoroutine = null;
    }

    private void SpawnDamageText(int damage)
    {
        if (damageTextPrefab == null) return;

        // Spawn above the character if no explicit spawn point is set.
        Vector3 spawnPos = damageTextSpawnPoint != null
            ? damageTextSpawnPoint.position
            : transform.position + Vector3.up * 1.5f;

        GameObject textObj = Instantiate(damageTextPrefab, spawnPos, Quaternion.identity);

        // Tell the text object what number to display.
        FloatingDamageText floater = textObj.GetComponent<FloatingDamageText>();
        if (floater != null)
            floater.SetDamage(damage);
    }

    private IEnumerator CooldownRoutine()
    {
        _onCooldown = true;
        yield return new WaitForSeconds(clickCooldown);
        _onCooldown = false;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Public API — Call from UI Buttons if needed
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Manually triggers a damage hit. Useful for wiring to UI Buttons as an
    /// alternative to clicking directly on the sprite.
    /// </summary>
    public void DealDamageFromButton()
    {
        if (!_isDead && !_onCooldown)
            OnMouseDown();
    }
}
