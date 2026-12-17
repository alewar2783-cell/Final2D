using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Pantalla de la pelea: habilidades, vidas, turno y selección de objetivo.</summary>
public class CombatHUD : MonoBehaviour
{
    [Header("Habilidades")]
    [SerializeField] private Button[] _skillButtons;

    [Header("Ficha del que actúa")]
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _hp;
    [SerializeField] private TMP_Text _stats;
    [SerializeField] private TMP_Text _info;
    [SerializeField] private TMP_Text _round;

    [Header("Sobre cada personaje (héroes y después enemigos)")]
    [SerializeField] private RectTransform[] _bars;
    [SerializeField] private RectTransform[] _barFills;
    [SerializeField] private TMP_Text[] _barTexts;
    [SerializeField] private Button[] _targets;
    [SerializeField] private RectTransform _turnMarker;

    // Todo lo de abajo es opcional: si no está asignado, el HUD funciona como antes.
    [Header("Panel de abajo (arte del HUD)")]
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private RectTransform _hpFill;
    [SerializeField] private TMP_Text _status;
    [Tooltip("Daño, Precisión, Crítico, Protección y Velocidad, en ese orden.")]
    [SerializeField] private TMP_Text[] _statValues;
    [SerializeField] private TMP_Text _abilityName;
    [SerializeField] private TMP_Text _abilityTarget;
    [SerializeField] private Image _targetPortrait;
    [SerializeField] private Image[] _skillIcons;
    [SerializeField] private GameObject[] _skillSelected;
    [Tooltip("Arte que solo se ve en las peleas (placa de ronda, caja de estadísticas).")]
    [SerializeField] private GameObject[] _combatOnly;

    [Header("Aros bajo los personajes")]
    [Tooltip("Un aro por zona de clic: se ve cuando el personaje es un objetivo válido.")]
    [SerializeField] private GameObject[] _targetRings;
    [Tooltip("Cuánto más ancho que el personaje es el aro del turno.")]
    [SerializeField] private float _ringWidth = 1.15f;
    [Tooltip("Distancia de la barra de vida debajo de los pies, en píxeles del canvas.")]
    [SerializeField] private float _barGap = 14f;
    [Tooltip("Altura mínima de las barras de vida sobre el borde inferior, en píxeles del canvas (para que no tapen el panel). 0 = sin límite.")]
    [SerializeField] private float _barMinY = 0f;

    [Header("Ayuda emergente de estados")]
    [Tooltip("Ancho máximo del recuadro, en píxeles del canvas.")]
    [SerializeField] private float _tooltipMaxWidth = 520f;
    [SerializeField] private float _tooltipFontSize = 26f;

    private Combatant _actor;
    private Ability _selectedAbility;
    private Combatant _inspected;
    private bool _awaitingInput;
    private bool _fighting;
    private TargetHoverRelay[] _skillRelays;
    private RectTransform _tooltip;
    private TMP_Text _tooltipText;

    private readonly List<Combatant> _combatants = new List<Combatant>();
    private readonly List<CombatantView> _views = new List<CombatantView>();
    private readonly List<Bounds> _bounds = new List<Bounds>();
    private Camera _camera;
    private Vector3 _screen;
    private int _turnIndex = -1;

    public event Action<int> SkillChosen;
    public event Action<Combatant> TargetChosen;

    /// <summary>El mouse entró (true) o salió (false) de la zona de un personaje.</summary>
    public event Action<Combatant, bool> TargetHovered;

    private TargetHoverRelay[] _hoverRelays;
    private RectTransform _ringLayer;
    private CanvasGroup _turnMarkerGroup;

