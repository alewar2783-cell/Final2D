using System.Collections;
using UnityEngine;

/// <summary>Parte visible de un combatiente: animaciones, tinte y posición en pantalla.</summary>
public class CombatantView : MonoBehaviour
{
    [Header("Datos")]
    [SerializeField] private CombatantData _data;

    [Header("Turno activo")]
    [Tooltip("Cuánto se adelanta (en unidades) el personaje cuando le toca actuar.")]
    [SerializeField] private float _activeStep = 0.25f;
    [Tooltip("Respiración del personaje activo: cuánto se estira en alto (0,03 = 3 %).")]
    [SerializeField] private float _activeBreath = 0.035f;
    [Tooltip("Respiraciones por segundo del personaje activo.")]
    [SerializeField] private float _breathSpeed = 1.4f;
    [Tooltip("Qué tan rápido entra y sale el estado de turno activo.")]
    [SerializeField] private float _activeBlendSpeed = 6f;

    [Header("Objetivo bajo el mouse")]
    [Tooltip("Cuánto crece el objetivo válido al latir (0,06 = 6 %).")]
    [SerializeField] private float _hoverPulse = 0.06f;
    [Tooltip("Latidos por segundo.")]
    [SerializeField] private float _hoverPulseSpeed = 2.5f;

    [Header("Golpe recibido")]
    [Tooltip("Distancia (en unidades) del retroceso por código.")]
    [SerializeField] private float _knockback = 0.35f;
    [Tooltip("Duración del retroceso.")]
    [SerializeField] private float _knockbackTime = 0.35f;
    [Tooltip("Si el rig tiene clip de daño, el retroceso por código se multiplica por esto.")]
    [SerializeField, Range(0f, 1f)] private float _knockbackWithClip = 0.35f;
    [Tooltip("Sacudida lateral rápida que acompaña al retroceso (unidades).")]
    [SerializeField] private float _jitter = 0.05f;

    [Header("Muerte")]
    [Tooltip("Duración del desvanecido y hundimiento.")]
    [SerializeField] private float _deathTime = 0.9f;
    [Tooltip("Cuánto se hunde (unidades) al caer.")]
    [SerializeField] private float _deathSink = 0.45f;
    [Tooltip("Cuánto se inclina hacia atrás al caer (grados).")]
    [SerializeField] private float _deathTilt = 7f;
    [Tooltip("Color final del caído; el alfa es cuánto se ve.")]
    [SerializeField] private Color _deathColor = new Color(0.3f, 0.3f, 0.35f, 0.3f);

    private Animator[] _animators;
    private SpriteRenderer[] _renderers;
    private Color[] _colors;
    private Material[] _materials;
    private bool _down;
    private bool _walking;
    private Color _downColor = Color.white;

    // Capas que se suman a la posición y escala de reposo.
    private Vector3 _baseScale = Vector3.one;
    private Quaternion _baseRotation = Quaternion.identity;
    private Vector3 _recoilOffset;
    private Vector3 _deathOffset;
    private float _deathAngle;
    private float _facing = 1f;
    private bool _active;
    private float _activeBlend;
    private bool _hovered;
    private float _hoverBlend;
    private float _hoverClock;
    private bool _scaledLastFrame;
    private bool _tiltedLastFrame;

    private Coroutine _recoilRoutine;
    private Coroutine _flashRoutine;
    private Coroutine _deathRoutine;

    public CombatantData Data => _data;

    /// <summary>Dónde debe estar el personaje; manda sobre lo que graben los clips.</summary>
    public Vector3 Position { get; set; }

    /// <summary>Escala extra de la acción (el avance del atacante la agranda).</summary>
    public float ActionScale { get; set; } = 1f;

    public Animator[] Animators => _animators;
    public bool IsDown => _down;

    private void Awake()
    {
        Position = transform.localPosition;
        _baseScale = transform.localScale;
        _baseRotation = transform.localRotation;
        _animators = UsableAnimators();
        _renderers = GetComponentsInChildren<SpriteRenderer>();
        _colors = new Color[_renderers.Length];
        _materials = new Material[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++)
        {
            _colors[i] = _renderers[i].color;
            _materials[i] = _renderers[i].sharedMaterial;
        }
    }

    private void Start() => PlayIdle();

    // Algunos clips graban la posición de la raíz: se restaura después de animar.
    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        _activeBlend = Mathf.MoveTowards(_activeBlend, _active && !_down ? 1f : 0f, _activeBlendSpeed * dt);
        _hoverBlend = Mathf.MoveTowards(_hoverBlend, _hovered && !_down ? 1f : 0f, 8f * dt);
        if (_hoverBlend > 0f) _hoverClock += dt; else _hoverClock = 0f;

        float step = Mathf.SmoothStep(0f, 1f, _activeBlend);
        Vector3 forward = Vector3.right * (_facing * _activeStep * step);
        transform.localPosition = Position + forward + _recoilOffset + _deathOffset;

