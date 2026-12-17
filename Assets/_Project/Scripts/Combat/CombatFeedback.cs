using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Efectos de un golpe: fondo oscuro, avance, pausa de impacto, destello, temblor y números.</summary>
public class CombatFeedback : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Camera _camera;
    [SerializeField] private RectTransform _numberParent;
    [Tooltip("Material del destello. Vacío: se crea con el shader Resources/FlashSprite.")]
    [SerializeField] private Material _flashMaterial;

    [Header("Fondo oscuro")]
    [Tooltip("Orden de dibujo del fondo oscuro: debajo de los personajes y sobre el escenario.")]
    [SerializeField] private int _dimSortingOrder = 200;
    [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.6f;
    [SerializeField, Range(0f, 1f)] private float _critDimAlpha = 0.78f;

    [Header("Avance del atacante")]
    [Tooltip("Cuánto retrocede antes de lanzarse (píxeles de 1080p).")]
    [SerializeField] private float _windupPixels = 25f;
    [SerializeField] private float _windupTime = 0.09f;
    [Tooltip("Cuánto avanza hacia el objetivo (píxeles de 1080p).")]
    [SerializeField] private float _lungePixels = 110f;
    [SerializeField] private float _lungeTime = 0.11f;
    [Tooltip("En un crítico avanza esto más.")]
    [SerializeField] private float _critLungeMultiplier = 1.35f;
    [Tooltip("Cuánto se agranda al avanzar.")]
    [SerializeField] private float _lungeScale = 1.1f;
    [Tooltip("Segundo del clip en que pega: ahí se congela todo. Los clips de ataque pegan a los 0,35 s.")]
    [SerializeField] private float _impactTime = 0.35f;
    [Tooltip("Cuánto se queda adelante después del impacto antes de volver.")]
    [SerializeField] private float _holdAfterImpact = 0.4f;
    [SerializeField] private float _returnTime = 0.22f;

    [Header("Pausa de impacto (sin tocar Time.timeScale)")]
    [Tooltip("Cuánto se congelan atacante y objetivos al pegar.")]
    [SerializeField] private float _hitStop = 0.09f;
    [SerializeField] private float _critHitStopMultiplier = 2f;
    [Tooltip("Pausa extra si el golpe mata.")]
    [SerializeField] private float _killHitStopBonus = 0.06f;

    [Header("Destello y tinte")]
    [SerializeField] private float _flashTime = 0.07f;
    [SerializeField] private float _critFlashTime = 0.12f;
    [SerializeField] private Color _hurtColor = new Color(1f, 0.25f, 0.25f);
    [SerializeField] private Color _healColor = new Color(0.45f, 1f, 0.45f);
    [Tooltip("Cuánto tarda el tinte rojo en volver al color normal.")]
    [SerializeField] private float _tintFadeTime = 0.3f;

    [Header("Retroceso del objetivo")]
    [SerializeField] private float _critKnockbackMultiplier = 1.6f;

    [Header("Temblor de cámara (trauma 0 a 1)")]
    [Tooltip("Temblor de un golpe que casi no hace daño.")]
    [SerializeField, Range(0f, 1f)] private float _shakeMin = 0.25f;
    [Tooltip("Temblor de un golpe que quita un tercio de la vida o más.")]
    [SerializeField, Range(0f, 1f)] private float _shakeMax = 0.65f;
    [SerializeField, Range(0f, 1f)] private float _critShakeBonus = 0.25f;
    [SerializeField, Range(0f, 1f)] private float _killShakeBonus = 0.15f;

    [Header("Números flotantes")]
    [Tooltip("Tipografía de los números (Cinzel). Vacío: la de TextMesh Pro por defecto.")]
    [SerializeField] private TMP_FontAsset _numberFont;
    [Tooltip("Material de la tipografía con contorno grueso y sombra.")]
    [SerializeField] private Material _numberMaterial;
    [Tooltip("Cuánto se aclara la parte de arriba de cada letra (degradado vertical).")]
    [SerializeField, Range(0f, 1f)] private float _numberShine = 0.5f;
    [Tooltip("Inclinación máxima al azar, en grados.")]
    [SerializeField] private float _numberTilt = 7f;
    [SerializeField] private float _numberSize = 64f;
    [SerializeField] private float _critNumberSize = 104f;
    [SerializeField] private Color _damageColor = new Color(1f, 0.9f, 0.25f);
    [SerializeField] private Color _critColor = new Color(1f, 0.38f, 0.08f);
    [SerializeField] private Color _missColor = new Color(0.7f, 0.7f, 0.7f);
    [Tooltip("Texto que acompaña al número en un crítico.")]
    [SerializeField] private string _critLabel = "¡CRÍTICO!";
    [SerializeField] private float _numberLife = 1.1f;
    [Tooltip("Altura del salto (unidades del canvas).")]
    [SerializeField] private float _numberJump = 110f;
    [Tooltip("Desvío lateral durante el salto.")]
    [SerializeField] private float _numberDrift = 30f;
    [Tooltip("Altura a lo largo de la vida (0 a 1): sube rápido, pasa el pico y baja un poco.")]
    [SerializeField] private AnimationCurve _numberHeight = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.8f));
    [Tooltip("Escala a lo largo de la vida: arranca grande y se asienta en 1.")]
    [SerializeField] private AnimationCurve _numberScale = new AnimationCurve(
        new Keyframe(0f, 2.2f), new Keyframe(0.12f, 0.92f), new Keyframe(0.22f, 1f), new Keyframe(1f, 0.9f));
    [Tooltip("Separación vertical entre números que salen sobre el mismo personaje.")]
    [SerializeField] private float _stackSpacing = 58f;
    [Tooltip("Separación lateral entre números apilados.")]
    [SerializeField] private float _stackSideSpacing = 45f;

    private SpriteRenderer _dim;
    private readonly Dictionary<CombatantView, HashSet<int>> _slots = new Dictionary<CombatantView, HashSet<int>>();

    private void Awake()
    {
        var texture = Texture2D.whiteTexture;
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);

        _dim = new GameObject("Fondo_Oscuro").AddComponent<SpriteRenderer>();
        _dim.sprite = sprite;
        _dim.sortingOrder = _dimSortingOrder;
        _dim.transform.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, 0f);
        _dim.transform.localScale = new Vector3(100f, 100f, 1f);
        _dim.color = Color.clear;

        if (_flashMaterial == null)
        {
            var shader = Resources.Load<Shader>("FlashSprite");
            if (shader != null) _flashMaterial = new Material(shader) { name = "Destello (runtime)" };
            else Debug.LogWarning("[CombatFeedback] Falta Resources/FlashSprite.shader: el destello será solo rojo.");
        }
    }

    public IEnumerator Play(CombatantView actor, IReadOnlyList<CombatantView> targets, IReadOnlyList<Hit> hits,
        string animationState, CombatHUD hud)
    {
        // El fondo oscuro acompaña a la cámara por el nivel.
        _dim.transform.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, 0f);
        Vector3 startPosition = actor.Position;
        Vector3 center = actor.WorldBounds().center;

        bool crit = false, kill = false, anyDamage = false;
        float trauma = 0f;
        foreach (var hit in hits)
        {
            crit |= hit.Crit && hit.Damage > 0;
            bool died = hit.Damage > 0 && !hit.Target.IsAlive;
            kill |= died;
            anyDamage |= hit.Damage > 0;
            trauma = Mathf.Max(trauma, CombatFeel.ShakeTrauma(hit.Damage, hit.Target.Stats.maxHp, hit.Crit, died,
                _shakeMin, _shakeMax, _critShakeBonus, _killShakeBonus));
        }

        // Los héroes avanzan a la derecha y los enemigos a la izquierda.
        float direction = targets.Count > 0 && targets[0].WorldBounds().center.x < center.x ? -1f : 1f;
        bool onlySelf = true;
        foreach (var target in targets) onlySelf &= target == actor;
        float depth = Mathf.Abs(center.z - _camera.transform.position.z);
        // Píxeles de la resolución de referencia: no depende del tamaño de la ventana.
        float unitsPerPixel = 2f * depth * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
        float lunge = onlySelf ? 0f : _lungePixels * (crit ? _critLungeMultiplier : 1f);
        Vector3 offset = Vector3.right * (direction * lunge * unitsPerPixel);
        Vector3 back = Vector3.right * (onlySelf ? 0f : -direction * _windupPixels * unitsPerPixel);

        // Se agranda alrededor del centro del dibujo, no del pivote.
        float endScale = _lungeScale;
        Vector3 endPosition = center + (startPosition - center) * endScale + offset;
        Vector3 windupPosition = startPosition + back;
        float dim = crit ? _critDimAlpha : _dimAlpha;

        // Anticipación: toma impulso hacia atrás y se lanza.
        actor.PlayAction(animationState);
        yield return Move(actor, startPosition, windupPosition, 1f, 1f, 0f, dim * 0.5f, _windupTime, false);
        yield return Move(actor, windupPosition, endPosition, 1f, endScale, dim * 0.5f, dim, _lungeTime, true);
        float wait = _impactTime - _windupTime - _lungeTime;
        if (wait > 0f) yield return new WaitForSeconds(wait);

        // Impacto: todo se congela un instante mientras destella.
        actor.SetFrozen(true);
        foreach (var target in targets) target.SetFrozen(true);

        for (int i = 0; i < hits.Count; i++)
        {
            ShowHit(targets[i], hits[i], hud);
            if (hits[i].Damage > 0)
                targets[i].FlashHit(_flashMaterial, hits[i].Crit ? _critFlashTime : _flashTime, _hurtColor, _tintFadeTime);
            else if (hits[i].Healed > 0)
                targets[i].FlashHit(null, 0f, _healColor, _tintFadeTime * 1.5f);
        }
        if (CameraShake.Instance != null && trauma > 0f) CameraShake.Instance.AddTrauma(trauma);

        float stop = CombatFeel.HitStop(anyDamage, crit, kill, _hitStop, _critHitStopMultiplier, _killHitStopBonus);
        if (stop > 0f) yield return new WaitForSeconds(stop);

        actor.SetFrozen(false);
        foreach (var target in targets) target.SetFrozen(false);

        // Reacción: el golpeado retrocede (y anima «Danio» si lo tiene); el que esquiva se corre.
        for (int i = 0; i < hits.Count; i++)
        {
            if (targets[i] == actor) continue;
            float push = Mathf.Sign(targets[i].WorldBounds().center.x - center.x);
            if (hits[i].Damage > 0) targets[i].PlayHurt(push, hits[i].Crit ? _critKnockbackMultiplier : 1f);
            else if (hits[i].Missed) targets[i].Dodge(push);
        }

        yield return new WaitForSeconds(_holdAfterImpact);
        yield return Move(actor, endPosition, startPosition, endScale, 1f, dim, 0f, _returnTime, false);
        actor.PlayIdle();
        for (int i = 0; i < hits.Count; i++)
            if (targets[i] != actor && hits[i].Target.IsAlive) targets[i].PlayIdle();
    }

    private IEnumerator Move(CombatantView actor, Vector3 from, Vector3 to, float scaleFrom, float scaleTo,
        float dimFrom, float dimTo, float duration, bool snappy)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float u = t / duration;
            // Rápido al salir y frena al llegar (avance) o suave en los dos extremos (resto).
            float k = snappy ? 1f - (1f - u) * (1f - u) * (1f - u) : Mathf.SmoothStep(0f, 1f, u);
            actor.Position = Vector3.Lerp(from, to, k);
            actor.ActionScale = Mathf.Lerp(scaleFrom, scaleTo, k);
            _dim.color = new Color(0f, 0f, 0f, Mathf.Lerp(dimFrom, dimTo, k));
            yield return null;
        }
        actor.Position = to;
        actor.ActionScale = scaleTo;
        _dim.color = new Color(0f, 0f, 0f, dimTo);
    }

    private void ShowHit(CombatantView target, Hit hit, CombatHUD hud)
    {
        if (hit.Missed) ShowNumber(target, hud, "Fallo", _missColor, _numberSize * 0.8f);
        else if (hit.Damage > 0 && hit.Crit)
        {
            ShowNumber(target, hud, hit.Damage.ToString(), _critColor, _critNumberSize);
            ShowNumber(target, hud, _critLabel, _critColor, _numberSize * 0.7f);
        }
        else if (hit.Damage > 0) ShowNumber(target, hud, hit.Damage.ToString(), _damageColor, _numberSize);
        else if (hit.Healed > 0) ShowNumber(target, hud, "+" + hit.Healed, Color.green, _numberSize);

        if (hit.Resisted) ShowNumber(target, hud, "Resiste", new Color(0.65f, 0.8f, 1f), _numberSize * 0.7f);
    }

    public void ShowNumber(CombatantView target, CombatHUD hud, string text, Color color, float size)
    {
        if (!_slots.TryGetValue(target, out var used)) _slots[target] = used = new HashSet<int>();
        int slot = CombatFeel.FirstFreeSlot(used);
        used.Add(slot);

        var label = new GameObject("Numero", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(_numberParent, false);
        Vector2 origin = hud.CanvasPosition(target, _camera) + CombatFeel.SlotOffset(slot, _stackSpacing, _stackSideSpacing);
        label.rectTransform.anchoredPosition = origin;
        label.rectTransform.sizeDelta = new Vector2(400f, 120f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = size;
        if (_numberFont != null)
        {
            label.font = _numberFont;
            if (_numberMaterial != null)
            {
                // Copia propia para que el brillo tenga el color del golpe; se destruye con el número.
                label.fontSharedMaterial = new Material(_numberMaterial) { name = "Numero (runtime)" };
                label.fontSharedMaterial.SetColor("_GlowColor", new Color(color.r, color.g, color.b, 0.45f));
            }
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 2f;
        }
        else
        {
            label.fontStyle = FontStyles.Bold;
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color32(0, 0, 0, 220);
        }
        // Degradado: arriba más claro, abajo el color pleno y un poco más oscuro, como metal al rojo.
        label.color = Color.white;
        label.enableVertexGradient = true;
        Color top = Color.Lerp(color, Color.white, _numberShine);
        Color bottom = new Color(color.r * 0.8f, color.g * 0.7f, color.b * 0.7f, color.a);
        label.colorGradient = new VertexGradient(top, top, bottom, bottom);
        label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-_numberTilt, _numberTilt));
        label.raycastTarget = false;
        label.text = text;

        // Los apilados se desvían hacia su lado; el primero, hacia uno al azar.
        float side = slot == 0 ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(CombatFeel.SlotOffset(slot, 0f, 1f).x);
        StartCoroutine(Float(label, origin, side, () => used.Remove(slot)));
    }

    private IEnumerator Float(TMP_Text label, Vector2 origin, float side, System.Action release)
    {
        float life = Mathf.Max(0.1f, _numberLife);
        for (float t = 0f; t < life && label != null; t += Time.deltaTime)
        {
            float k = t / life;
            float drift = side * _numberDrift * (1f - (1f - k) * (1f - k));
            label.rectTransform.anchoredPosition = origin + new Vector2(drift, _numberHeight.Evaluate(k) * _numberJump);
            label.rectTransform.localScale = Vector3.one * _numberScale.Evaluate(k);
            label.alpha = Mathf.Clamp01((1f - k) / 0.35f);
            // El lugar de la pila se libera antes de que termine de desvanecerse.
            if (k > 0.6f && release != null) { release(); release = null; }
            yield return null;
        }
        release?.Invoke();
        if (label != null)
        {
            if (_numberMaterial != null && label.fontSharedMaterial != _numberMaterial) Destroy(label.fontSharedMaterial);
            Destroy(label.gameObject);
        }
    }
}
