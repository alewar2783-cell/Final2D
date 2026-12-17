using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Demo automática para el video de entrega (~1 minuto): recorre el menú principal, las opciones y el tutorial,
/// empieza una partida, camina por las tres zonas, usa los objetos (cofre, altar, fogata), juega tres peleas
/// (Ciervo, Ciervo + Plañidera y el jefe), muestra la pausa y termina en la pantalla de victoria.
/// Solo se usa al grabar (GrabarDemo, en el Editor): toca campos privados por reflexión para no cambiar el juego.
/// </summary>
public class DemoVideo : MonoBehaviour
{
    [Tooltip("Vida máxima con la que empiezan los enemigos en la demo, para que las peleas entren en el minuto.")]
    [SerializeField] private int _enemyHpCap = 9;
    [Tooltip("Vida máxima del jefe en la demo.")]
    [SerializeField] private int _bossHpCap = 14;
    [Tooltip("Velocidad al caminar, en unidades por segundo.")]
    [SerializeField] private float _walkSpeed = 12f;

    /// <summary>¿Terminó la demo?</summary>
    public bool Terminado { get; private set; }
    /// <summary>Segundos de juego que duró.</summary>
    public float Duracion { get; private set; }
    /// <summary>Resumen de lo que pasó (para revisar sin ver el video).</summary>
    public string Informe => _log.ToString();

    private readonly System.Text.StringBuilder _log = new System.Text.StringBuilder();
    private float _start;
    private object _lastCombat;
    private const BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private void Awake() => DontDestroyOnLoad(gameObject);

    private void Start()
    {
        _start = Time.time;
        StartCoroutine(Run());
    }

    private void Log(string s)
    {
        string line = $"{Time.time - _start,6:0.0}s  {s}";
        _log.AppendLine(line);
        Debug.Log("[Demo] " + line);
    }

    private IEnumerator Run()
    {
        // 1. Menú principal: logo y botones.
        yield return new WaitForSeconds(2f);
        foreach (var name in new[] { "Btn_Play", "Btn_Tutorial", "Btn_Options" })
        {
            Hover(Btn(name), true);
            yield return new WaitForSeconds(0.4f);
            Hover(Btn(name), false);
        }

        // 2. Opciones y vuelta.
        yield return Click("Btn_Options", 0.3f);
        yield return new WaitForSeconds(2.2f);
        yield return Click(FirstActive("Btn_Close", "Btn_Cerrar", "Btn_Menu"), 0.3f);
        yield return new WaitForSeconds(0.6f);

        // 4. Nueva partida (con confirmación si ya había una).
        yield return Click("Btn_Play", 0.35f);
        yield return new WaitForSeconds(0.9f);
        if (Btn("Btn_Empezar") != null) yield return Click("Btn_Empezar", 0.35f);
        Log("nueva partida");
        LevelController level = null;
        while (level == null || GameManager.Instance == null || GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            yield return null;
            level = FindFirstObjectByType<LevelController>();
        }
        yield return new WaitForSeconds(1.6f);

        // 5. Bosque: caminar hasta el cofre y abrirlo.
        yield return WalkTo(level, 23.5f);
        yield return new WaitForSeconds(0.9f);
        Use(level, "cofre");
        yield return new WaitForSeconds(2f);

        // 6. Primera pelea (Ciervo Hueco) en el Bosque Profundo.
        yield return WalkTo(level, 60f);
        yield return PlayFight(level, _enemyHpCap);

        // 7. Altar.
        yield return WalkTo(level, 69f);
        yield return new WaitForSeconds(0.5f);
        Use(level, "altar");
        yield return new WaitForSeconds(1.8f);

        // 8. Segunda pelea: Ciervo + Plañidera.
        yield return WalkTo(level, 90f);
        yield return PlayFight(level, _enemyHpCap);

        // 9. Cripta y fogata.
        yield return WalkTo(level, 111f);
        yield return new WaitForSeconds(0.4f);
        Use(level, "fogata");
        yield return new WaitForSeconds(1.6f);

        // 10. Pausa.
        yield return Click("Btn_Pause", 0.3f);
        yield return new WaitForSecondsRealtime(2f); // en pausa el tiempo del juego no corre
        yield return Click("Btn_Resume", 0.3f);
        yield return new WaitForSeconds(0.5f);

        // 11. Jefe y victoria.
        yield return WalkTo(level, 135f);
        yield return PlayFight(level, _bossHpCap);
        yield return new WaitForSecondsRealtime(4.5f); // la victoria congela el tiempo del juego

        Duracion = Time.time - _start + 4.5f;
        Log($"fin ({GameManager.Instance?.CurrentState})");
        Terminado = true;
    }

    // ---------------------------------------------------------------- recorrido

    private IEnumerator WalkTo(LevelController level, float x)
    {
        var walk = typeof(LevelController).GetMethod("Walk", Priv);
        while (Position(level) < x && !Busy(level))
        {
            walk.Invoke(level, new object[] { _walkSpeed * Time.deltaTime });
            yield return null;
        }
        // Un cuadro quieto para que vuelvan a la pose de reposo.
        if (!Busy(level)) walk.Invoke(level, new object[] { 0f });
        Log($"camina hasta {Position(level):0}");
    }