    private void Awake()
    {
        MoveRingsBehindHud();
        for (int i = 0; i < _skillButtons.Length; i++)
        {
            int index = i;
            _skillButtons[i].onClick.AddListener(() => SkillChosen?.Invoke(index));
        }

        // Pasar el mouse por una habilidad (o hacer clic en una en recarga) muestra qué hace y cuánto falta.
        _skillRelays = new TargetHoverRelay[_skillButtons.Length];
        for (int i = 0; i < _skillButtons.Length; i++)
        {
            int index = i;
            var relay = _skillButtons[i].GetComponent<TargetHoverRelay>();
            if (relay == null) relay = _skillButtons[i].gameObject.AddComponent<TargetHoverRelay>();
            relay.Hovered += on => { if (on) ShowSkillInfo(index); else RestoreInfo(); };
            relay.Clicked += () => { if (!_skillButtons[index].interactable) ShowSkillInfo(index); };
            _skillRelays[i] = relay;
        }
        BuildTooltip();

        _hoverRelays = new TargetHoverRelay[_targets.Length];
        for (int i = 0; i < _targets.Length; i++)
        {
            int index = i;
            _targets[i].onClick.AddListener(() =>
            {
                if (index < _combatants.Count) TargetChosen?.Invoke(_combatants[index]);
            });

            // Se agrega por código si la zona de clic no lo tiene.
            var relay = _targets[i].GetComponent<TargetHoverRelay>();
            if (relay == null) relay = _targets[i].gameObject.AddComponent<TargetHoverRelay>();
            relay.Hovered += on =>
            {
                if (index >= _combatants.Count) return;
                ShowTarget(on ? index : -1);
                TargetHovered?.Invoke(_combatants[index], on);
            };
            _hoverRelays[i] = relay;
        }
    }

