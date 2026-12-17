using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Le da vida al menú principal: entrada animada, fondo que respira y sigue un poco al mouse,
/// niebla, brasas que suben, luz de la puerta de la cripta que titila y un rombo que marca el botón activo.
/// Todo se arma por código al entrar al menú; el arte sale de la escena (fondo, logo y botones).
/// </summary>
public class MenuPrincipalVivo : MonoBehaviour
{
    [Header("Referencias (las arma Herramientas → Integrar arte)")]
    [SerializeField] private RectTransform _fondo;
    [SerializeField] private RectTransform _logo;
    [SerializeField] private RectTransform[] _botones;
    [SerializeField] private TMP_Text _pie;

    [Header("Entrada")]
    [SerializeField] private float _fundidoNegro = 1.2f;
    [SerializeField] private float _demoraLogo = 0.35f;
    [SerializeField] private float _demoraBotones = 0.9f;
    [Tooltip("Separación entre la entrada de un botón y el siguiente.")]
    [SerializeField] private float _escalonBotones = 0.1f;

    [Header("Fondo")]
    [Tooltip("Cuánto se agranda el fondo para que el movimiento no muestre bordes.")]
    [SerializeField] private float _zoomBase = 1.06f;
    [Tooltip("Cuánto sigue al mouse, en píxeles de 1080p.")]
    [SerializeField] private float _parallaxMouse = 18f;

    [Header("Ambiente")]
    [SerializeField] private int _brasas = 36;
    [SerializeField] private Color _colorBrasa = new Color(1f, 0.55f, 0.2f, 1f);
    [Tooltip("Centro de la puerta de la cripta en el fondo (píxeles de 1920×1080, desde arriba a la izquierda).")]
    [SerializeField] private Vector2 _puerta = new Vector2(1356f, 750f);
    [SerializeField] private Vector2 _luna = new Vector2(1560f, 188f);

    private const float W = 1920f, H = 1080f;
    private RectTransform _capaAmbiente, _rombos;
    private Image _negro, _luzPuerta, _halo;
    private readonly List<Image> _nieblas = new List<Image>();
    private readonly List<(RectTransform rt, Image im, float vel, float fase, float vida)> _chispas = new List<(RectTransform, Image, float, float, float)>();
    private CanvasGroup[] _gruposBotones;
    private Vector2[] _posBotones;
    private CanvasGroup _grupoLogo;
    private Vector2 _posLogo;
    private RectTransform _botonActivo;
    private Vector2 _mouseSuave;
    private bool _armado;
    private static Sprite _punto, _niebla, _vineta, _rombo;

    private void OnEnable()
    {
        if (!_armado) Armar();
        StopAllCoroutines();
        StartCoroutine(Entrada());
    }