    private static float Position(LevelController level)
    {
        var progress = typeof(LevelController).GetField("_progress", Priv).GetValue(level);
        return (float)progress.GetType().GetProperty("Position").GetValue(progress);
    }

    private static bool Busy(LevelController level) => (bool)typeof(LevelController).GetField("_busy", Priv).GetValue(level);

    private void Use(LevelController level, string what)
    {
        typeof(LevelController).GetMethod("Use", Priv).Invoke(level, null);
        Log("usa " + what);
    }

    // ---------------------------------------------------------------- peleas

    private IEnumerator PlayFight(LevelController level, int hpCap)
    {
        var cc = FindFirstObjectByType<CombatController>();
        var t = typeof(CombatController);
        var fCombat = t.GetField("_combat", Priv);
        var fViews = t.GetField("_views", Priv);
        var fWaiting = t.GetField("_waiting", Priv);
        var fActor = t.GetField("_actor", Priv);
        var select = t.GetMethod("SelectSkill", Priv);
        var hover = t.GetMethod("HoverTarget", Priv);
        var target = t.GetMethod("SelectTarget", Priv);

        // Espera a que arranque una pelea nueva (pasa la transición a la sala): cambia el objeto Combat.
        float limit = Time.time + 8f;
        while (Time.time < limit && (fCombat.GetValue(cc) == _lastCombat || fCombat.GetValue(cc) == null))
            yield return null;
        _lastCombat = fCombat.GetValue(cc);
        var views = (IDictionary<Combatant, CombatantView>)fViews.GetValue(cc);
        foreach (var enemy in views.Keys.Where(c => !c.IsHero).ToList())
            if (enemy.Hp > hpCap) enemy.SetHp(hpCap);
        Log("pelea: " + string.Join(", ", views.Keys.Where(c => !c.IsHero).Select(c => c.Name)));

        int turn = 0;
        while (Busy(level))
        {
            var st = GameManager.Instance.CurrentState;
            if (st == GameManager.GameState.Victory || st == GameManager.GameState.GameOver) break;
            if (!(bool)fWaiting.GetValue(cc) || GameManager.Instance.CurrentState != GameManager.GameState.Playing) { yield return null; continue; }
            var combat = (Combat)fCombat.GetValue(cc);
            var actor = (Combatant)fActor.GetValue(cc);
            yield return new WaitForSeconds(0.25f);

            // Habilidad: alterna entre las que pegan a un enemigo, para que se vean distintas.
            int pick = -1;
            var order = Enumerable.Range(0, actor.Abilities.Count).OrderBy(i => (i + turn) % actor.Abilities.Count).ToList();
            foreach (int i in order)
            {
                var ab = actor.Abilities[i];
                if (combat.CanUse(actor, ab) && combat.ValidTargets(actor, ab).Any(c => !c.IsHero)) { pick = i; break; }
            }
            if (pick < 0) pick = 0;
            select.Invoke(cc, new object[] { pick });
            yield return new WaitForSeconds(0.75f);

            var ability = actor.Abilities[pick];
            var targets = combat.ValidTargets(actor, ability).Where(c => c.IsAlive).ToList();
            var chosen = targets.FirstOrDefault(c => !c.IsHero) ?? targets.FirstOrDefault();
            if (chosen == null) { yield return null; continue; }
            hover.Invoke(cc, new object[] { chosen, true });
            yield return new WaitForSeconds(0.35f);
            hover.Invoke(cc, new object[] { chosen, false });
            target.Invoke(cc, new object[] { chosen });
            Log($"  {actor.Name} usa {ability.displayName} sobre {chosen.Name}");
            turn++;
            yield return null;
        }
        Log("pelea terminada");
    }

    // ---------------------------------------------------------------- botones

    private static Button Btn(string name) =>
        name == null ? null : Resources.FindObjectsOfTypeAll<Button>().FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

    private static string FirstActive(params string[] names) => names.FirstOrDefault(n => Btn(n) != null);

    private static void Hover(Button b, bool on)
    {
        if (b == null || EventSystem.current == null) return;
        var data = new PointerEventData(EventSystem.current);
        if (on) ExecuteEvents.Execute(b.gameObject, data, ExecuteEvents.pointerEnterHandler);
        else ExecuteEvents.Execute(b.gameObject, data, ExecuteEvents.pointerExitHandler);
    }

    // Pasa el mouse por encima, espera y aprieta: se ven el resaltado y el sonido del botón.
    private IEnumerator Click(string name, float hoverTime)
    {
        var b = Btn(name);
        if (b == null) { Log("falta el botón " + name); yield break; }
        Hover(b, true);
        yield return new WaitForSecondsRealtime(hoverTime);
        Hover(b, false);
        b.onClick.Invoke();
        Log("clic " + name);
    }
}