    // Los aros del piso se dibujaban encima del panel de abajo y de las barras. Pasan a una capa propia,
    // primera del panel de juego: quedan detrás de todo el arte del HUD y siguen a su zona de clic por código.
    private void MoveRingsBehindHud()
    {
        var parent = transform.parent as RectTransform;
        if (parent == null || _targetRings == null || _targetRings.Length == 0) return;
        _ringLayer = new GameObject("Aros_Piso", typeof(RectTransform)).GetComponent<RectTransform>();
        _ringLayer.SetParent(parent, false);
        _ringLayer.anchorMin = Vector2.zero;
        _ringLayer.anchorMax = Vector2.one;
        _ringLayer.offsetMin = _ringLayer.offsetMax = Vector2.zero;
        _ringLayer.SetAsFirstSibling();
        foreach (var ring in _targetRings)
        {
            if (ring == null) continue;
            var rt = (RectTransform)ring.transform;
            rt.SetParent(_ringLayer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }
        if (_turnMarker != null)
        {
            _turnMarker.SetParent(_ringLayer, false);
            _turnMarker.anchorMin = _turnMarker.anchorMax = new Vector2(0.5f, 0.5f);
            _turnMarkerGroup = _turnMarker.GetComponent<CanvasGroup>();
            if (_turnMarkerGroup == null) _turnMarkerGroup = _turnMarker.gameObject.AddComponent<CanvasGroup>();
            _turnMarkerGroup.blocksRaycasts = false;
        }
    }

    // Punto bajo los pies de una zona de clic, en el espacio de la capa de aros.
    private Vector3 Feet(RectTransform target)
    {
        Vector3 world = target.TransformPoint(new Vector3(target.rect.center.x, target.rect.yMin, 0f));
        return _ringLayer.InverseTransformPoint(world);
    }

    private void PlaceRings()
    {
        if (_ringLayer == null) return;
        for (int i = 0; i < _targetRings.Length && i < _targets.Length; i++)
        {
            if (_targetRings[i] == null || !_targetRings[i].activeSelf) continue;
            // Antes era hijo de la zona de clic y se apagaba con ella.
            if (!_targets[i].gameObject.activeInHierarchy) { _targetRings[i].SetActive(false); continue; }
            var target = (RectTransform)_targets[i].transform;
            var rt = (RectTransform)_targetRings[i].transform;
            rt.localPosition = Feet(target);
            rt.sizeDelta = new Vector2(target.rect.width * 1.16f, rt.sizeDelta.y);
        }
    }

    /// <summary>Muestra u oculta todo lo que es propio de la pelea.</summary>
    public void SetFighting(bool fighting)
    {
        _fighting = fighting;
        if (!fighting) { _awaitingInput = false; _inspected = null; _selectedAbility = null; HideTooltip(); }
        foreach (var button in _skillButtons) button.gameObject.SetActive(fighting);
        foreach (var item in new Component[] { _name, _hp, _stats, _info, _round })
            item.gameObject.SetActive(fighting);
        foreach (var item in new Component[] { _portrait, _subtitle, _hpFill, _status, _abilityName, _abilityTarget, _targetPortrait })
            if (item != null) SetPanelPart(item, fighting);
        if (_statValues != null) foreach (var t in _statValues) if (t != null) t.gameObject.SetActive(fighting);
        if (_hpFill != null && _hpFill.parent != null) _hpFill.parent.gameObject.SetActive(fighting);
        if (_combatOnly != null) foreach (var go in _combatOnly) if (go != null) go.SetActive(fighting);

        if (fighting) return;
        foreach (var bar in _bars) bar.gameObject.SetActive(false);
        foreach (var target in _targets) target.gameObject.SetActive(false);
        if (_targetRings != null) foreach (var ring in _targetRings) if (ring != null) ring.SetActive(false);
        _turnMarker.gameObject.SetActive(false);
        _camera = null;
        _turnIndex = -1;
        _actor = null;
    }

    // El retrato del objetivo solo se prende cuando hay un objetivo con retrato.
    private static void SetPanelPart(Component item, bool on)
    {
        if (item is Image image && item != null && image.sprite == null) on = false;
        item.gameObject.SetActive(on);
    }

    private CombatantData DataOf(Combatant c)
    {
        int i = _combatants.IndexOf(c);
        return i >= 0 && i < _views.Count && _views[i] != null ? _views[i].Data : null;
    }

    private void ShowTarget(int index)
    {
        if (_targetPortrait == null && _abilityTarget == null) return;
        var c = index >= 0 && index < _combatants.Count ? _combatants[index] : null;
        bool valid = c != null && _targets[index].interactable;
        if (_abilityTarget != null) _abilityTarget.text = valid ? $"Objetivo: {c.Name}" : string.Empty;
        if (_targetPortrait != null)
        {
            var sprite = valid ? DataOf(c)?.portrait : null;
            _targetPortrait.sprite = sprite;
            _targetPortrait.gameObject.SetActive(sprite != null);
        }
    }

    /// <summary>Texto corto de qué hace una habilidad, para el bloque de información.</summary>
    public static string Describe(Ability a, bool withCooldown = true)
    {
        string target = a.target switch
        {
            TargetKind.OneEnemy => "un enemigo",
            TargetKind.AllEnemies => "todos los enemigos",
            TargetKind.OneAlly => "un aliado",
            TargetKind.AllAllies => "todo el grupo",
            _ => "sí mismo",
        };
        var parts = new List<string>();
        if (a.IsHostile && a.damageMultiplier > 0.01f) parts.Add($"Daño a {target}" + (Math.Abs(a.damageMultiplier - 1f) > 0.01f ? $" (x{a.damageMultiplier:0.##})" : string.Empty));
        string effect = a.effect switch
        {
            EffectKind.Poison => $"Veneno {a.amount} por {a.duration} turnos",
            EffectKind.Stun => "Aturde",
            EffectKind.Buff => $"+{a.amount}% de daño por {a.duration} rondas",
            EffectKind.Guard => "Guardia: recibe los golpes del grupo",
            EffectKind.Mark => $"Marca la presa por {a.duration} rondas",
            EffectKind.Heal => $"Cura {a.amount} a {target}",
            _ => null,
        };
        if (effect != null) parts.Add(effect);
        if (a.accuracyModifier != 0) parts.Add($"Precisión {(a.accuracyModifier > 0 ? "+" : "")}{a.accuracyModifier}");
        if (withCooldown) parts.Add(a.cooldown > 0 ? $"Recarga {a.cooldown}" : "Sin recarga");
        return string.Join("  ·  ", parts);
    }

    /// <summary>Coloca barras y zonas de clic sobre cada personaje.</summary>
    public void Bind(IReadOnlyList<CombatantView> views, IReadOnlyList<Combatant> combatants, Camera camera)
    {
        _views.Clear();
        _views.AddRange(views);
        _combatants.Clear();
        _combatants.AddRange(combatants);

        // Se guardan en el mundo, en reposo, para poder reubicar si cambia la ventana.
        _camera = camera;
        _bounds.Clear();
        foreach (var view in _views) _bounds.Add(view.WorldBounds());

        Layout();
        Highlight(null);
    }

    // Ancho, alto y escala del canvas: cambia al alternar pantalla completa.
    private Vector3 ScreenKey =>
        new Vector3(Screen.width, Screen.height, GetComponentInParent<Canvas>().rootCanvas.scaleFactor);

    private void LateUpdate()
    {
        if (_camera != null && ScreenKey != _screen) Layout();
        PlaceRings();
        // El aro del turno respira apenas: se nota de quién es el turno sin tapar nada.
        if (_turnMarkerGroup != null && _turnMarker.gameObject.activeSelf)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            _turnMarkerGroup.alpha = Mathf.Lerp(0.7f, 1f, k);
            _turnMarker.localScale = Vector3.one * Mathf.Lerp(0.97f, 1.03f, k);
        }
    }

