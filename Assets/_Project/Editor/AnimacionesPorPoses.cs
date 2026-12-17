using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Genera los clips de caminar, daño, muerte y habilidades de los dos héroes y del jefe a partir de poses
/// (grados que se suman al reposo de cada hueso en ciertos segundos) y los agrega a sus controllers.
/// Los clips de ataque pegan a los 0,35 s: ahí congela todo <see cref="CombatFeedback"/>.
/// No pisa un clip que ya existe: así se conservan los retoques hechos a mano en el Editor.
/// Menú: Herramientas → Animaciones → Generar las que faltan / Regenerar todas (pisa).
/// </summary>
public static class AnimacionesPorPoses
{
    // Giros: pares (segundo, grados sobre el reposo). Mover: ternas (segundo, dx, dy) sobre la posición de reposo.
    // Dirección: + gira a la izquierda de la pantalla (los héroes miran a la derecha, así que un brazo hacia
    // adelante es +, y el torso hacia adelante es −).
    public struct Giro { public string hueso; public float[] k; }
    public struct Mover { public string hueso; public float[] k; }
    public struct Pose
    {
        public string estado, archivo;
        public float largo;
        public bool repite;
        public Giro[] giros;
        public Mover[] mover;
    }

    static Giro G(string hueso, params float[] k) => new Giro { hueso = hueso, k = k };
    static Mover M(string hueso, params float[] k) => new Mover { hueso = hueso, k = k };
    static Pose P(string estado, string archivo, float largo, Giro[] giros, Mover[] mover = null, bool repite = false)
        => new Pose { estado = estado, archivo = archivo, largo = largo, giros = giros, mover = mover ?? new Mover[0], repite = repite };

    const string Dir = "Assets/_Project/Animaciones/Generadas";

    // ── Arponero ─────────────────────────────────────────────────────────────
    static readonly Pose[] Arponero =
    {
        P("Caminar", "Arpon_Caminar", 0.7f, new[] {
            G("Torso_1", 0, 0, 0.175f, 3, 0.35f, 0, 0.525f, -3, 0.7f, 0),
            G("Cabeza_1", 0, 0, 0.175f, -2, 0.35f, 0, 0.525f, 2, 0.7f, 0),
            G("Brazo_Der", 0, 0, 0.175f, 14, 0.35f, 0, 0.525f, -14, 0.7f, 0),
            G("Brazo_Izq", 0, 0, 0.175f, -14, 0.35f, 0, 0.525f, 14, 0.7f, 0) },
            new[] { M("Torso_1", 0, 0, 0, 0.175f, 0, 0.05f, 0.35f, 0, 0, 0.525f, 0, 0.05f, 0.7f, 0, 0) }, true),
        P("Danio", "Arpon_Danio", 0.45f, new[] {
            G("Torso_1", 0, 0, 0.08f, 12, 0.2f, 6, 0.45f, 0),
            G("Cabeza_1", 0, 0, 0.08f, 16, 0.2f, 6, 0.45f, 0),
            G("Brazo_Der", 0, 0, 0.08f, 14, 0.45f, 0),
            G("Brazo_Izq", 0, 0, 0.08f, 18, 0.45f, 0) }),
        P("Muerte", "Arpon_Muerte", 0.7f, new[] {
            G("Torso_1", 0, 0, 0.12f, 14, 0.5f, 42, 0.7f, 46),
            G("Cabeza_1", 0, 0, 0.12f, 20, 0.5f, 26, 0.7f, 28),
            G("Brazo_Der", 0, 0, 0.3f, 14, 0.7f, 22),
            G("Brazo_Izq", 0, 0, 0.3f, 16, 0.7f, 26) }),
        P("Arpon_Lanzar", "Arpon_Lanzar", 0.85f, new[] {
            G("Torso_1", 0, 0, 0.2f, 9, 0.35f, -13, 0.6f, -6, 0.85f, 0),
            G("Cabeza_1", 0, 0, 0.2f, 6, 0.35f, -7, 0.85f, 0),
            G("Brazo_Der", 0, 0, 0.2f, -60, 0.35f, 105, 0.6f, 70, 0.85f, 0),
            G("Arma1", 0, 0, 0.2f, -10, 0.35f, 20, 0.85f, 0),
            G("Brazo_Izq", 0, 0, 0.2f, -25, 0.35f, 30, 0.85f, 0) }),
        P("Arpon_Veneno", "Arpon_Veneno", 0.8f, new[] {
            G("Torso_1", 0, 0, 0.2f, 6, 0.35f, -9, 0.8f, 0),
            G("Cabeza_1", 0, 0, 0.35f, -6, 0.8f, 0),
            G("Brazo_Izq", 0, 0, 0.2f, -50, 0.35f, 75, 0.6f, 40, 0.8f, 0),
            G("Brazo_Der", 0, 0, 0.2f, -12, 0.8f, 0) }),
        P("Arpon_Vendaje", "Arpon_Vendaje", 0.85f, new[] {
            G("Torso_1", 0, 0, 0.3f, -14, 0.6f, -14, 0.85f, 0),
            G("Cabeza_1", 0, 0, 0.3f, -12, 0.6f, -12, 0.85f, 0),
            G("Brazo_Izq", 0, 0, 0.25f, 58, 0.6f, 58, 0.85f, 0),
            G("Brazo_Der", 0, 0, 0.25f, 44, 0.6f, 44, 0.85f, 0) }),
        P("Arpon_Explosivo", "Arpon_Explosivo", 0.85f, new[] {
            G("Torso_1", 0, 0, 0.2f, 11, 0.35f, -15, 0.6f, -6, 0.85f, 0),
            G("Cabeza_1", 0, 0, 0.2f, 8, 0.35f, -8, 0.85f, 0),
            G("Brazo_Izq", 0, 0, 0.2f, 165, 0.35f, 85, 0.6f, 50, 0.85f, 0),
            G("Brazo_Der", 0, 0, 0.2f, 22, 0.85f, 0) }),
        P("Arpon_Marcar", "Arpon_Marcar", 0.8f, new[] {
            G("Torso_1", 0, 0, 0.25f, -6, 0.6f, -6, 0.8f, 0),
            G("Cabeza_1", 0, 0, 0.3f, -5, 0.6f, -5, 0.8f, 0),
            G("Brazo_Der", 0, 0, 0.2f, 40, 0.35f, 68, 0.6f, 68, 0.8f, 0),
            G("Arma1", 0, 0, 0.35f, 24, 0.6f, 24, 0.8f, 0),
            G("Brazo_Izq", 0, 0, 0.35f, 20, 0.8f, 0) }),
    };

