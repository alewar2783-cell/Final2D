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
    const float Doc = 800f; // alto del lienzo del PSB, en píxeles

    // Flota: la falda es la raíz; el torso sale de la cintura; el farol cuelga de la mano derecha.
    static readonly Hueso[] Huesos =
    {
        H(Doc, "H_Falda", null, 441, 530, 441, 790, "Piernas"),
        H(Doc, "H_Torso", "H_Falda", 441, 550, 441, 240, "Torso"),
        H(Doc, "H_Cabeza", "H_Torso", 440, 262, 420, 60, "Cabeza"),
        H(Doc, "H_Brazo_Der", "H_Torso", 432, 286, 222, 378, "Brazo-Der"),
        H(Doc, "H_Farol", "H_Brazo_Der", 160, 515, 160, 789, "Farol"),
        H(Doc, "H_Brazo_Izq", "H_Torso", 548, 300, 460, 440, "Brazo-Izq"),
    };

    static readonly ClipDef[] Clips =
    {
        // Reposo: se mece flotando, el farol se balancea a contratiempo.
        new ClipDef { state = "Idle", file = "Planidera_Idle", length = 2.4f, loop = true, curves = new (string, float[])[]
        {
            ("H_Falda", new[] { 0f, 3f, 0f, -3f, 0f }), ("H_Torso", new[] { 0f, -2f, 0f, 2f, 0f }),
            ("H_Cabeza", new[] { 0f, 5f, 0f, -3f, 0f }), ("H_Brazo_Der", new[] { 0f, 4f, 0f, -3f, 0f }),
            ("H_Farol", new[] { 0f, -8f, 0f, 8f, 0f }), ("H_Brazo_Izq", new[] { 0f, 3f, 0f, -3f, 0f }),
        } },
        // Ataque: levanta el farol y lo descarga hacia adelante.
        new ClipDef { state = "Ataque", file = "Planidera_Ataque", length = 0.9f, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, -6f, 10f, 5f, 0f }), ("H_Cabeza", new[] { 0f, 10f, -10f, -4f, 0f }),
            ("H_Brazo_Der", new[] { 0f, -35f, 25f, 12f, 0f }), ("H_Farol", new[] { 0f, 30f, -45f, -15f, 0f }),
            ("H_Falda", new[] { 0f, 4f, -6f, -2f, 0f }),
        } },
        // Daño: se encoge y el farol se sacude.
        new ClipDef { state = "Danio", file = "Planidera_Danio", length = 0.5f, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, -10f, -4f, 0f }), ("H_Cabeza", new[] { 0f, 12f, 5f, 0f }),
            ("H_Farol", new[] { 0f, 25f, -10f, 0f }), ("H_Brazo_Izq", new[] { 0f, 10f, 4f, 0f }),
        } },
    };

    [MenuItem("Herramientas/Rig de La Plañidera")]
    public static void Build()
    {
        ConfigurarImportador(Psb);
        ArmarHuesos(Psb, Huesos);
        var controller = CrearAnimaciones(Psb, AnimDir, "Planidera", Clips);

        // Ficha propia, copiada de la del bosque (mismas habilidades) con stats de espectro: menos vida, más rápida.
        if (AssetDatabase.LoadAssetAtPath<CombatantData>(DataPath) == null) AssetDatabase.CopyAsset(BaseDataPath, DataPath);
        var data = AssetDatabase.LoadAssetAtPath<CombatantData>(DataPath);
        var prefab = CrearPrefab(Psb, PrefabPath, "Planidera", data, controller, new Vector3(6f, -0.45f, 4f), 0.8f);
        data.displayName = "Plañidera";
        data.prefab = prefab.GetComponent<CombatantView>();
        data.idleState = "Idle";
        data.stats.maxHp = 36;
        data.stats.speed = 7;
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        PonerEnPelea();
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
