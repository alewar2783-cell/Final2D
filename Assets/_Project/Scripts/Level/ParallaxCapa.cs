using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Una capa del fondo de una zona con parallax. Se repite lo justo para cubrir lo que ve la cámara,
/// alternando copias normales y en espejo para que los bordes siempre empalmen (los PNG no son continuos),
/// y su contenido se desplaza a otra velocidad que el mundo. Al cruzar el borde de la zona se funde
/// con la capa de la zona siguiente en lugar de cortarse en seco.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxCapa : MonoBehaviour
{
    [Header("Profundidad")]
    [Tooltip("0 = se mueve con el mundo (el piso donde están los objetos). 1 = queda fija a la cámara (lo más lejano). Negativo = se mueve más rápido que el mundo (lo que está delante).")]
    [SerializeField] private float _factor;

    [Header("Zona (en x del mundo)")]
    [SerializeField] private float _desde;
    [SerializeField] private float _hasta = 40f;
    [Tooltip("Ancho del fundido con la zona vecina, en unidades del mundo.")]
    [SerializeField] private float _fundido = 8f;
    [Tooltip("Capa opaca (el cielo): no se desvanece al salir; la tapa la de la zona siguiente al entrar.")]
    [SerializeField] private bool _opaca;
    [Tooltip("Primera o última zona: no se funde en ese borde.")]
    [SerializeField] private bool _sinFundidoAlEntrar, _sinFundidoAlSalir;

    private SpriteRenderer _sr;
    private Camera _camara;
    private float _anchoTile;
    private Color _color;
    private readonly List<SpriteRenderer> _copias = new List<SpriteRenderer>();

    public void Configurar(float factor, float desde, float hasta, float fundido, bool opaca, bool primera, bool ultima)
    {
        _factor = factor;
        _desde = desde;
        _hasta = hasta;
        _fundido = fundido;
        _opaca = opaca;
        _sinFundidoAlEntrar = primera;
        _sinFundidoAlSalir = ultima;
    }

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _color = _sr.color;
    }

    private void Start()
    {
        _camara = Camera.main;
        if (_sr.sprite == null) return;
        _anchoTile = _sr.sprite.bounds.size.x * transform.lossyScale.x;
        // El renderer propio queda como molde (sprite, orden, material); dibujan las copias.
        _sr.enabled = false;
    }

    private SpriteRenderer Copia(int i)
    {
        while (_copias.Count <= i)
        {
            var go = new GameObject("Copia_" + _copias.Count);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = _sr.sprite;
            r.sharedMaterial = _sr.sharedMaterial;
            r.sortingLayerID = _sr.sortingLayerID;
            r.sortingOrder = _sr.sortingOrder;
            r.drawMode = SpriteDrawMode.Simple;
            _copias.Add(r);
        }
        return _copias[i];
    }

    private void LateUpdate()
    {
        if (_camara == null || _anchoTile <= 0f) return;
        float camX = _camara.transform.position.x;

        float alfa = _color.a * Visibilidad(camX);
        if (alfa <= 0.001f)
        {
            foreach (var c in _copias) c.enabled = false;
            return;
        }

        // Cuánto se ve a la profundidad de la capa (la cámara es en perspectiva).
        float distancia = Mathf.Abs(transform.position.z - _camara.transform.position.z);
        float alto = _camara.orthographic ? _camara.orthographicSize * 2f
            : 2f * distancia * Mathf.Tan(_camara.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float anchoVisto = alto * _camara.aspect;

        // El dibujo se corre factor * camX: con 1 acompaña a la cámara, con 0 queda quieto en el mundo.
        float origen = camX * _factor;
        int primero = Mathf.FloorToInt((camX - anchoVisto / 2f - origen) / _anchoTile) - 1;
        int ultimo = Mathf.FloorToInt((camX + anchoVisto / 2f - origen) / _anchoTile) + 1;
        var color = new Color(_color.r, _color.g, _color.b, alfa);
        int n = 0;
        for (int k = primero; k <= ultimo; k++, n++)
        {
            var c = Copia(n);
            c.enabled = true;
            c.color = color;
            // Una sí y una no en espejo: el borde derecho de una copia toca el borde derecho de la siguiente.
            c.flipX = (k & 1) != 0;
            c.transform.position = new Vector3(origen + (k + 0.5f) * _anchoTile, transform.position.y, transform.position.z);
        }
        for (int i = n; i < _copias.Count; i++) _copias[i].enabled = false;
    }

    // 1 dentro de la zona; en los bordes, fundido suave con la zona vecina.
    private float Visibilidad(float camX)
    {
        float m = _fundido / 2f;
        float entrada = _sinFundidoAlEntrar ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_desde - m, _desde + m, camX));
        // Lo opaco espera a que la zona siguiente ya lo tape del todo para irse.
        float salida = _sinFundidoAlSalir ? 1f
            : _opaca ? (camX < _hasta + m ? 1f : 0f)
            : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_hasta - m, _hasta + m, camX));
        return Mathf.Min(entrada, salida);
    }
}
