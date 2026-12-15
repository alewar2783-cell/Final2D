using UnityEditor;
using UnityEngine;
using static RigPorPartes;

/// <summary>
/// Rig del Ciervo Hueco (enemigo del Bosque Profundo): huesos, clips de reposo / ataque / daño, prefab y ficha.
/// Menú Herramientas → Rig del Ciervo Hueco, o en batch con -executeMethod CiervoRig.Build.
/// </summary>
public static class CiervoRig
{
    const string Psb = "Assets/_Project/Sprites/CiervoHueco.psb";
    const string AnimDir = "Assets/_Project/Animaciones/CiervoHueco";
    const string PrefabPath = "Assets/_Project/Prefabs/Enemies/CiervoHueco.prefab";
    const string DataPath = "Assets/_Project/Data/Combatants/EnemigoBosque.asset";
    const string AbilityPath = "Assets/_Project/Data/Abilities/zarpazo.asset";
    const float Doc = 880f; // alto del lienzo del PSB, en píxeles

    static readonly Hueso[] Huesos =
    {
        H(Doc, "H_Cadera", null, 430, 480, 430, 450, null),
        H(Doc, "H_Torso", "H_Cadera", 430, 470, 340, 290, "Torso"),
        H(Doc, "H_Cuello", "H_Torso", 345, 300, 290, 232, "Cuello"),
        H(Doc, "H_Cabeza", "H_Cuello", 290, 232, 150, 280, "Cabeza"),
        H(Doc, "H_Cornamenta", "H_Cabeza", 300, 180, 300, 60, "Cornamenta"),
        H(Doc, "H_Brazo_Der", "H_Torso", 340, 290, 286, 394, "Brazo-Der"),
        H(Doc, "H_Antebrazo_Der", "H_Brazo_Der", 286, 394, 216, 540, "Antebrazo-Der"),
        H(Doc, "H_Brazo_Izq", "H_Torso", 395, 292, 404, 414, "Brazo-Izq"),
        H(Doc, "H_Antebrazo_Izq", "H_Brazo_Izq", 404, 414, 348, 556, "Antebrazo-Izq"),
        H(Doc, "H_Muslo_Der", "H_Cadera", 379, 448, 347, 570, "Muslo-Der"),
        H(Doc, "H_Pata_Der", "H_Muslo_Der", 347, 570, 369, 740, "Pata-Der"),
        H(Doc, "H_Muslo_Izq", "H_Cadera", 448, 440, 448, 566, "Muslo-Izq"),
        H(Doc, "H_Pata_Izq", "H_Muslo_Izq", 448, 566, 466, 740, "Pata-Izq"),
    };

    static readonly ClipDef[] Clips =
    {
        new ClipDef { state = "Idle", file = "Ciervo_Idle", length = 2f, loop = true, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, 2.5f, 0f }), ("H_Cuello", new[] { 0f, -3f, 0f }), ("H_Cabeza", new[] { 0f, 4f, 0f }),
            ("H_Cornamenta", new[] { 0f, -2f, 0f }), ("H_Brazo_Der", new[] { 0f, 5f, 0f }), ("H_Antebrazo_Der", new[] { 0f, 6f, 0f }),
            ("H_Brazo_Izq", new[] { 0f, -4f, 0f }), ("H_Antebrazo_Izq", new[] { 0f, 5f, 0f }),
        } },
        // Ataque: se encoge, se lanza hacia adelante con un zarpazo del brazo delantero y vuelve.
        new ClipDef { state = "Ataque", file = "Ciervo_Ataque", length = 0.8f, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, -8f, 14f, 10f, 0f }), ("H_Cabeza", new[] { 0f, 10f, -12f, -6f, 0f }),
            ("H_Brazo_Der", new[] { 0f, -70f, 55f, 40f, 0f }), ("H_Antebrazo_Der", new[] { 0f, -30f, 35f, 20f, 0f }),
            ("H_Brazo_Izq", new[] { 0f, -25f, 20f, 10f, 0f }), ("H_Muslo_Der", new[] { 0f, 6f, -10f, -6f, 0f }),
            ("H_Pata_Der", new[] { 0f, -6f, 8f, 4f, 0f }),
        } },
        // Daño: retrocede de golpe y se recompone.
        new ClipDef { state = "Danio", file = "Ciervo_Danio", length = 0.5f, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, -12f, -6f, 0f }), ("H_Cabeza", new[] { 0f, 14f, 6f, 0f }), ("H_Cornamenta", new[] { 0f, 8f, 3f, 0f }),
            ("H_Brazo_Der", new[] { 0f, 20f, 8f, 0f }), ("H_Brazo_Izq", new[] { 0f, 18f, 6f, 0f }),
        } },
    };

    [MenuItem("Herramientas/Rig del Ciervo Hueco")]
    public static void Build()
    {
        ConfigurarImportador(Psb);
        ArmarHuesos(Psb, Huesos);
        var controller = CrearAnimaciones(Psb, AnimDir, "CiervoHueco", Clips);
        var data = AssetDatabase.LoadAssetAtPath<CombatantData>(DataPath);
        // Misma posición que el enemigo provisorio; escala para quedar un poco más alto que los héroes.
        var prefab = CrearPrefab(Psb, PrefabPath, "CiervoHueco", data, controller, new Vector3(6f, -0.45f, 4f), 0.8f);

        data.displayName = "Ciervo Hueco";
        data.prefab = prefab.GetComponent<CombatantView>();
        data.idleState = "Idle";
        EditorUtility.SetDirty(data);
        var zarpazo = AssetDatabase.LoadAssetAtPath<AbilityData>(AbilityPath);
        if (zarpazo != null) { zarpazo.animationState = "Ataque"; EditorUtility.SetDirty(zarpazo); }

        AssetDatabase.SaveAssets();
        Debug.Log("CiervoRig listo");
    }
}
