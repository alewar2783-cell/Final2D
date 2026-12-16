using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Mueve al grupo y la cámara por el nivel y dispara lo que hay en el camino.</summary>
public class LevelController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform _cameraRig;
    [SerializeField] private CombatantView[] _heroViews;
    [SerializeField] private CombatController _combat;
    [SerializeField] private ExplorationHUD _hud;
    [Tooltip("Opcional: la transición a la sala de pelea. Sin esto la pelea ocurre sobre el recorrido.")]
    [SerializeField] private RoomTransition _transition;

    [Header("Recorrido")]
    [SerializeField] private float _length = 140f;
    [SerializeField] private float[] _zoneStarts = { 0f, 40f, 100f };
    [SerializeField] private float _walkSpeed = 6f;
    [SerializeField] private float _useRange = 3f;

    [Header("Puntos (los objetos van en el mismo orden; vacío en las peleas)")]
    [SerializeField] private LevelPoint[] _points;
    [SerializeField] private SpriteRenderer[] _pointObjects;
    [Tooltip("Sprite de cada objeto ya usado (cofre abierto, fogata encendida). Si falta, se oscurece.")]
    [SerializeField] private Sprite[] _usedSprites;

    private LevelProgress _progress;
    private List<Combatant> _heroes;
    private float[] _baseY;
    private bool _busy;
    private SaveFile _save;
    private float _bob;

    public static bool CanWalk(GameManager.GameState state, bool busy)
        => !busy && state == GameManager.GameState.Playing;

    private bool Ready =>
        GameManager.Instance != null && CanWalk(GameManager.Instance.CurrentState, _busy);

    private void Start()
    {
        _heroes = _heroViews.Select(v => CombatController.CreateCombatant(v.Data, true)).ToList();
        _progress = new LevelProgress(_points, _length, _zoneStarts);
        _baseY = _heroViews.Select(v => v.Position.y).ToArray();

        _save = SaveSystem.Load();
        if (_save != null) Load(_save.current);
        // Sin partida solo se guarda si se está empezando una, no al abrir el juego.
        else if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Playing)
            Save();

        Refresh();
    }

    // Deja al grupo y la cámara donde estaban.
    private void Load(LevelSnapshot snapshot)
    {
        _progress.Restore(snapshot, _heroes);
        Vector3 offset = Vector3.right * _progress.Position;
        _cameraRig.position += offset;
        foreach (var view in _heroViews) view.Position += offset;
    }

    private void Save()
    {
        var now = _progress.Capture(_heroes);
        var checkpoint = _save?.checkpoint;
        // La primera vez que se pisa una zona queda como punto de reintento.
        if (checkpoint == null || _progress.ZoneAt(now.position) > _progress.ZoneAt(checkpoint.position))
            checkpoint = now;

        _save = new SaveFile { current = now, checkpoint = checkpoint };
        SaveSystem.Write(_save);
    }

    private void OnEnable() => _hud.Interact += Use;

    private void OnDisable() => _hud.Interact -= Use;

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !Ready) return;

        if (keyboard.eKey.wasPressedThisFrame) Use();
        if (_busy) return;

        float direction = 0f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction += 1f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction -= 1f;
        Walk(direction * _walkSpeed * Time.deltaTime);
    }

    private void Walk(float delta)
    {
        float before = _progress.Position;
        int zone = _progress.Zone;
        LevelPoint fight = _progress.Move(delta);
        float moved = _progress.Position - before;

        // Balanceo provisorio hasta que haya animación de caminar.
        _bob = moved != 0f ? _bob + Time.deltaTime * 9f : 0f;
        _cameraRig.position += Vector3.right * moved;

        for (int i = 0; i < _heroViews.Length; i++)
        {
            Vector3 position = _heroViews[i].Position + Vector3.right * moved;
            // Con clip de caminar el balanceo lo hace la animación; sin él, un rebote provisorio.
            bool bounce = moved != 0f && !_heroViews[i].HasWalk;
            position.y = _baseY[i] + Mathf.Abs(Mathf.Sin(_bob + i)) * (bounce ? 0.12f : 0f);
            _heroViews[i].Position = position;
            _heroViews[i].SetWalking(moved != 0f);
        }

        if (_progress.Zone != zone)
        {
            PartyEffects.LeaveZone(_heroes);
            _hud.Announce(ExplorationHUD.ZoneName(_progress.Zone));
            if (_save == null || _progress.Zone > _progress.ZoneAt(_save.checkpoint.position)) Save();
        }

        if (moved != 0f) Refresh();
        if (fight != null) StartCoroutine(Fight(fight));
    }

    private IEnumerator Fight(LevelPoint point)
    {
        _busy = true;
        for (int i = 0; i < _heroViews.Length; i++)
        {
            var position = _heroViews[i].Position;
            position.y = _baseY[i];
            _heroViews[i].Position = position;
            _heroViews[i].SetWalking(false);
        }

        CombatantView[] enemies = null;
        if (_transition != null)
        {
            // Entra a la sala: con la pantalla negra se cambia el fondo y aparecen los enemigos.
            yield return _transition.Enter(_progress.ZoneAt(point.x), () =>
            {
                enemies = Spawn(point);
                _hud.SetExploring(false);
            });
        }
        else
        {
            enemies = Spawn(point);
            _hud.SetExploring(false);
        }
        yield return null;

        yield return _combat.Fight(_heroes, _heroViews, enemies, _progress.EnemyDamageMultiplier);
        yield return new WaitUntil(() => GameManager.Instance.CurrentState == GameManager.GameState.Playing);

        if (_combat.LastOutcome == CombatOutcome.Defeat)
        {
            // Reintentar y Continuar cargan el inicio de la zona.
            if (_save != null)
            {
                _save.current = _save.checkpoint;
                SaveSystem.Write(_save);
            }
            GameManager.Instance.ChangeState(GameManager.GameState.GameOver);
            yield break;
        }

        _progress.Resolve(point);
        foreach (var hero in _heroes) hero.EndBattle();
        if (point.kind == PointKind.Boss)
        {
            SaveSystem.Delete();
            GameManager.Instance.ChangeState(GameManager.GameState.Victory);
            yield break;
        }

        if (_transition != null)
        {
            // Sale de la sala: se limpian los enemigos con la pantalla negra.
            yield return _transition.Leave(() =>
            {
                foreach (var enemy in enemies) Destroy(enemy.gameObject);
                Refresh();
            });
        }
        else foreach (var enemy in enemies) Destroy(enemy.gameObject);
        _busy = false;
        Save();
        Refresh();
    }

    // Los enemigos aparecen en el mismo lugar de la pantalla, esté donde esté la cámara.
    private CombatantView[] Spawn(LevelPoint point)
    {
        var views = new CombatantView[point.enemies.Length];
        for (int i = 0; i < views.Length; i++)
        {
            var prefab = point.enemies[i].prefab;
            Vector3 position = prefab.transform.position;
            position.x += _cameraRig.position.x + (views.Length == 1 ? 0f : i == 0 ? -1.7f : 2.8f);
            views[i] = Instantiate(prefab, position, prefab.transform.rotation);
        }
        return views;
    }

    private void Use()
    {
        if (!Ready) return;
        var point = _progress.Usable(_useRange);
        if (point == null) return;

        _progress.Resolve(point);
        switch (point.kind)
        {
            case PointKind.Chest:
                PartyEffects.Chest(_heroes);
                _progress.AddTorch(25f);
                _hud.Announce("Cofre: el grupo recupera vida y antorcha");
                break;
            case PointKind.Altar:
                bool blessed = PartyEffects.Altar(_heroes, Random.value);
                _hud.Announce(blessed ? "El altar bendice: +20% de daño" : "El altar maldice: pierden vida");
                break;
            case PointKind.Bonfire:
                PartyEffects.Bonfire(_heroes);
                _progress.AddTorch(100f);
                _hud.Announce("Fogata: el grupo se recupera");
                break;
        }
        Save();
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _heroViews.Length; i++)
        {
            _heroViews[i].SetDown(!_heroes[i].IsAlive);
            _heroViews[i].SetVisible(_heroes[i].IsAlive);
        }

        for (int i = 0; i < _points.Length; i++)
            if (i < _pointObjects.Length && _pointObjects[i] != null && _progress.IsResolved(_points[i]))
            {
                if (_usedSprites != null && i < _usedSprites.Length && _usedSprites[i] != null)
                    _pointObjects[i].sprite = _usedSprites[i];
                else
                    _pointObjects[i].color = new Color(0.3f, 0.3f, 0.3f, 1f);
            }

        _hud.Show(_progress, _progress.Usable(_useRange), _heroes);
    }
}