    private void Layout()
    {
        _screen = ScreenKey;
        for (int i = 0; i < _targets.Length; i++)
        {
            bool used = i < _views.Count;
            _targets[i].gameObject.SetActive(used);
            _bars[i].gameObject.SetActive(used);
            if (!used) continue;

            Rect rect = ScreenRect(_bounds[i], _camera);
            var target = (RectTransform)_targets[i].transform;
            Place(target, rect.center);
            target.sizeDelta = ToCanvas(rect.size);
            float minY = _barMinY * GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
            Place(_bars[i], new Vector2(rect.center.x, Mathf.Max(rect.yMin, minY)));
            _bars[i].anchoredPosition += Vector2.down * _barGap;
        }
        PlaceMarker();
    }

    private void PlaceMarker()
    {
        if (_turnIndex < 0) return;
        var target = (RectTransform)_targets[_turnIndex].transform;
        if (_targetRings != null && _targetRings.Length > 0)
        {
            // Con arte de aros: el del turno va en el piso, bajo los pies.
            float w = target.sizeDelta.x * _ringWidth;
            _turnMarker.sizeDelta = new Vector2(w, w * 0.4f);
            _turnMarker.localPosition = _ringLayer != null ? Feet(target)
                : target.localPosition + Vector3.down * (target.sizeDelta.y / 2f);
        }
        else
            _turnMarker.localPosition = target.localPosition + Vector3.up * (target.sizeDelta.y / 2f + 24f);
    }

    public Vector2 CanvasPosition(CombatantView view, Camera camera)
    {
        var target = (RectTransform)_targets[_views.IndexOf(view)].transform;
        return target.anchoredPosition;
    }

    private static Rect ScreenRect(Bounds b, Camera camera)
    {
        Vector2 min = camera.WorldToScreenPoint(b.min);
        Vector2 max = camera.WorldToScreenPoint(b.max);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private Vector2 ToCanvas(Vector2 screen)
    {
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        return screen / canvas.scaleFactor;
    }

    private void Place(RectTransform item, Vector2 screenPoint)
    {
        var parent = (RectTransform)item.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out Vector2 local);
        item.localPosition = local;
    }

    public void ShowTurn(Combatant actor, Combat combat)
    {
        _name.text = actor.Name;
        _hp.text = $"{actor.Hp}/{actor.Stats.maxHp}";
        var s = actor.Stats;
        _stats.text = $"PREC {s.accuracy}\nCRIT {s.crit}%\nDAÑO {s.damageMin}-{s.damageMax}\nPROT {s.protection}%";
        _info.text = actor.IsHero ? "Elegí una habilidad (1 a 6)" : "Turno del enemigo";
        _actor = actor;
        _selectedAbility = null;
        _inspected = null;
        _awaitingInput = actor.IsHero;
        var data = DataOf(actor);
        ShowPanel(actor, data);

        for (int i = 0; i < _skillButtons.Length; i++)
        {
            bool exists = actor.IsHero && i < actor.Abilities.Count;
            _skillButtons[i].interactable = exists && combat.CanUse(actor, actor.Abilities[i]);

            var icon = _skillIcons != null && i < _skillIcons.Length ? _skillIcons[i] : null;
            Sprite sprite = exists && data != null && i < data.abilities.Length ? data.abilities[i].icon : null;
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
            // Con icono basta el número de tecla; sin icono, el nombre como antes.
            _skillButtons[i].GetComponentInChildren<TMP_Text>().text = !exists ? string.Empty
                : sprite != null ? $"{i + 1}" : $"{i + 1}\n{actor.Abilities[i].displayName}";
            if (_skillSelected != null && i < _skillSelected.Length && _skillSelected[i] != null)
                _skillSelected[i].SetActive(false);
        }

        int index = _combatants.IndexOf(actor);
        _turnMarker.gameObject.SetActive(index >= 0);
        _turnIndex = index;
        PlaceMarker();
    }

