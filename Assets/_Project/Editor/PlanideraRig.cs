using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static RigPorPartes;

/// <summary>
/// Rig de La Plañidera (enemigo del Bosque Profundo): huesos, clips, prefab, ficha propia y su lugar en la
/// segunda pelea del Bosque Profundo. Menú Herramientas → Rig de La Plañidera, o en batch con -executeMethod PlanideraRig.Build.
/// </summary>
public static class PlanideraRig
{
    const string Psb = "Assets/_Project/Sprites/Planidera.psb";
    const string AnimDir = "Assets/_Project/Animaciones/Planidera";
    const string PrefabPath = "Assets/_Project/Prefabs/Enemies/Planidera.prefab";
    const string BaseDataPath = "Assets/_Project/Data/Combatants/EnemigoBosque.asset";
    const string DataPath = "Assets/_Project/Data/Combatants/Planidera.asset";
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string Pelea = "pelea2";
    const float Doc = 925f; // alto del lienzo del PSB, en píxeles (v2: 575×925)

    // v2 (diseño de Alejo): figura encapuchada con guadaña y farol. Flota: el vestido es la raíz y gira desde el ruedo;
    // la capucha gira en el cuello; cada brazo (con su manga) gira en el hombro y lleva la guadaña o el farol.
    static readonly Hueso[] Huesos =
    {
        H(Doc, "H_Vestido", null, 265, 905, 265, 255, "Vestido"),
        H(Doc, "H_Capucha", "H_Vestido", 230, 275, 230, 120, "Capucha"),
        H(Doc, "H_Guadana", "H_Vestido", 165, 265, 80, 325, "Guadana"),
        H(Doc, "H_Farol", "H_Vestido", 295, 235, 300, 420, "Farol"),
    };

    // Dirección: + gira a la izquierda de la pantalla. La guadaña está a la izquierda: + la baja en tajo hacia los héroes.
    static readonly ClipDef[] Clips =
    {
        // Reposo: se mece flotando; el farol se balancea a contratiempo.
        new ClipDef { state = "Idle", file = "Planidera_Idle", length = 2.4f, loop = true, curves = new (string, float[])[]
        {
            ("H_Vestido", new[] { 0f, 1.5f, 0f, -1.5f, 0f }), ("H_Capucha", new[] { 0f, 4f, 0f, -3f, 0f }),
            ("H_Guadana", new[] { 0f, -2f, 0f, 2f, 0f }), ("H_Farol", new[] { 0f, -5f, 0f, 5f, 0f }),
        } },
        // Ataque: levanta la guadaña hacia atrás y la baja en un tajo.
        new ClipDef { state = "Ataque", file = "Planidera_Ataque", length = 0.9f, curves = new (string, float[])[]
        {
            ("H_Guadana", new[] { 0f, -22f, 30f, 12f, 0f }), ("H_Vestido", new[] { 0f, -2f, 4f, 1.5f, 0f }),
            ("H_Capucha", new[] { 0f, -5f, 8f, 3f, 0f }), ("H_Farol", new[] { 0f, 6f, -10f, -4f, 0f }),
        } },
        // Daño: se encoge, la capucha se echa atrás y el farol se sacude.
        new ClipDef { state = "Danio", file = "Planidera_Danio", length = 0.5f, curves = new (string, float[])[]
        {
            ("H_Vestido", new[] { 0f, -4f, -1.5f, 0f }), ("H_Capucha", new[] { 0f, -12f, -4f, 0f }),
            ("H_Guadana", new[] { 0f, 6f, 2f, 0f }), ("H_Farol", new[] { 0f, 15f, -6f, 0f }),
        } },
    };

    [MenuItem("Herramientas/Rig de La Plañidera")]
    public static void Build()
    {
        ConfigurarImportador(Psb);
        ArmarHuesos(Psb, Huesos);
        var controller = CrearAnimaciones(Psb, AnimDir, "Planidera", Clips);

        // Ficha propia, copiada de la del bosque (mismas habilidades) con stats de espectro: menos vida, más rápida.
        bool nueva = AssetDatabase.LoadAssetAtPath<CombatantData>(DataPath) == null;
        if (nueva) AssetDatabase.CopyAsset(BaseDataPath, DataPath);
        var data = AssetDatabase.LoadAssetAtPath<CombatantData>(DataPath);
        var prefab = CrearPrefab(Psb, PrefabPath, "Planidera", data, controller, new Vector3(6f, -0.45f, 4f), 0.7f);
        data.displayName = "Plañidera";
        data.prefab = prefab.GetComponent<CombatantView>();
        data.idleState = "Idle";
        // Las stats las maneja el rebalanceo: solo se ponen si la ficha se acaba de crear.
        if (nueva) { data.stats.maxHp = 36; data.stats.speed = 7; }
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        PonerEnPelea();
        // El controller se rehízo: vuelven los estados de habilidad (Lamento, Mirada) con los huesos nuevos.
        AnimacionesPorPoses.GenerarPlanidera();
        Debug.Log("PlanideraRig listo");
    }

    // La segunda pelea del Bosque Profundo pasa a ser Ciervo Hueco + Plañidera.
    public static void PonerEnPelea()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        // La ficha se carga después de abrir la escena: la referencia de antes queda inválida al cambiar de escena.
        var data = AssetDatabase.LoadAssetAtPath<CombatantData>(DataPath);
        var level = Object.FindFirstObjectByType<LevelController>(FindObjectsInactive.Include);
        if (level == null) { Debug.LogWarning("No hay LevelController en la escena"); return; }
        var so = new SerializedObject(level);
        var points = so.FindProperty("_points");
        for (int i = 0; i < points.arraySize; i++)
        {
            var p = points.GetArrayElementAtIndex(i);
            if (p.FindPropertyRelative("id").stringValue != Pelea) continue;
            var enemies = p.FindPropertyRelative("enemies");
            if (enemies.arraySize < 2) enemies.arraySize = 2;
            enemies.GetArrayElementAtIndex(1).objectReferenceValue = data;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
