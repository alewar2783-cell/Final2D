using UnityEngine;

/// <summary>Parte visible de un combatiente: animaciones, tinte y posición en pantalla.</summary>
public class CombatantView : MonoBehaviour
{
    [Header("Datos")]
    [SerializeField] private CombatantData _data;

    private Animator[] _animators;
    private SpriteRenderer[] _renderers;
    private Color[] _colors;
    private bool _down;

    public CombatantData Data => _data;

    /// <summary>Dónde debe estar el personaje; manda sobre lo que graben los clips.</summary>
    public Vector3 Position { get; set; }
    public Animator[] Animators => _animators;

    private void Awake()
    {
        Position = transform.localPosition;
        _animators = UsableAnimators();
        _renderers = GetComponentsInChildren<SpriteRenderer>();
        _colors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++) _colors[i] = _renderers[i].color;
    }

    private void Start() => PlayIdle();

    // Algunos clips graban la posición de la raíz: se restaura después de animar.
    private void LateUpdate() => transform.localPosition = Position;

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
        foreach (var animator in _animators)
        {
            if (!HasState(animator, state)) continue;
            animator.enabled = true;
            animator.Play(state, 0, 0f);
        }
    }

    private static bool HasState(Animator animator, string state)
        => !string.IsNullOrEmpty(state) && animator.runtimeAnimatorController != null
           && animator.HasState(0, Animator.StringToHash(state));

    public void SetDown(bool down)
    {
        if (_down == down) return;
        _down = down;
        foreach (var animator in _animators) animator.enabled = !down;
        ResetTint();
        if (!down) PlayIdle();
    }

    public void SetVisible(bool visible)
    {
        foreach (var r in _renderers) r.enabled = visible;
    }

    public void Tint(Color color)
    {
        for (int i = 0; i < _renderers.Length; i++) _renderers[i].color = _colors[i] * color;
    }

    public void ResetTint() => Tint(_down ? new Color(0.25f, 0.25f, 0.25f, 0.7f) : Color.white);

    public Bounds WorldBounds()
    {
        var bounds = _renderers[0].bounds;
        foreach (var r in _renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}