    // ------------------------------------------------------------------ armado
    private void Armar()
    {
        _armado = true;
        var panel = (RectTransform)transform;
        CrearSprites();

        // El ambiente va entre el fondo y el logo.
        _capaAmbiente = Capa("Ambiente", panel);
        _capaAmbiente.SetSiblingIndex(_fondo != null ? _fondo.GetSiblingIndex() + 1 : 0);

        _halo = Imagen("Halo_Luna", _capaAmbiente, _punto, new Color(0.85f, 0.88f, 1f, 0.18f));
        Ubicar(_halo.rectTransform, _luna, new Vector2(420f, 420f));
        _luzPuerta = Imagen("Luz_Puerta", _capaAmbiente, _punto, new Color(1f, 0.5f, 0.18f, 0.35f));
        Ubicar(_luzPuerta.rectTransform, _puerta, new Vector2(420f, 520f));

        for (int i = 0; i < 2; i++)
        {
            var n = Imagen("Niebla_" + i, _capaAmbiente, _niebla, new Color(0.7f, 0.75f, 0.85f, i == 0 ? 0.1f : 0.07f));
            var rt = n.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(W * 2f, i == 0 ? 330f : 460f);
            rt.anchoredPosition = new Vector2(0f, i == 0 ? -30f : 80f);
            _nieblas.Add(n);
        }

        for (int i = 0; i < _brasas; i++)
        {
            var im = Imagen("Brasa", _capaAmbiente, _punto, _colorBrasa);
            float tam = Random.Range(5f, 13f);
            im.rectTransform.anchorMin = im.rectTransform.anchorMax = Vector2.zero;
            im.rectTransform.sizeDelta = new Vector2(tam, tam);
            _chispas.Add((im.rectTransform, im, Random.Range(35f, 90f), Random.Range(0f, 10f), Random.value));
        }

        var vineta = Imagen("Vineta", _capaAmbiente, _vineta, new Color(0f, 0f, 0f, 0.85f));
        Estirar(vineta.rectTransform);

        // Rombos a los costados del botón activo.
        _rombos = Capa("Selector", panel);
        _rombos.anchorMin = _rombos.anchorMax = new Vector2(0.5f, 0.5f);
        foreach (float lado in new[] { -1f, 1f })
        {
            var r = Imagen(lado < 0 ? "Rombo_Izq" : "Rombo_Der", _rombos, _rombo, new Color(0.86f, 0.55f, 0.3f, 1f));
            r.rectTransform.sizeDelta = new Vector2(26f, 26f);
            r.rectTransform.anchoredPosition = new Vector2(lado * 300f, 0f);
        }
        _rombos.gameObject.SetActive(false);

        // Negro de la entrada, encima de todo y sin bloquear clics.
        _negro = Imagen("Negro_Entrada", panel, null, Color.black);
        Estirar(_negro.rectTransform);
        _negro.transform.SetAsLastSibling();

        if (_logo != null)
        {
            _grupoLogo = Grupo(_logo.gameObject);
            _posLogo = _logo.anchoredPosition;
        }
        _gruposBotones = new CanvasGroup[_botones.Length];
        _posBotones = new Vector2[_botones.Length];
        for (int i = 0; i < _botones.Length; i++)
        {
            if (_botones[i] == null) continue;
            _gruposBotones[i] = Grupo(_botones[i].gameObject);
            _posBotones[i] = _botones[i].anchoredPosition;
        }
    }

    // ------------------------------------------------------------------ entrada
    private IEnumerator Entrada()
    {
        _botonActivo = null;
        _rombos.gameObject.SetActive(false);
        _negro.color = Color.black;
        if (_grupoLogo != null) _grupoLogo.alpha = 0f;
        for (int i = 0; i < _gruposBotones.Length; i++)
            if (_gruposBotones[i] != null) { _gruposBotones[i].alpha = 0f; _gruposBotones[i].interactable = false; }
        if (_pie != null) _pie.alpha = 0f;

        float total = Mathf.Max(_fundidoNegro, _demoraBotones + _escalonBotones * _botones.Length + 0.6f);
        for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
        {
            _negro.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t / _fundidoNegro));

            if (_grupoLogo != null)
            {
                float k = Mathf.Clamp01((t - _demoraLogo) / 0.9f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                _grupoLogo.alpha = e;
                _logo.anchoredPosition = _posLogo + Vector2.up * (24f * (1f - e));
                _logo.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, e);
            }

            for (int i = 0; i < _botones.Length; i++)
            {
                if (_gruposBotones[i] == null) continue;
                float k = Mathf.Clamp01((t - _demoraBotones - i * _escalonBotones) / 0.45f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                _gruposBotones[i].alpha = e;
                _botones[i].anchoredPosition = _posBotones[i] + Vector2.left * (70f * (1f - e));
            }
            if (_pie != null) _pie.alpha = Mathf.Clamp01((t - _demoraBotones - 0.5f) / 0.8f) * 0.8f;
            yield return null;
        }