    // ── Mangual ──────────────────────────────────────────────────────────────
    static readonly Pose[] Mangual =
    {
        P("Caminar", "Mangual_Caminar", 0.8f, new[] {
            G("Torso_1", 0, 0, 0.2f, 3, 0.4f, 0, 0.6f, -3, 0.8f, 0),
            G("Cabeza_1", 0, 0, 0.2f, -2, 0.4f, 0, 0.6f, 2, 0.8f, 0),
            G("Brazo_Der", 0, 0, 0.2f, 12, 0.4f, 0, 0.6f, -12, 0.8f, 0),
            G("Brazo_Izq", 0, 0, 0.2f, -12, 0.4f, 0, 0.6f, 12, 0.8f, 0) },
            new[] { M("Torso_1", 0, 0, 0, 0.2f, 0, 0.05f, 0.4f, 0, 0, 0.6f, 0, 0.05f, 0.8f, 0, 0) }, true),
        P("Danio", "Mangual_Danio", 0.45f, new[] {
            G("Torso_1", 0, 0, 0.08f, 9, 0.2f, 4, 0.45f, 0),
            G("Cabeza_1", 0, 0, 0.08f, 14, 0.2f, 5, 0.45f, 0),
            G("Brazo_Der", 0, 0, 0.08f, 16, 0.45f, 0),
            G("Brazo_Izq", 0, 0, 0.08f, 14, 0.45f, 0) }),
        P("Muerte", "Mangual_Muerte", 0.7f, new[] {
            G("Torso_1", 0, 0, 0.12f, 12, 0.5f, 36, 0.7f, 40),
            G("Cabeza_1", 0, 0, 0.12f, 18, 0.5f, 24, 0.7f, 26),
            G("Brazo_Der", 0, 0, 0.3f, 14, 0.7f, 24),
            G("Brazo_Izq", 0, 0, 0.3f, 14, 0.7f, 22) }),
        P("Mangual_Torbellino", "Mangual_Torbellino", 0.9f, new[] {
            G("Torso_1", 0, 0, 0.2f, 6, 0.35f, -10, 0.55f, 6, 0.9f, 0),
            G("Brazo_Der", 0, 0, 0.2f, 130, 0.35f, 250, 0.6f, 400, 0.9f, 360),
            G("Arma1", 0, 0, 0.35f, 40, 0.6f, -20, 0.9f, 0),
            G("Brazo_Izq", 0, 0, 0.2f, 15, 0.9f, 0) }),
        P("Mangual_Aplastar", "Mangual_Aplastar", 0.9f, new[] {
            G("Torso_1", 0, 0, 0.2f, 10, 0.35f, -17, 0.6f, -12, 0.9f, 0),
            G("Cabeza_1", 0, 0, 0.35f, -8, 0.9f, 0),
            G("Brazo_Der", 0, 0, 0.2f, 130, 0.35f, 300, 0.6f, 300, 0.9f, 360),
            G("Brazo_Izq", 0, 0, 0.2f, 15, 0.9f, 0) }),
        P("Mangual_Grito", "Mangual_Grito", 0.9f, new[] {
            G("Torso_1", 0, 0, 0.3f, 7, 0.7f, 7, 0.9f, 0),
            G("Cabeza_1", 0, 0, 0.3f, 14, 0.7f, 14, 0.9f, 0),
            G("Brazo_Der", 0, 0, 0.3f, 70, 0.7f, 70, 0.9f, 0),
            G("Brazo_Izq", 0, 0, 0.3f, 18, 0.7f, 18, 0.9f, 0) }),
        P("Mangual_Guardia", "Mangual_Guardia", 0.9f, new[] {
            G("Torso_1", 0, 0, 0.25f, -14, 0.7f, -14, 0.9f, 0),
            G("Cabeza_1", 0, 0, 0.25f, -10, 0.7f, -10, 0.9f, 0),
            G("Brazo_Der", 0, 0, 0.25f, 22, 0.7f, 22, 0.9f, 0),
            G("Brazo_Izq", 0, 0, 0.25f, 12, 0.7f, 12, 0.9f, 0) },
            new[] { M("Torso_1", 0, 0, 0, 0.25f, 0, -0.14f, 0.7f, 0, -0.14f, 0.9f, 0, 0) }),
        P("Mangual_Aliento", "Mangual_Aliento", 0.9f, new[] {
            G("Torso_1", 0, 0, 0.3f, -12, 0.6f, 4, 0.9f, 0),
            G("Cabeza_1", 0, 0, 0.3f, -14, 0.6f, 6, 0.9f, 0),
            G("Brazo_Izq", 0, 0, 0.3f, 30, 0.6f, 12, 0.9f, 0),
            G("Brazo_Der", 0, 0, 0.3f, 12, 0.6f, 8, 0.9f, 0) }),
    };