    /// <summary>Suelta la habilidad elegida y vuelve a la pantalla de «Tu turno».</summary>
    public void ClearSelection()
    {
        _selectedAbility = null;
        if (_skillSelected != null)
            foreach (var s in _skillSelected) if (s != null) s.SetActive(false);
        ShowTarget(-1);
        Highlight(null);
        if (_actor != null && _actor.IsHero) RestoreInfo();
    }

    public void ShowSelection(Ability ability, IReadOnlyList<Combatant> targets)
    {
        _selectedAbility = ability;
        if (_inspected != null) { _inspected = null; if (_actor != null) ShowActorCard(); }
        if (_abilityName != null)
        {
            // Con el bloque de información, el nombre va arriba y la descripción debajo.
            _abilityName.text = ability.displayName;
            _info.text = Describe(ability);
            if (_abilityTarget != null) _abilityTarget.text = "Elegí un objetivo";
        }
        else
            _info.text = $"{ability.displayName}: elegí un objetivo";

        if (_skillSelected != null && _actor != null)
            for (int i = 0; i < _skillSelected.Length; i++)
                if (_skillSelected[i] != null)
                    _skillSelected[i].SetActive(i < _actor.Abilities.Count && _actor.Abilities[i] == ability);
        Highlight(targets);
    }

    // Retrato, nombre, vida y estadísticas del que actúa.
    private void ShowPanel(Combatant actor, CombatantData data)
    {
        if (_portrait != null)
        {
            _portrait.sprite = data != null ? data.portrait : null;
            _portrait.gameObject.SetActive(_portrait.sprite != null);
        }
        if (_subtitle != null) _subtitle.text = data != null && !string.IsNullOrEmpty(data.subtitle) ? data.subtitle
            : actor.IsHero ? "Héroe" : "Enemigo";
        if (_statValues != null && _statValues.Length >= 5)
        {
            var s = actor.Stats;
            _statValues[0].text = $"{s.damageMin} – {s.damageMax}";
            _statValues[1].text = $"{s.accuracy} %";
            _statValues[2].text = $"{s.crit} %";
            _statValues[3].text = $"{s.protection}";
            _statValues[4].text = $"{s.speed}";
        }
        if (_abilityName != null) _abilityName.text = actor.IsHero ? "Tu turno" : $"Turno de {actor.Name}";
        if (_abilityTarget != null) _abilityTarget.text = string.Empty;
        if (_targetPortrait != null) _targetPortrait.gameObject.SetActive(false);
        ShowHp(actor);
    }

    private void ShowHp(Combatant c)
    {
        if (_hpFill != null) _hpFill.anchorMax = new Vector2((float)c.Hp / c.Stats.maxHp, 1f);
        if (_status != null)
        {
            string st = StatusLine(c);
            _status.text = st.Length > 0 ? st : "Sin estados";
        }
    }

    /// <summary>Deja clicables y marcados solo los objetivos válidos.</summary>
    public void Highlight(IReadOnlyList<Combatant> valid)
    {
        for (int i = 0; i < _combatants.Count; i++)
        {
            bool on = false;
            if (valid != null)
                foreach (var c in valid) on |= c == _combatants[i];

            _targets[i].interactable = on;
            _targets[i].targetGraphic.raycastTarget = on;
            _targets[i].targetGraphic.enabled = on;
            if (_targetRings != null && i < _targetRings.Length && _targetRings[i] != null)
                _targetRings[i].SetActive(on);

            // Si el mouse ya estaba encima al elegir la habilidad, no llega un «entró»: se avisa acá.
            if (on && _hoverRelays != null && i < _hoverRelays.Length && _hoverRelays[i] != null && _hoverRelays[i].IsHovered)
                TargetHovered?.Invoke(_combatants[i], true);
        }
    }

