using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ventana de tutorial por páginas. Siempre se abre en la primera.</summary>
public class UI_Tutorial : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private TMP_Text _body;
    [SerializeField] private TMP_Text _pageLabel;
    [SerializeField] private Button _previous;
    [SerializeField] private Button _next;

    [Header("Contenido")]
    [Tooltip("Un texto por página.")]
    [SerializeField, TextArea] private string[] _pages =
    {
        "Movete con A y D o con las flechas. Usá E o clic para interactuar.",
        "El combate es por rondas. Elegí una habilidad (1 a 6) y después un objetivo.",
        "La antorcha baja al avanzar: con poca luz los enemigos pegan más. Los cofres y la fogata la recargan."
    };

    private int _page;

    private void Awake()
    {
        if (_previous != null) _previous.onClick.AddListener(Previous);
        if (_next != null) _next.onClick.AddListener(Next);
    }

    private void OnEnable() => Show(0);

    public static int ClampPage(int page, int count) => Mathf.Clamp(page, 0, Mathf.Max(0, count - 1));

    public void Next() => Show(_page + 1);

    public void Previous() => Show(_page - 1);

    private void Show(int page)
    {
        _page = ClampPage(page, _pages.Length);

        if (_body != null && _pages.Length > 0) _body.text = _pages[_page];
        if (_pageLabel != null) _pageLabel.text = $"{_page + 1}/{_pages.Length}";
        if (_previous != null) _previous.interactable = _page > 0;
        if (_next != null) _next.interactable = _page < _pages.Length - 1;
    }
}
