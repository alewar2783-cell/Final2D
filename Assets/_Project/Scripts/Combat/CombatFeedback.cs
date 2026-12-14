using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Efectos de un golpe: fondo oscuro, avance, pausa de impacto, temblor y números.</summary>
public class CombatFeedback : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Camera _camera;
    [SerializeField] private RectTransform _numberParent;

    [Header("Ajustes")]
    [Tooltip("Orden de dibujo del fondo oscuro: debajo de los personajes y sobre el escenario.")]
    [SerializeField] private int _dimSortingOrder = 200;
    [SerializeField, Range(0f, 1f)] private float _dimAlpha = 0.6f;
    [SerializeField] private float _lungePixels = 90f;
    [SerializeField] private float _hitPause = 0.08f;

    private SpriteRenderer _dim;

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
    }

    public IEnumerator Play(CombatantView actor, IReadOnlyList<CombatantView> targets, IReadOnlyList<Hit> hits,
        string animationState, CombatHUD hud)
    {
        Transform body = actor.transform;
        // El fondo oscuro acompaña a la cámara por el nivel.
        _dim.transform.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, 0f);
        Vector3 startPosition = actor.Position;
        Vector3 startScale = body.localScale;
        Vector3 center = actor.WorldBounds().center;

        // Los héroes avanzan a la derecha y los enemigos a la izquierda.
        float direction = targets.Count > 0 && targets[0].WorldBounds().center.x < center.x ? -1f : 1f;
        bool onlySelf = targets.Count == 1 && targets[0] == actor;
        float depth = Mathf.Abs(center.z - _camera.transform.position.z);
        // Píxeles de la resolución de referencia: no depende del tamaño de la ventana.
        float unitsPerPixel = 2f * depth * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
        Vector3 offset = Vector3.right * (onlySelf ? 0f : direction * _lungePixels * unitsPerPixel);

        // Se agranda alrededor del centro del dibujo, no del pivote.
        Vector3 endScale = startScale * 1.1f;
        Vector3 endPosition = center + (startPosition - center) * 1.1f + offset;

        actor.PlayAction(animationState);
        yield return Move(actor, startPosition, endPosition, startScale, endScale, 0f, _dimAlpha, 0.15f);
        yield return new WaitForSeconds(0.2f);

        foreach (var animator in actor.Animators) animator.speed = 0f;
        bool crit = false;
        for (int i = 0; i < hits.Count; i++)
        {
            ShowHit(targets[i], hits[i], hud);
            crit |= hits[i].Crit;
            if (hits[i].Damage > 0) targets[i].Tint(Color.red);
        }
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.3f, crit ? 1f : 0.6f);
        yield return new WaitForSeconds(_hitPause);
        foreach (var animator in actor.Animators) animator.speed = 1f;

        yield return new WaitForSeconds(0.35f);
        foreach (var target in targets) target.ResetTint();
        yield return Move(actor, endPosition, startPosition, endScale, startScale, _dimAlpha, 0f, 0.2f);
        actor.PlayIdle();
    }

    private IEnumerator Move(CombatantView actor, Vector3 from, Vector3 to, Vector3 scaleFrom, Vector3 scaleTo,
        float dimFrom, float dimTo, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            actor.Position = Vector3.Lerp(from, to, k);
            actor.transform.localScale = Vector3.Lerp(scaleFrom, scaleTo, k);
            _dim.color = new Color(0f, 0f, 0f, Mathf.Lerp(dimFrom, dimTo, k));
            yield return null;
        }
        actor.Position = to;
        actor.transform.localScale = scaleTo;
        _dim.color = new Color(0f, 0f, 0f, dimTo);
    }

    private void ShowHit(CombatantView target, Hit hit, CombatHUD hud)
    {
        if (hit.Missed) ShowNumber(target, hud, "Fallo", Color.gray, 44f);
        else if (hit.Damage > 0) ShowNumber(target, hud, hit.Damage.ToString(), hit.Crit ? Color.red : Color.yellow, hit.Crit ? 80f : 56f);
        else if (hit.Healed > 0) ShowNumber(target, hud, "+" + hit.Healed, Color.green, 56f);
    }

    public void ShowNumber(CombatantView target, CombatHUD hud, string text, Color color, float size)
    {
        var label = new GameObject("Numero", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(_numberParent, false);
        label.rectTransform.anchoredPosition = hud.CanvasPosition(target, _camera);
        label.rectTransform.sizeDelta = new Vector2(300f, 100f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.fontSize = size;
        label.color = color;
        label.raycastTarget = false;
        label.text = text;
        StartCoroutine(Float(label));
    }

    private static IEnumerator Float(TMP_Text label)
    {
        const float life = 0.9f;
        for (float t = 0f; t < life && label != null; t += Time.deltaTime)
        {
            label.rectTransform.anchoredPosition += Vector2.up * (90f * Time.deltaTime);
            label.alpha = Mathf.Clamp01((life - t) / (life * 0.5f));
            yield return null;
        }
        if (label != null) Destroy(label.gameObject);
    }
}