    public void Refresh(Combat combat)
    {
        _round.text = $"Ronda {combat.Round}";
        for (int i = 0; i < _combatants.Count; i++)
        {
            var c = _combatants[i];
            _barFills[i].anchorMax = new Vector2((float)c.Hp / c.Stats.maxHp, 1f);
            _barTexts[i].text = $"{c.Hp}/{c.Stats.maxHp}{Statuses(c)}";
        }
        var shown = _inspected ?? _actor;
        if (shown != null)
        {
            _hp.text = $"{shown.Hp}/{shown.Stats.maxHp}";
            ShowHp(shown);
        }
    }

    public void ClearTurn()
    {
        _awaitingInput = false;
        _selectedAbility = null;
        if (_inspected != null) { _inspected = null; if (_actor != null) ShowActorCard(); }
        HideTooltip();
        foreach (var button in _skillButtons) button.interactable = false;
        _turnMarker.gameObject.SetActive(false);
        _info.text = string.Empty;
        if (_abilityTarget != null) _abilityTarget.text = string.Empty;
        if (_skillSelected != null) foreach (var s in _skillSelected) if (s != null) s.SetActive(false);
        Highlight(null);
    }

    // Cada estado con su color, separados por una barra vertical gris. Cada uno es un enlace de TextMeshPro:
    // así se sabe sobre cuál está el mouse y se puede mostrar qué hace.
    private const string StatusSeparator = " <color=#8A8A8A>|</color> ";

    private const string PoisonColor = "8FD14F", StunColor = "F2D24B", MarkColor = "E5584F", BuffColor = "F29A3C", GuardColor = "6FB7E9";

    private static string Tag(string text, string hex, string id)
        => $"<link=\"{id}\"><color=#{hex}>{text}</color></link>";

    /// <summary>Estados activos en una línea, cada uno de su color y separados por «|».</summary>
    public static string StatusLine(Combatant c)
    {
        if (!c.IsAlive) return "Caído";
        var parts = new List<string>();
        if (c.PoisonTurns > 0) parts.Add(Tag("Veneno", PoisonColor, "Poison"));
        if (c.StunTurns > 0) parts.Add(Tag("Aturdido", StunColor, "Stun"));
        if (c.MarkRounds > 0) parts.Add(Tag("Marcado", MarkColor, "Mark"));
        if (c.BuffRounds > 0) parts.Add(Tag("Mejorado", BuffColor, "Buff"));
        if (c.Guarding) parts.Add(Tag("Guardia", GuardColor, "Guard"));
        return string.Join(StatusSeparator, parts);
    }

    private static string Statuses(Combatant c)
    {
        string line = StatusLine(c);
        return line.Length > 0 ? "\n" + line : string.Empty;
    }

    private static string Count(int n, string one, string many) => n == 1 ? $"{n} {one}" : $"{n} {many}";

    /// <summary>Qué hace un estado y cuánto le queda a <paramref name="c"/>. <paramref name="id"/> es el del enlace.</summary>
    public static string StatusTooltip(Combatant c, string id) => id switch
    {
        "Poison" => $"<b><color=#{PoisonColor}>Veneno</color></b>\nPierde {c.PoisonDamage} de vida al empezar su turno.\nQuedan {Count(c.PoisonTurns, "turno", "turnos")}.",
        "Stun" => $"<b><color=#{StunColor}>Aturdido</color></b>\nPierde su próximo turno.\nQuedan {Count(c.StunTurns, "turno", "turnos")} sin actuar.",
        "Mark" => $"<b><color=#{MarkColor}>Marcado</color></b>\nRecibe 25% más de daño de cualquier ataque.\nDura {Count(c.MarkRounds, "ronda", "rondas")} más.",
        "Buff" => $"<b><color=#{BuffColor}>Mejorado</color></b>\nHace +{c.BuffPercent}% de daño.\nDura {Count(c.BuffRounds, "acción", "acciones")} más, sin contar las mejoras.",
        "Guard" => $"<b><color=#{GuardColor}>Guardia</color></b>\nRecibe en lugar de sus aliados los ataques a un solo objetivo y sufre la mitad del daño.\nDura hasta su próximo turno.",
        _ => string.Empty,
    };

