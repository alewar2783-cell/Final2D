using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Transición al entrar y salir de una sala de pelea (como en Darkest Dungeon): la pantalla se oscurece,
/// el fondo pasa a ser el de la sala de la zona y vuelve a aclararse. Al terminar la pelea, el camino inverso.
/// Los fondos de sala son provisorios hasta que haya arte propio.
/// </summary>
public class RoomTransition : MonoBehaviour
{
    [Header("Fondo de la sala (uno por zona: Bosque, Bosque Profundo, Cripta)")]
    [SerializeField] private Sprite[] _roomSprites;
    [Tooltip("Oscurece el fondo para que los personajes se lean.")]
    [SerializeField] private Color _roomTint = new Color(0.62f, 0.62f, 0.62f, 1f);
    [Tooltip("Orden de dibujo: arriba del recorrido (hasta 129) y abajo de los personajes (300).")]
    [SerializeField] private int _roomSortingOrder = 130;

    [Tooltip("Cuánto se agranda el fondo de más para que nunca se vean los bordes.")]
    [SerializeField] private float _coverMargin = 1.25f;

    [Header("Tiempos (segundos)")]
    [SerializeField] private float _fadeOut = 0.4f;
    [SerializeField] private float _hold = 0.25f;
    [SerializeField] private float _fadeIn = 0.5f;

    private Camera _camera;
    private SpriteRenderer _room;
    private CanvasGroup _fade;

    /// <summary>¿Se está viendo el fondo de sala?</summary>
    public bool InRoom => _room != null && _room.gameObject.activeSelf;

    private void Awake()
    {
        BuildFade();
        BuildRoom();
    }

    // Capa negra propia, por encima de todo el HUD.
    private void BuildFade()
    {
        var canvasObject = new GameObject("TransicionSala", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        _fade = canvasObject.AddComponent<CanvasGroup>();
        _fade.alpha = 0f;
        _fade.blocksRaycasts = false;
        _fade.interactable = false;

        var imageObject = new GameObject("Negro", typeof(RectTransform));
        imageObject.transform.SetParent(canvasObject.transform, false);
        var image = imageObject.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void BuildRoom()
    {
        var go = new GameObject("FondoSala");
        go.transform.SetParent(transform, false);
        _room = go.AddComponent<SpriteRenderer>();
        _room.sortingOrder = _roomSortingOrder;
        _room.color = _roomTint;
        go.SetActive(false);
    }

    /// <summary>Oscurece, cambia al fondo de sala de la zona y aclara. <paramref name="whileDark"/> corre con la pantalla negra.</summary>
    public IEnumerator Enter(int zone, System.Action whileDark = null)
    {
        yield return FadeTo(1f, _fadeOut);
        PlaceRoom(zone);
        whileDark?.Invoke();
        yield return new WaitForSeconds(_hold);
        yield return FadeTo(0f, _fadeIn);
    }

    /// <summary>Oscurece, vuelve al recorrido y aclara. <paramref name="whileDark"/> corre con la pantalla negra.</summary>
    public IEnumerator Leave(System.Action whileDark = null)
    {
        yield return FadeTo(1f, _fadeOut);
        if (_room != null) _room.gameObject.SetActive(false);
        whileDark?.Invoke();
        yield return new WaitForSeconds(_hold);
        yield return FadeTo(0f, _fadeIn);
    }

    /// <summary>Corta cualquier fundido y deja todo como en el recorrido (por si se pausa o se reinicia).</summary>
    public void ResetNow()
    {
        StopAllCoroutines();
        if (_fade != null) _fade.alpha = 0f;
        if (_room != null) _room.gameObject.SetActive(false);
    }

    // El fondo cubre lo que ve la cámara, sin deformarse.
    private void PlaceRoom(int zone)
    {
        if (_roomSprites == null || _roomSprites.Length == 0 || _room == null) return;
        var sprite = _roomSprites[Mathf.Clamp(zone, 0, _roomSprites.Length - 1)];
        if (sprite == null) return;

        if (_camera == null) _camera = Camera.main;
        float height = _camera.orthographicSize * 2f;
        float width = height * _camera.aspect;
        Vector2 size = sprite.bounds.size;
        float scale = Mathf.Max(width / size.x, height / size.y) * _coverMargin;

        _room.sprite = sprite;
        _room.transform.localScale = Vector3.one * scale;
        _room.transform.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, 0f);
        _room.gameObject.SetActive(true);
    }

    private IEnumerator FadeTo(float target, float seconds)
    {
        float start = _fade.alpha;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            _fade.alpha = Mathf.Lerp(start, target, t / seconds);
            yield return null;
        }
        _fade.alpha = target;
    }
}
