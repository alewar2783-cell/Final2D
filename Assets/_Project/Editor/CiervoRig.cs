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
    const float Doc = 880f; // alto del lienzo del PSB, en píxeles (800×880)

    // Rig v2 (ciervo rediseñado, 20 piezas): cada pieza es un hueso con su pivote en la articulación con el padre.
    // Las coordenadas salen del armado del PSB (lienzo 800×880, y hacia abajo).
    static readonly Hueso[] Huesos =
    {
        H(Doc, "H_Vientre", null, 465.8f, 413.8f, 452, 369, "Vientre"),
        H(Doc, "H_Torso", "H_Vientre", 452.2f, 368.8f, 319, 327, "Torso"),
        H(Doc, "H_Cuello", "H_Torso", 318.6f, 327.4f, 226, 326, "Cuello"),
        H(Doc, "H_Cabeza", "H_Cuello", 225.9f, 326.5f, 184, 302, "Cabeza"),
        H(Doc, "H_Mandibula", "H_Cabeza", 221.4f, 344.5f, 166, 336, "Mandibula"),
        H(Doc, "H_Oreja", "H_Cabeza", 239.4f, 259, 272, 253, "Oreja"),
        H(Doc, "H_Cornamenta_1", "H_Cabeza", 194.4f, 250, 210, 164, "Cornamenta-1"),
        H(Doc, "H_Cornamenta_2", "H_Cabeza", 225.9f, 254.5f, 334, 166, "Cornamenta-2"),
        H(Doc, "H_Musgo_2", "H_Cabeza", 257.4f, 313, 251, 342, "Musgo-2"),
        H(Doc, "H_Brazo_Der", "H_Torso", 399.7f, 255.8f, 406, 381, "Brazo-Der"),
        H(Doc, "H_Antebrazo_Der", "H_Brazo_Der", 405.6f, 380.8f, 392, 538, "Antebrazo-Der"),
        H(Doc, "H_Mano_Der", "H_Antebrazo_Der", 391.9f, 537.7f, 378, 596, "Mano-Der"),
        H(Doc, "H_Musgo_1", "H_Torso", 383.8f, 195.3f, 402, 212, "Musgo-1"),
        H(Doc, "H_Brazo_Izq", "H_Torso", 318.6f, 327.4f, 325, 453, "Brazo-Izq"),
        H(Doc, "H_Antebrazo_Izq", "H_Brazo_Izq", 325.1f, 453.3f, 212, 550, "Antebrazo-Izq"),
        H(Doc, "H_Mano_Izq", "H_Antebrazo_Izq", 212.1f, 549.9f, 188, 604, "Mano-Izq"),
        H(Doc, "H_Muslo_Der", "H_Vientre", 501.8f, 458.8f, 568, 557, "Muslo-Der"),
        H(Doc, "H_Pata_Der", "H_Muslo_Der", 567.5f, 557.2f, 570, 628, "Pata-Der"),
        H(Doc, "H_Muslo_Izq", "H_Vientre", 447.8f, 481.2f, 453, 596, "Muslo-Izq"),
        H(Doc, "H_Pata_Izq", "H_Muslo_Izq", 453, 596.3f, 436, 669, "Pata-Izq"),
    };

    // El torso gira poco (máx. 4°) para que no se despegue del vientre; el movimiento lo llevan cuello y cabeza.
    // Giros en grados que se suman al reposo. En Unity el giro positivo es antihorario: con el ciervo mirando a la
    // izquierda, un giro positivo lleva hacia atrás las extremidades que cuelgan y abre la mandíbula.
    static readonly ClipDef[] Clips =
    {
        // Reposo: respira, la cabeza y los brazos se mecen y la oreja se sacude.
        new ClipDef { state = "Idle", file = "Ciervo_Idle", length = 2f, loop = true, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, 1f, 0f }), ("H_Cuello", new[] { 0f, -2f, 0f }), ("H_Cabeza", new[] { 0f, 4f, 0f }),
            ("H_Mandibula", new[] { 0f, 3f, 0f }), ("H_Oreja", new[] { 0f, 8f, 0f }),
            ("H_Brazo_Der", new[] { 0f, 4f, 0f }), ("H_Antebrazo_Der", new[] { 0f, 5f, 0f }), ("H_Mano_Der", new[] { 0f, -4f, 0f }),
            ("H_Brazo_Izq", new[] { 0f, -4f, 0f }), ("H_Antebrazo_Izq", new[] { 0f, 5f, 0f }), ("H_Mano_Izq", new[] { 0f, 4f, 0f }),
        } },
        // Ataque: se echa hacia atrás, abre la mandíbula y descarga un zarpazo con el brazo delantero.
        new ClipDef { state = "Ataque", file = "Ciervo_Ataque", length = 0.8f, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, -3f, 4f, 2f, 0f }), ("H_Cuello", new[] { 0f, -6f, 4f, 2f, 0f }), ("H_Cabeza", new[] { 0f, -6f, -4f, -2f, 0f }),
            ("H_Mandibula", new[] { 0f, 20f, 35f, 10f, 0f }),
            ("H_Brazo_Der", new[] { 0f, 40f, -60f, -30f, 0f }), ("H_Antebrazo_Der", new[] { 0f, 25f, -35f, -15f, 0f }),
            ("H_Mano_Der", new[] { 0f, 15f, -20f, -8f, 0f }),
            ("H_Brazo_Izq", new[] { 0f, 20f, -25f, -10f, 0f }), ("H_Antebrazo_Izq", new[] { 0f, 10f, -15f, -5f, 0f }),
            ("H_Muslo_Der", new[] { 0f, 6f, -10f, -6f, 0f }), ("H_Pata_Der", new[] { 0f, -6f, 8f, 4f, 0f }),
        } },
        // Daño: retrocede de golpe, abre la mandíbula y se recompone.
        new ClipDef { state = "Danio", file = "Ciervo_Danio", length = 0.5f, curves = new (string, float[])[]
        {
            ("H_Torso", new[] { 0f, -4f, -2f, 0f }), ("H_Cuello", new[] { 0f, -8f, -3f, 0f }), ("H_Cabeza", new[] { 0f, -12f, -5f, 0f }), ("H_Mandibula", new[] { 0f, 25f, 10f, 0f }),
            ("H_Oreja", new[] { 0f, -15f, -5f, 0f }),
            ("H_Brazo_Der", new[] { 0f, 25f, 10f, 0f }), ("H_Brazo_Izq", new[] { 0f, 22f, 8f, 0f }),
            ("H_Antebrazo_Der", new[] { 0f, 15f, 5f, 0f }), ("H_Antebrazo_Izq", new[] { 0f, 15f, 5f, 0f }),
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