    /// <summary>Segunda línea de una habilidad: si está lista o cuántos turnos propios faltan.</summary>
    public static string CooldownLine(Combatant owner, Ability ability)
    {
        if (ability.cooldown <= 0) return "Lista siempre: no tiene recarga";
        int left = owner.CooldownLeft(ability);
        return left > 0
            ? $"<color=#{MarkColor}>En recarga: {(left == 1 ? "falta 1 turno" : $"faltan {left} turnos")} para usarla</color>"
            : $"<color=#{PoisonColor}>Lista para usar</color> (después de usarla recarga {Count(ability.cooldown, "turno", "turnos")})";
    }

    /// <summary>Resistencias y habilidades de un enemigo; las que todavía no usó aparecen como «???».</summary>
    public static string InspectBody(Combatant c)
    {
        var s = c.Stats;
        string resist = string.Join(StatusSeparator, new[]
        {
            $"<color=#{PoisonColor}>Veneno {s.poisonResist}%</color>",
            $"<color=#{StunColor}>Aturdir {s.stunResist}%</color>",
            $"<color=#{MarkColor}>Marca {s.markResist}%</color>",
        });
        var names = new List<string>();
        foreach (var a in c.Abilities) names.Add(Bestiary.Knows(c.Name, a.id) ? a.displayName : "???");
        return $"Resiste: {resist}\nHabilidades: {string.Join(StatusSeparator, names)}";
    }

    // ── Habilidades: descripción y recarga ───────────────────────────────────

    /// <summary>Muestra en el bloque de información qué hace la habilidad y cuánto falta para usarla.</summary>
    public void ShowSkillInfo(Combatant owner, Ability ability)
    {
        if (_info == null || owner == null || ability == null) return;
        string detail = $"{Describe(ability, false)}\n{CooldownLine(owner, ability)}";
        if (_abilityName != null)
        {
            _abilityName.text = ability.displayName;
            _info.text = detail;
        }
        else
            _info.text = $"{ability.displayName}: {detail}";
    }

    private void ShowSkillInfo(int index)
    {
        if (!_awaitingInput || _actor == null || !_actor.IsHero || index >= _actor.Abilities.Count) return;
        ShowSkillInfo(_actor, _actor.Abilities[index]);
    }

    // Vuelve a lo que correspondía mostrar: la ficha del enemigo, la habilidad elegida o el aviso del turno.
    private void RestoreInfo()
    {
        if (!_awaitingInput || _actor == null) return;
        if (_inspected != null) { ShowInspected(_inspected); return; }
        if (_selectedAbility != null)
        {
            if (_abilityName != null)
            {
                _abilityName.text = _selectedAbility.displayName;
                _info.text = Describe(_selectedAbility);
            }
            else _info.text = $"{_selectedAbility.displayName}: elegí un objetivo";
            return;
        }
        if (_abilityName != null) _abilityName.text = "Tu turno";
        _info.text = "Elegí una habilidad (1 a 6)";
    }

    // ── Ficha del enemigo ────────────────────────────────────────────────────

    private void ShowActorCard()
    {
        if (_actor == null) return;
        _name.text = _actor.Name;
        _hp.text = $"{_actor.Hp}/{_actor.Stats.maxHp}";
        ShowPanel(_actor, DataOf(_actor));
        RestoreInfo();
    }

    private void ShowInspected(Combatant c)
    {
        var data = DataOf(c);
        _name.text = c.Name;
        _hp.text = $"{c.Hp}/{c.Stats.maxHp}";
        ShowPanel(c, data);
        if (_abilityName != null)
        {
            _abilityName.text = c.Name;
            _info.text = InspectBody(c);
        }
        else _info.text = $"{c.Name}: {InspectBody(c)}";
    }