        _negro.color = Color.clear;
        if (_grupoLogo != null) { _grupoLogo.alpha = 1f; _logo.anchoredPosition = _posLogo; _logo.localScale = Vector3.one; }
        for (int i = 0; i < _botones.Length; i++)
        {
            if (_gruposBotones[i] == null) continue;
            _gruposBotones[i].alpha = 1f;
            _gruposBotones[i].interactable = true;
            _botones[i].anchoredPosition = _posBotones[i];
        }
    }

    // ------------------------------------------------------------------ cada cuadro
    private void Update()
    {
        if (!_armado) return;
        float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;

        // Fondo: respira despacio y se corre un poco hacia el lado contrario del mouse.
        Vector2 mouse = Vector2.zero;
        var m = UnityEngine.InputSystem.Mouse.current;
        if (m != null && Screen.width > 0)
        {
            Vector2 p = m.position.ReadValue();
            mouse = new Vector2(p.x / Screen.width - 0.5f, p.y / Screen.height - 0.5f) * 2f;
        }
        _mouseSuave = Vector2.Lerp(_mouseSuave, mouse, 1f - Mathf.Exp(-3f * dt));
        if (_fondo != null)
        {
            _fondo.localScale = Vector3.one * (_zoomBase + 0.015f * Mathf.Sin(t * 0.25f));
            _fondo.anchoredPosition = -_mouseSuave * _parallaxMouse;
        }
        if (_capaAmbiente != null) _capaAmbiente.anchoredPosition = -_mouseSuave * (_parallaxMouse * 0.5f);
        if (_logo != null && _grupoLogo != null && _grupoLogo.alpha >= 1f)
            _logo.anchoredPosition = _posLogo + _mouseSuave * (_parallaxMouse * 0.35f);

        // Luz de la puerta: titila como una antorcha (dos senos y ruido).
        float llama = 0.75f + 0.15f * Mathf.Sin(t * 7.3f) + 0.1f * Mathf.Sin(t * 13.1f + 1.3f) + 0.1f * (Mathf.PerlinNoise(t * 3f, 0.5f) - 0.5f);
        _luzPuerta.color = new Color(1f, 0.5f, 0.18f, 0.32f * llama);
        _halo.color = new Color(0.85f, 0.88f, 1f, 0.15f + 0.04f * Mathf.Sin(t * 0.8f));

        // Niebla: dos bandas que se corren a distinta velocidad y se repiten.
        for (int i = 0; i < _nieblas.Count; i++)
        {
            var rt = _nieblas[i].rectTransform;
            float vel = i == 0 ? 22f : -14f;
            float x = Mathf.Repeat(t * vel, W);
            rt.anchoredPosition = new Vector2(-x, rt.anchoredPosition.y);
        }

        // Brasas: suben desde la puerta y el piso, se mecen y se apagan.
        for (int i = 0; i < _chispas.Count; i++)
        {
            var c = _chispas[i];
            float vida = c.vida + dt * c.vel / 600f;
            if (vida >= 1f || c.rt.anchoredPosition == Vector2.zero)
            {
                vida = 0f;
                bool dePuerta = Random.value < 0.6f;
                Vector2 desde = dePuerta ? _puerta + new Vector2(Random.Range(-120f, 120f), Random.Range(-60f, 120f))
                                         : new Vector2(Random.Range(0f, W), H - Random.Range(0f, 120f));
                c.rt.anchoredPosition = Pixel(desde);
            }
            Vector2 pos = c.rt.anchoredPosition;
            pos += new Vector2(Mathf.Sin(t * 1.7f + c.fase) * 18f * dt, c.vel * dt);
            c.rt.anchoredPosition = pos;
            float a = Mathf.Sin(vida * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 9f + c.fase));
            c.im.color = new Color(_colorBrasa.r, _colorBrasa.g, _colorBrasa.b, Mathf.Clamp01(a));
            _chispas[i] = (c.rt, c.im, c.vel, c.fase, vida);
        }

        ActualizarSelector(t, dt);
    }

    // El rombo va al botón bajo el mouse (o al elegido con teclado) y se desliza hasta ahí.
    private void ActualizarSelector(float t, float dt)
    {
        // Primero el botón que avisó que tiene el mouse encima (sirve también para la demo grabada).
        RectTransform activo = BotonEpico.Activo != null && BotonEpico.Activo.isActiveAndEnabled && BotonEpico.Activo.transform.IsChildOf(transform) ? BotonEpico.Activo.Rect : null;
        var canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var m = UnityEngine.InputSystem.Mouse.current;
        foreach (var b in _botones)
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            var boton = b.GetComponent<Button>();
            if (boton != null && !boton.interactable) continue;
            if (activo == null && m != null && RectTransformUtility.RectangleContainsScreenPoint(b, m.position.ReadValue(), cam)) activo = b;
        }
        if (activo == null && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            foreach (var b in _botones)
                if (b != null && b.gameObject == EventSystem.current.currentSelectedGameObject) activo = b;

        if (activo == null) { _rombos.gameObject.SetActive(false); _botonActivo = null; return; }

        Vector3 destino = _rombos.parent.InverseTransformPoint(activo.TransformPoint(activo.rect.center));
        if (_botonActivo == null) _rombos.localPosition = destino;
        _botonActivo = activo;
        _rombos.gameObject.SetActive(true);
        _rombos.localPosition = Vector3.Lerp(_rombos.localPosition, destino, 1f - Mathf.Exp(-14f * dt));
        float separacion = activo.rect.width / 2f + 26f + 5f * Mathf.Sin(t * 4f);
        for (int i = 0; i < _rombos.childCount; i++)
        {
            var r = (RectTransform)_rombos.GetChild(i);
            float lado = i == 0 ? -1f : 1f;
            r.anchoredPosition = new Vector2(lado * separacion, 0f);
            r.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    // ------------------------------------------------------------------ ayudas
    private static RectTransform Capa(string nombre, RectTransform padre)
    {
        var rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        Estirar(rt);
        return rt;
    }

    private static Image Imagen(string nombre, RectTransform padre, Sprite sprite, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var im = go.GetComponent<Image>();
        im.sprite = sprite;
        im.color = color;
        im.raycastTarget = false;
        return im;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // Píxel del fondo (desde arriba a la izquierda) a posición anclada abajo a la izquierda de la capa.
    // El fondo está agrandado desde el centro: se compensa para que la luz caiga justo sobre la puerta.
    private Vector2 Pixel(Vector2 p)
    {
        var c = new Vector2(W / 2f, H / 2f);
        var q = c + (p - c) * _zoomBase;
        return new Vector2(q.x, H - q.y);
    }

    private void Ubicar(RectTransform rt, Vector2 pixel, Vector2 tam)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = tam;
        rt.anchoredPosition = Pixel(pixel);
    }

    private static CanvasGroup Grupo(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        if (g == null) g = go.AddComponent<CanvasGroup>();
        return g;
    }

    // Texturas chicas hechas por código: punto suave, niebla, viñeta y rombo.
    private static void CrearSprites()
    {
        if (_punto != null) return;
        _punto = Sprite.Create(Textura(64, 64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
        }), new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));

        _niebla = Sprite.Create(Textura(512, 128, (u, v) =>
        {
            // Ruido que se repite a lo ancho y se apaga arriba y abajo.
            // Período de media textura: la imagen mide dos pantallas y se corre de a una.
            float a = Mathf.Sin(u * Mathf.PI * 4f), b = Mathf.Cos(u * Mathf.PI * 4f);
            float n = Mathf.PerlinNoise(3f + a * 1.6f, 3f + b * 1.6f + v * 2.2f) * 0.7f
                    + Mathf.PerlinNoise(10f + a * 4f, 10f + b * 4f + v * 5f) * 0.3f;
            float borde = Mathf.Sin(v * Mathf.PI);
            return Mathf.Clamp01((n - 0.3f) * 1.8f) * borde;
        }, TextureWrapMode.Repeat), new Rect(0, 0, 512, 128), new Vector2(0f, 0f));

        _vineta = Sprite.Create(Textura(256, 256, (u, v) =>
        {
            float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
            float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d));
        }), new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f));

        _rombo = Sprite.Create(Textura(32, 32, (u, v) =>
        {
            float d = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f;
            return d < 0.72f ? 1f : Mathf.Clamp01((1f - d) / 0.28f) * 0.6f;
        }), new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
    }

    private static Texture2D Textura(int w, int h, System.Func<float, float, float> alfa, TextureWrapMode wrap = TextureWrapMode.Clamp)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(255f * alfa((x + 0.5f) / w, (y + 0.5f) / h)));
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }
}