        // Respira estirándose en alto y afinándose un poco, desde los pies.
        float breath = Mathf.Sin(Time.time * _breathSpeed * 2f * Mathf.PI) * _activeBreath * step;
        float pulse = 1f + (1f - Mathf.Cos(_hoverClock * _hoverPulseSpeed * 2f * Mathf.PI)) * 0.5f * _hoverPulse * _hoverBlend;
        float s = ActionScale * pulse;
        // Solo se escribe la escala si alguna capa la cambia (o la cambió el cuadro anterior),
        // para no pisar clips que animen la raíz.
        bool scaled = s != 1f || breath != 0f;
        if (scaled || _scaledLastFrame)
            transform.localScale = new Vector3(_baseScale.x * s * (1f - breath * 0.5f), _baseScale.y * s * (1f + breath), _baseScale.z);
        _scaledLastFrame = scaled;

        // Se inclina hacia atrás (contra el lado al que mira) al caer. Algunos ataques giran la raíz:
        // la rotación solo se toca mientras haya inclinación.
        bool tilted = _deathAngle != 0f;
        if (tilted || _tiltedLastFrame)
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, 0f, _deathAngle * _facing);
        _tiltedLastFrame = tilted;
    }

    // Con animators en las partes, el de la raíz usa clips de hueso y giraría todo el personaje.
    private Animator[] UsableAnimators()
    {
        var all = GetComponentsInChildren<Animator>();
        var parts = System.Array.FindAll(all, a => a.transform != transform);
        if (parts.Length == 0) return all;

        foreach (var animator in all)
            if (animator.transform == transform) animator.enabled = false;
        return parts;
    }

    /// <summary>Los animators sin reposo quedan quietos en su pose original.</summary>
    public void PlayIdle()
    {
        _walking = false;
        if (_down) return;
        foreach (var animator in _animators)
        {
            animator.enabled = true;
            if (HasState(animator, _data.idleState)) animator.Play(_data.idleState, 0, 0f);
            else
            {
                animator.Rebind();
                animator.enabled = false;
            }
        }
    }

    public void PlayAction(string state)
    {
        if (_data == null || state != _data.walkState) _walking = false;
        foreach (var animator in _animators)
        {
            if (!HasState(animator, state)) continue;
            animator.enabled = true;
            animator.Play(state, 0, 0f);
        }
    }

    /// <summary>¿El rig tiene clip de caminar? Si no, el nivel lo balancea por código.</summary>
    public bool HasWalk => _data != null && HasAnyState(_data.walkState);

    /// <summary>Caminar o volver al reposo. No reinicia el clip si ya estaba caminando.</summary>
    public void SetWalking(bool walking)
    {
        if (_down || _walking == walking) return;
        if (!walking) { PlayIdle(); return; }
        if (!HasWalk) return;
        PlayAction(_data.walkState);
        _walking = true;
    }

    /// <summary>¿Algún animator del rig tiene este estado?</summary>
    public bool HasAnyState(string state)
    {
        if (_animators == null) return false;
        foreach (var animator in _animators)
            if (HasState(animator, state)) return true;
        return false;
    }

    private static bool HasState(Animator animator, string state)
        => !string.IsNullOrEmpty(state) && animator.runtimeAnimatorController != null
           && animator.HasState(0, Animator.StringToHash(state));

    // ── Lectura del turno ────────────────────────────────────────────────────

    /// <summary>Hacia dónde mira: 1 (derecha, héroes) o -1 (izquierda, enemigos).</summary>
    public void SetFacing(float facing) => _facing = facing < 0f ? -1f : 1f;

    /// <summary>Marca al que actúa: se adelanta y respira.</summary>
    public void SetActive(bool active) => _active = active;

    /// <summary>Late mientras el mouse está encima y es un objetivo válido.</summary>
    public void SetHovered(bool hovered) => _hovered = hovered;

    // ── Impacto ──────────────────────────────────────────────────────────────

    /// <summary>Congela o suelta las animaciones (pausa de impacto). No toca Time.timeScale.</summary>
    public void SetFrozen(bool frozen)
    {
        if (_animators == null) return;
        foreach (var animator in _animators) animator.speed = frozen ? 0f : 1f;
    }

    /// <summary>
    /// Destello: pinta el sprite entero de <paramref name="flash"/> un instante y después se tiñe de
    /// <paramref name="hurtColor"/> y vuelve a su color.
    /// </summary>
    public void FlashHit(Material flash, float flashTime, Color hurtColor, float fadeTime)
    {
        if (_down || !isActiveAndEnabled) return;
        if (_flashRoutine != null) StopCoroutine(_flashRoutine);
        _flashRoutine = StartCoroutine(FlashRoutine(flash, flashTime, hurtColor, fadeTime));
    }

    private IEnumerator FlashRoutine(Material flash, float flashTime, Color hurtColor, float fadeTime)
    {
        if (flash != null)
        {
            foreach (var r in _renderers) r.sharedMaterial = flash;
            Tint(Color.white);
            yield return new WaitForSeconds(flashTime);
            RestoreMaterials();
        }

        for (float t = 0f; t < fadeTime && !_down; t += Time.deltaTime)
        {
            Tint(Color.Lerp(hurtColor, Color.white, t / fadeTime));
            yield return null;
        }
        ResetTint();
        _flashRoutine = null;
    }

    private void RestoreMaterials()
    {
        for (int i = 0; i < _renderers.Length; i++) _renderers[i].sharedMaterial = _materials[i];
    }

    /// <summary>
    /// Reacción al daño: reproduce el estado de daño si el rig lo tiene y retrocede por código
    /// (menos si hay clip). <paramref name="direction"/> 1 empuja a la derecha, -1 a la izquierda, 0 solo sacude.
    /// </summary>
    public void PlayHurt(float direction, float strength = 1f)
    {
        if (_down) return;
        bool hasClip = _data != null && HasAnyState(_data.hurtState);
        if (hasClip)
        {
            PlayAction(_data.hurtState);
            if (isActiveAndEnabled) StartCoroutine(BackToIdleAfter(_data.hurtState));
        }
        Recoil(direction, strength * (hasClip ? _knockbackWithClip : 1f), true);
    }

    // Si el controller no tiene transición de salida, el clip de daño quedaría en su último cuadro.
    private IEnumerator BackToIdleAfter(string state)
    {
        yield return null;
        int hash = Animator.StringToHash(state);
        float length = 0f;
        foreach (var animator in _animators)
        {
            if (!animator.isActiveAndEnabled) continue;
            var info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.shortNameHash == hash) length = Mathf.Max(length, info.length);
        }
        if (length <= 0f) yield break;
        yield return new WaitForSeconds(length);

        if (_down) yield break;
        foreach (var animator in _animators)
            if (animator.isActiveAndEnabled && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash)
            {
                PlayIdle();
                yield break;
            }
    }

    /// <summary>Esquiva: un paso atrás sin sacudida ni clip de daño.</summary>
    public void Dodge(float direction) => Recoil(direction, 0.6f, false);

    private void Recoil(float direction, float strength, bool jitter)
    {
        if (!isActiveAndEnabled) return;
        if (_recoilRoutine != null) StopCoroutine(_recoilRoutine);
        _recoilRoutine = StartCoroutine(RecoilRoutine(direction, strength, jitter));
    }

    private IEnumerator RecoilRoutine(float direction, float strength, bool jitter)
    {
        float duration = Mathf.Max(0.01f, _knockbackTime * Mathf.Lerp(1f, 1.4f, Mathf.Clamp01(strength - 1f)));
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            float x = direction * _knockback * strength * CombatFeel.Recoil(k);
            if (jitter) x += Mathf.Sin(t * 70f) * _jitter * strength * (1f - k);
            _recoilOffset = new Vector3(x, 0f, 0f);
            yield return null;
        }
        _recoilOffset = Vector3.zero;
        _recoilRoutine = null;
    }

    // ── Caída ────────────────────────────────────────────────────────────────

    public void SetDown(bool down)
    {
        if (_down == down) return;
        _down = down;
        _walking = false;
        _hovered = false;
        _active = false;
        if (_deathRoutine != null) StopCoroutine(_deathRoutine);
        _deathRoutine = null;

        if (down)
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = null;
            RestoreMaterials();

            bool hasClip = _data != null && HasAnyState(_data.deathState);
            if (hasClip) PlayAction(_data.deathState);
            else foreach (var animator in _animators) animator.enabled = false;

            // Desactivado (por ejemplo, al cargar una partida): directo a la pose final.
            if (isActiveAndEnabled && _deathTime > 0f) _deathRoutine = StartCoroutine(DeathRoutine());
            else ApplyDeath(1f);
            return;
        }

        foreach (var animator in _animators) animator.speed = 1f;
        ApplyDeath(0f);
        PlayIdle();
    }

    private IEnumerator DeathRoutine()
    {
        // Un instante quieto, para que se lea el golpe final antes de caer.
        yield return new WaitForSeconds(0.12f);
        for (float t = 0f; t < _deathTime; t += Time.deltaTime)
        {
            ApplyDeath(t / _deathTime);
            yield return null;
        }
        ApplyDeath(1f);
        _deathRoutine = null;
    }

    // 0 = de pie y con su color; 1 = hundido, inclinado y desvanecido.
    private void ApplyDeath(float k)
    {
        float sink = k * k;                                   // empieza lento y se hunde de golpe
        float fade = Mathf.SmoothStep(0f, 1f, k);
        _deathOffset = Vector3.down * (_deathSink * sink);
        _deathAngle = _deathTilt * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.5f));
        _downColor = Color.Lerp(Color.white, _deathColor, fade);
        ResetTint();
    }

    public void SetVisible(bool visible)
    {
        foreach (var r in _renderers) r.enabled = visible;
    }

    public void Tint(Color color)
    {
        for (int i = 0; i < _renderers.Length; i++) _renderers[i].color = _colors[i] * color;
    }

    public void ResetTint() => Tint(_down ? _downColor : Color.white);

    public Bounds WorldBounds()
    {
        var bounds = _renderers[0].bounds;
        foreach (var r in _renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}