    // ── Mouse: clic en un enemigo y ayuda de estados ─────────────────────────

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !_fighting || GameManager.Instance == null
            || GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            HideTooltip();
            return;
        }

        Vector2 point = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame) ClickAt(point);
        UpdateTooltip(point);
    }

    // Sin una habilidad elegida, un clic en un enemigo muestra su ficha; un clic en el vacío la cierra.
    private void ClickAt(Vector2 point)
    {
        if (!_awaitingInput || _selectedAbility != null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        for (int i = 0; i < _combatants.Count && i < _targets.Length; i++)
        {
            if (_combatants[i].IsHero || !_targets[i].gameObject.activeInHierarchy) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_targets[i].transform, point, null)) continue;

            _inspected = _combatants[i];
            ShowInspected(_inspected);
            return;
        }

        if (_inspected == null) return;
        _inspected = null;
        ShowActorCard();
    }

    private void UpdateTooltip(Vector2 point)
    {
        string tip = null;
        var shown = _inspected ?? _actor;
        if (shown != null) tip = LinkTip(_status, shown, point);
        for (int i = 0; tip == null && i < _barTexts.Length && i < _combatants.Count; i++)
            tip = LinkTip(_barTexts[i], _combatants[i], point);

        if (string.IsNullOrEmpty(tip)) HideTooltip();
        else ShowTooltip(tip, point);
    }

    private static string LinkTip(TMP_Text text, Combatant owner, Vector2 point)
    {
        if (text == null || !text.gameObject.activeInHierarchy) return null;
        int link = TMP_TextUtilities.FindIntersectingLink(text, point, null);
        if (link < 0 || link >= text.textInfo.linkCount) return null;
        return StatusTooltip(owner, text.textInfo.linkInfo[link].GetLinkID());
    }

    private void BuildTooltip()
    {
        var root = GetComponentInParent<Canvas>()?.rootCanvas;
        if (root == null || _info == null) return;

        var go = new GameObject("TooltipEstado", typeof(RectTransform));
        _tooltip = (RectTransform)go.transform;
        _tooltip.SetParent(root.transform, false);
        _tooltip.anchorMin = _tooltip.anchorMax = new Vector2(0.5f, 0.5f);
        _tooltip.pivot = new Vector2(0f, 1f);

        // Por encima de todo el HUD.
        var canvas = go.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1000;

        var background = go.AddComponent<Image>();
        background.color = new Color(0.05f, 0.05f, 0.07f, 0.96f);
        background.raycastTarget = false;
        var outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.62f, 0.5f, 0.3f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);

        var textObject = new GameObject("Texto", typeof(RectTransform));
        textObject.transform.SetParent(go.transform, false);
        _tooltipText = textObject.AddComponent<TextMeshProUGUI>();
        _tooltipText.font = _info.font;
        _tooltipText.fontSize = _tooltipFontSize;
        _tooltipText.color = new Color(0.93f, 0.9f, 0.82f);
        _tooltipText.raycastTarget = false;
        _tooltipText.richText = true;
        _tooltipText.textWrappingMode = TextWrappingModes.Normal;
        var rect = _tooltipText.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(14f, 10f);
        rect.offsetMax = new Vector2(-14f, -10f);

        go.SetActive(false);
    }

    private void ShowTooltip(string text, Vector2 screenPoint)
    {
        if (_tooltip == null) return;
        _tooltipText.text = text;
        Vector2 size = _tooltipText.GetPreferredValues(text, _tooltipMaxWidth - 28f, 0f);
        _tooltip.sizeDelta = new Vector2(Mathf.Min(size.x, _tooltipMaxWidth - 28f) + 28f, size.y + 20f);

        var rootRect = (RectTransform)_tooltip.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screenPoint, null, out Vector2 local);
        local += new Vector2(22f, -22f);

        // Sin salirse de la pantalla.
        Rect area = rootRect.rect;
        local.x = Mathf.Clamp(local.x, area.xMin, area.xMax - _tooltip.sizeDelta.x);
        local.y = Mathf.Clamp(local.y, area.yMin + _tooltip.sizeDelta.y, area.yMax);
        _tooltip.anchoredPosition = local;
        _tooltip.gameObject.SetActive(true);
    }

    private void HideTooltip()
    {
        if (_tooltip != null && _tooltip.gameObject.activeSelf) _tooltip.gameObject.SetActive(false);
    }
}