    // ── Demonio (jefe) ───────────────────────────────────────────────────────
    static readonly Pose[] Demonio =
    {
        P("Danio", "Demonio_Danio", 0.5f, new[] {
            G("Torso_1", 0, 0, 0.1f, 10, 0.25f, 5, 0.5f, 0),
            G("Cabeza_1", 0, 0, 0.1f, 16, 0.5f, 0),
            G("Ala_Der", 0, 0, 0.1f, -20, 0.5f, 0),
            G("Ala_Izq", 0, 0, 0.1f, 20, 0.5f, 0) }),
        P("Muerte", "Demonio_Muerte", 1.2f, new[] {
            G("Torso_1", 0, 0, 0.15f, 5, 0.8f, 14, 1.2f, 16),
            G("Cabeza_1", 0, 0, 0.8f, 16, 1.2f, 18),
            G("Brazo_Der", 0, 0, 0.8f, 22, 1.2f, 30),
            G("Brazo_Izq", 0, 0, 0.8f, -22, 1.2f, -30),
            G("Ala_Der", 0, 0, 0.8f, -18, 1.2f, -22),
            G("Ala_Izq", 0, 0, 0.8f, 18, 1.2f, 22) }),
        P("Demonio_Barrido", "Demonio_Barrido", 0.95f, new[] {
            G("Torso_1", 0, 0, 0.2f, 4, 0.35f, -6, 0.95f, 0),
            G("Cabeza_1", 0, 0, 0.35f, -8, 0.95f, 0),
            G("Ala_Der", 0, 0, 0.2f, 45, 0.35f, -55, 0.6f, -30, 0.95f, 0),
            G("Ala_Izq", 0, 0, 0.2f, -45, 0.35f, 55, 0.6f, 30, 0.95f, 0) }),
        P("Demonio_Azufre", "Demonio_Azufre", 0.95f, new[] {
            G("Cabeza_1", 0, 0, 0.25f, 18, 0.35f, -16, 0.7f, -12, 0.95f, 0) }),
        P("Demonio_Infernal", "Demonio_Infernal", 0.95f, new[] {
            G("Torso_1", 0, 0, 0.35f, -5, 0.75f, -5, 0.95f, 0),
            G("Cabeza_1", 0, 0, 0.35f, -12, 0.75f, -12, 0.95f, 0),
            G("Brazo_Der", 0, 0, 0.35f, 14, 0.75f, 14, 0.95f, 0),
            G("Brazo_Izq", 0, 0, 0.35f, -14, 0.75f, -14, 0.95f, 0) }),
        P("Demonio_Furia", "Demonio_Furia", 0.95f, new[] {
            G("Torso_1", 0, 0, 0.25f, 4, 0.35f, -3, 0.75f, -2, 0.95f, 0),
            G("Cabeza_1", 0, 0, 0.35f, 18, 0.75f, 14, 0.95f, 0),
            G("Brazo_Der", 0, 0, 0.35f, 18, 0.75f, 14, 0.95f, 0),
            G("Brazo_Izq", 0, 0, 0.35f, -18, 0.75f, -14, 0.95f, 0),
            G("Ala_Der", 0, 0, 0.35f, -22, 0.75f, -16, 0.95f, 0),
            G("Ala_Izq", 0, 0, 0.35f, 22, 0.75f, 16, 0.95f, 0) }),
    };

