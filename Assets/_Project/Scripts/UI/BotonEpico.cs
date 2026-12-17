using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Botón del menú principal con más presencia: texto dorado con degradado, halo de fuego detrás de la placa,
/// un destello que cruza la placa al pasar el mouse, chispas que suben del borde y un golpe al apretar.
/// Todo se arma por código sobre el botón del kit; no cambia su arte ni su lógica.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class BotonEpico : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler
{
    [Header("Texto")]
    [SerializeField] private Color _oroClaro = new Color(1f, 0.93f, 0.74f);
    [SerializeField] private Color _oroOscuro = new Color(0.86f, 0.58f, 0.3f);
    [Tooltip("Separación de letras en reposo y con el mouse encima.")]
    [SerializeField] private Vector2 _espaciado = new Vector2(3f, 9f);

    [Header("Encima")]
    [SerializeField] private Color _colorHalo = new Color(1f, 0.42f, 0.12f, 0.55f);
    [SerializeField] private float _escalaEncima = 1.04f;
    [SerializeField] private float _duracionDestello = 0.55f;
    [SerializeField] private int _chispas = 10;

    /// <summary>El último botón con el mouse encima o elegido con teclado (lo usa el selector del menú).</summary>
    public static BotonEpico Activo { get; private set; }

    private RectTransform _rt;
    private TMP_Text _texto;
    private Button _boton;
    private Image _halo, _destello;
    private RectTransform _mascara;
    private CanvasGroup _grupoPadre;
    private float _encima, _destelloT = 1f, _golpe;
    private bool _hover;
    private readonly List<(RectTransform rt, Image im, float vel, float vida, float fase)> _particulas = new List<(RectTransform, Image, float, float, float)>();
    private static Sprite _punto, _barra;

    public RectTransform Rect => _rt;

    private void Awake()
    {
        _rt = (RectTransform)transform;
        _boton = GetComponent<Button>();
        _texto = GetComponentInChildren<TMP_Text>(true);
        Sprites();

        // Halo: hermano anterior del botón, así queda detrás de la placa.
        _halo = new GameObject(name + "_Halo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        _halo.transform.SetParent(_rt.parent, false);
        _halo.transform.SetSiblingIndex(_rt.GetSiblingIndex());
        _halo.sprite = _punto;
        _halo.raycastTarget = false;
        _halo.color = Color.clear;

        // Destello: una franja de luz que cruza la placa, recortada al botón.
        _mascara = new GameObject("Destello", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        _mascara.SetParent(_rt, false);
        _mascara.anchorMin = Vector2.zero;
        _mascara.anchorMax = Vector2.one;
        _mascara.offsetMin = new Vector2(14f, 12f);
        _mascara.offsetMax = new Vector2(-14f, -12f);
        if (_texto != null) _mascara.SetSiblingIndex(_texto.transform.GetSiblingIndex());
        _destello = new GameObject("Franja", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        _destello.transform.SetParent(_mascara, false);
        _destello.sprite = _barra;
        _destello.raycastTarget = false;
        _destello.color = new Color(1f, 0.9f, 0.7f, 0f);
        var d = _destello.rectTransform;
        d.anchorMin = new Vector2(0f, -0.5f);
        d.anchorMax = new Vector2(0f, 1.5f);
        d.sizeDelta = new Vector2(90f, 0f);
        d.localRotation = Quaternion.Euler(0f, 0f, -20f);

        // Texto dorado con degradado de arriba hacia abajo.
        if (_texto != null)
        {
            _texto.enableVertexGradient = true;
            _texto.color = Color.white;
            _texto.colorGradient = new VertexGradient(_oroClaro, _oroClaro, _oroOscuro, _oroOscuro);
            _texto.characterSpacing = _espaciado.x;
        }

        for (int i = 0; i < _chispas; i++)
        {
            var im = new GameObject("Chispa", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            im.transform.SetParent(_rt, false);
            im.sprite = _punto;
            im.raycastTarget = false;
            im.color = Color.clear;
            var r = im.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            float t = Random.Range(4f, 9f);
            r.sizeDelta = new Vector2(t, t);
            _particulas.Add((r, im, Random.Range(50f, 110f), Random.value, Random.Range(0f, 10f)));
        }
    }

    private void OnEnable()
    {
        _encima = 0f;
        _hover = false;
        _grupoPadre = GetComponent<CanvasGroup>();
        if (_halo != null) _halo.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (Activo == this) Activo = null;
        if (_halo != null) _halo.gameObject.SetActive(false);
        _rt.localScale = Vector3.one;
    }

    private bool Usable => _boton == null || _boton.interactable;

    public void OnPointerEnter(PointerEventData e) => Encender(true);
    public void OnPointerExit(PointerEventData e) => Encender(false);
    public void OnSelect(BaseEventData e) => Encender(true);
    public void OnDeselect(BaseEventData e) => Encender(false);
    public void OnPointerDown(PointerEventData e) { if (Usable) _golpe = 1f; }

    private void Encender(bool on)
    {
        if (on && !Usable) return;
        if (on && !_hover) _destelloT = 0f;
        _hover = on;
        if (on) Activo = this;
        else if (Activo == this) Activo = null;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
        _encima = Mathf.MoveTowards(_encima, _hover && Usable ? 1f : 0f, dt * 6f);
        float e = Mathf.SmoothStep(0f, 1f, _encima);
        float alfaPadre = _grupoPadre != null ? _grupoPadre.alpha : 1f;

        // Halo que late detrás de la placa, como brasas.
        var h = _halo.rectTransform;
        h.anchorMin = _rt.anchorMin;
        h.anchorMax = _rt.anchorMax;
        h.pivot = _rt.pivot;
        h.anchoredPosition = _rt.anchoredPosition;
        h.sizeDelta = _rt.sizeDelta + new Vector2(_rt.rect.width * 0.35f, _rt.rect.height * 1.6f) * (0.85f + 0.15f * e);
        float latido = 0.85f + 0.15f * Mathf.Sin(t * 5f);
        _halo.color = new Color(_colorHalo.r, _colorHalo.g, _colorHalo.b, _colorHalo.a * e * latido * alfaPadre);

        // Escala: se agranda un poco encima y da un golpe al apretar.
        _golpe = Mathf.MoveTowards(_golpe, 0f, dt * 5f);
        float escala = Mathf.Lerp(1f, _escalaEncima, e) - 0.05f * Mathf.Sin(_golpe * Mathf.PI);
        _rt.localScale = Vector3.one * escala;

        // Texto: se abre y se aclara.
        if (_texto != null)
        {
            _texto.characterSpacing = Mathf.Lerp(_espaciado.x, _espaciado.y, e);
            Color arriba = Color.Lerp(_oroClaro, Color.white, e * 0.6f);
            Color abajo = Color.Lerp(_oroOscuro, new Color(1f, 0.7f, 0.35f), e);
            if (!Usable) { arriba *= 0.55f; abajo *= 0.55f; arriba.a = abajo.a = 1f; }
            _texto.colorGradient = new VertexGradient(arriba, arriba, abajo, abajo);
        }

        // Destello que cruza la placa una vez por cada entrada del mouse.
        _destelloT = Mathf.Min(1f, _destelloT + dt / _duracionDestello);
        float ancho = _mascara.rect.width + 200f;
        _destello.rectTransform.anchoredPosition = new Vector2(-100f + ancho * _destelloT, 0f);
        _destello.color = new Color(1f, 0.9f, 0.7f, 0.35f * Mathf.Sin(_destelloT * Mathf.PI));

        // Chispas que suben del borde de arriba mientras el mouse está encima.
        float mitad = _rt.rect.width * 0.45f;
        for (int i = 0; i < _particulas.Count; i++)
        {
            var p = _particulas[i];
            float vida = p.vida + dt * p.vel / 90f;
            if (vida >= 1f)
            {
                vida = 0f;
                p.rt.anchoredPosition = new Vector2(Random.Range(-mitad, mitad), Random.Range(-6f, 4f));
            }
            p.rt.anchoredPosition += new Vector2(Mathf.Sin(t * 3f + p.fase) * 14f * dt, p.vel * dt);
            float a = Mathf.Sin(vida * Mathf.PI) * e * alfaPadre;
            p.im.color = new Color(1f, 0.6f, 0.22f, a);
            _particulas[i] = (p.rt, p.im, p.vel, vida, p.fase);
        }
    }

    private static void Sprites()
    {
        if (_punto != null) return;
        _punto = Sprite.Create(Tex(64, 64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
        }), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
        _barra = Sprite.Create(Tex(32, 4, (u, v) => Mathf.Pow(Mathf.Sin(u * Mathf.PI), 2f)), new Rect(0, 0, 32, 4), new Vector2(0.5f, 0.5f));
    }

    private static Texture2D Tex(int w, int h, System.Func<float, float, float> alfa)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(255f * alfa((x + 0.5f) / w, (y + 0.5f) / h)));
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