    // ── Plañidera ────────────────────────────────────────────────────────────
    static readonly Pose[] Planidera =
    {
        // Lamento: alza el farol y echa la capucha hacia atrás, como un grito.
        P("Lamento", "Planidera_Lamento", 0.9f, new[] {
            G("H_Vestido", 0, 0, 0.25f, -3, 0.35f, -4, 0.7f, -4, 0.9f, 0),
            G("H_Capucha", 0, 0, 0.25f, -14, 0.35f, -18, 0.7f, -18, 0.9f, 0),
            G("H_Farol", 0, 0, 0.3f, 35, 0.7f, 35, 0.9f, 0),
            G("H_Guadana", 0, 0, 0.3f, -10, 0.7f, -10, 0.9f, 0) }),
        // Mirada vacía: se inclina hacia los héroes y acerca el farol.
        P("Mirada", "Planidera_Mirada", 0.9f, new[] {
            G("H_Vestido", 0, 0, 0.35f, 5, 0.7f, 5, 0.9f, 0),
            G("H_Capucha", 0, 0, 0.35f, 14, 0.7f, 14, 0.9f, 0),
            G("H_Farol", 0, 0, 0.35f, 25, 0.7f, 25, 0.9f, 0),
            G("H_Guadana", 0, 0, 0.35f, 6, 0.7f, 6, 0.9f, 0) }),
    };

    // Habilidad (asset) → estado del Animator.
    static readonly (string asset, string estado)[] Habilidades =
    {
        ("arpon", "Arpon_Lanzar"), ("veneno", "Arpon_Veneno"), ("vendaje", "Arpon_Vendaje"),
        ("explosivo", "Arpon_Explosivo"), ("marcar", "Arpon_Marcar"),
        ("torbellino", "Mangual_Torbellino"), ("aplastar", "Mangual_Aplastar"), ("grito", "Mangual_Grito"),
        ("guardia", "Mangual_Guardia"), ("aliento", "Mangual_Aliento"),
        ("barrido", "Demonio_Barrido"), ("azufre", "Demonio_Azufre"),
        ("mirada_infernal", "Demonio_Infernal"), ("furia", "Demonio_Furia"),
        ("lamento", "Lamento"), ("mirada_vacia", "Mirada"),
    };

    [MenuItem("Herramientas/Animaciones/Generar las que faltan")]
    public static void GenerarFaltantes() => Generar(false);

    [MenuItem("Herramientas/Animaciones/Regenerar todas (pisa los retoques)")]
    public static void RegenerarTodas() => Generar(true);

    public static void Generar(bool pisar)
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Project/Animaciones", "Generadas");

        var arponero = GameObject.Find("Jugador2");
        var mangual = GameObject.Find("Jugasdor1.psb");
        var demonio = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Demonio.prefab");
        if (arponero == null || mangual == null || demonio == null)
        {
            Debug.LogError("[Animaciones] Faltan los héroes en la escena o el prefab del Demonio.");
            return;
        }

        Aplicar(arponero.transform, "Assets/_Project/Jugador2 1.controller", Arponero, pisar);
        Aplicar(mangual.transform.Find("Torso_1"), "Assets/_Project/Torso_1.controller", Mangual, pisar);
        Aplicar(demonio.transform, "Assets/_Project/EnemigoDJ_psb.controller", Demonio, pisar);
        var planidera = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Planidera.prefab");
        Aplicar(planidera.transform, "Assets/_Project/Animaciones/Planidera/Planidera.controller", Planidera, pisar);

        foreach (var (asset, estado) in Habilidades)
        {
            var datos = AssetDatabase.LoadAssetAtPath<AbilityData>($"Assets/_Project/Data/Abilities/{asset}.asset");
            if (datos == null) continue;
            datos.animationState = estado;
            EditorUtility.SetDirty(datos);
        }
        foreach (var nombre in new[] { "HeroeArpon", "HeroeMangual" })
        {
            var datos = AssetDatabase.LoadAssetAtPath<CombatantData>($"Assets/_Project/Data/Combatants/{nombre}.asset");
            datos.walkState = "Caminar";
            EditorUtility.SetDirty(datos);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Animaciones] Listo.");
    }

    /// <summary>Solo la Plañidera, pisando sus clips: lo llama PlanideraRig después de rehacer el rig.</summary>
    public static void GenerarPlanidera()
    {
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Project/Animaciones", "Generadas");
        var planidera = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Planidera.prefab");
        Aplicar(planidera.transform, "Assets/_Project/Animaciones/Planidera/Planidera.controller", Planidera, true);
        AssetDatabase.SaveAssets();
    }

    static void Aplicar(Transform raiz, string rutaController, Pose[] poses, bool pisar)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(rutaController);
        var sm = controller.layers[0].stateMachine;
        foreach (var pose in poses)
        {
            string ruta = $"{Dir}/{pose.archivo}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
            if (clip == null || pisar)
            {
                var nuevo = Construir(raiz, pose);
                if (clip == null) AssetDatabase.CreateAsset(nuevo, ruta);
                else { EditorUtility.CopySerialized(nuevo, clip); EditorUtility.SetDirty(clip); }
                clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
            }

            var estado = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == pose.estado);
            if (estado == null) estado = sm.AddState(pose.estado);
            estado.motion = clip;
        }
        EditorUtility.SetDirty(controller);
    }

    static Transform Buscar(Transform raiz, string nombre)
        => raiz.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == nombre);

    static AnimationClip Construir(Transform raiz, Pose pose)
    {
        var clip = new AnimationClip { name = pose.archivo, frameRate = 30 };

        foreach (var giro in pose.giros)
        {
            var hueso = Buscar(raiz, giro.hueso);
            if (hueso == null) { Debug.LogWarning($"[Animaciones] {pose.archivo}: no hay hueso {giro.hueso}"); continue; }
            float reposo = hueso.localEulerAngles.z;
            var claves = new List<Keyframe>();
            for (int i = 0; i + 1 < giro.k.Length; i += 2) claves.Add(new Keyframe(giro.k[i], reposo + giro.k[i + 1]));
            var curva = new AnimationCurve(claves.ToArray());
            for (int i = 0; i < claves.Count; i++) curva.SmoothTangents(i, 0f);
            AnimationUtility.SetEditorCurve(clip,
                EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(hueso, raiz), typeof(Transform), "localEulerAnglesRaw.z"), curva);
        }

        foreach (var mov in pose.mover)
        {
            var hueso = Buscar(raiz, mov.hueso);
            if (hueso == null) { Debug.LogWarning($"[Animaciones] {pose.archivo}: no hay hueso {mov.hueso}"); continue; }
            string ruta = AnimationUtility.CalculateTransformPath(hueso, raiz);
            var cx = new List<Keyframe>();
            var cy = new List<Keyframe>();
            var cz = new List<Keyframe>();
            for (int i = 0; i + 2 < mov.k.Length; i += 3)
            {
                cx.Add(new Keyframe(mov.k[i], hueso.localPosition.x + mov.k[i + 1]));
                cy.Add(new Keyframe(mov.k[i], hueso.localPosition.y + mov.k[i + 2]));
                cz.Add(new Keyframe(mov.k[i], hueso.localPosition.z));
            }
            foreach (var (eje, claves) in new[] { ("x", cx), ("y", cy), ("z", cz) })
            {
                var curva = new AnimationCurve(claves.ToArray());
                for (int i = 0; i < claves.Count; i++) curva.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(ruta, typeof(Transform), "m_LocalPosition." + eje), curva);
            }
        }

        var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = pose.repite;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);
        return clip;
    }
}
