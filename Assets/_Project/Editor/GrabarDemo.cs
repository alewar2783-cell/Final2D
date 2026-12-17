using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Graba el video demo de la entrega: entra a Play con <see cref="DemoVideo"/> y graba la Game View con el Unity Recorder
/// (MP4 H.264, 1920×1080, 30 fps constantes, con audio). El Recorder graba a tiempo fijo: si la PC no llega a 30 fps,
/// tarda más pero el video sale sin cuadros perdidos.
/// Menú: Herramientas → Video demo → Grabar / Probar sin grabar.
/// Batch con gráficos: -batchmode -executeMethod GrabarDemo.Batch [-salida informe.txt]
/// </summary>
[InitializeOnLoad]
public static class GrabarDemo
{
    public const string Carpeta = "C:/Tamara/Final2D/Entregable";
    public const string Archivo = "Video_Demo_Gameplay";
    const int Fps = 30;
    const string Escena = "Assets/Scenes/SampleScene.unity";
    const string KModo = "Final2DDemo.modo", KSalida = "Final2DDemo.salida", KBatch = "Final2DDemo.batch", KVideo = "Final2DDemo.video";

    static RecorderController _rec;
    static DemoVideo _demo;

    static GrabarDemo()
    {
        if (SessionState.GetString(KModo, "") == "") return;
        EditorApplication.playModeStateChanged += Cambio;
    }

    [MenuItem("Herramientas/Video demo/Grabar")]
    public static void Grabar() => Empezar("grabar", null, false);

    [MenuItem("Herramientas/Video demo/Probar sin grabar")]
    public static void Probar() => Empezar("probar", null, false);

    // -video carpeta/archivo.mp4 graba en otro lado (pruebas); sin él va a Entregable.
    public static void Batch()
    {
        SessionState.SetString(KVideo, Arg("-video") ?? "");
        Empezar(Arg("-modo") ?? "grabar", Arg("-salida"), true);
    }

    static string Arg(string n)
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, n);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    static void Empezar(string modo, string salida, bool batch)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Demo] ya está en Play"); return; }
        SessionState.SetString(KModo, modo);
        SessionState.SetString(KSalida, salida ?? "");
        SessionState.SetBool(KBatch, batch);
        if (!batch && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { SessionState.EraseString(KModo); return; }
        // La demo empieza desde el menú, sin partida guardada.
        SaveSystem.Delete();
        EditorSceneManager.OpenScene(Escena);
        EditorApplication.playModeStateChanged -= Cambio;
        EditorApplication.playModeStateChanged += Cambio;
        EditorApplication.EnterPlaymode();
    }

    static void Cambio(PlayModeStateChange c)
    {
        string modo = SessionState.GetString(KModo, "");
        if (c == PlayModeStateChange.EnteredPlayMode && modo != "")
        {
            _demo = new GameObject("DemoVideo").AddComponent<DemoVideo>();
            if (modo == "grabar") EmpezarGrabacion();
            EditorApplication.update -= Vigilar;
            EditorApplication.update += Vigilar;
        }
        else if (c == PlayModeStateChange.EnteredEditMode && modo != "")
        {
            bool batch = SessionState.GetBool(KBatch, false);
            SessionState.EraseString(KModo);
            EditorApplication.playModeStateChanged -= Cambio;
            if (batch) EditorApplication.Exit(0);
        }
    }

    static void EmpezarGrabacion()
    {
        string video = SessionState.GetString(KVideo, "");
        string carpeta = video != "" ? Path.GetDirectoryName(video).Replace("\\", "/") : Carpeta;
        string archivo = video != "" ? Path.GetFileNameWithoutExtension(video) : Archivo;
        Directory.CreateDirectory(carpeta);
        var cs = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var m = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        m.name = "Video demo";
        m.Enabled = true;
        m.EncoderSettings = new CoreEncoderSettings
        {
            Codec = CoreEncoderSettings.OutputCodec.MP4,
            EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
        };
        m.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        m.CaptureAudio = true;
        m.FileNameGenerator.Root = OutputPath.Root.Absolute;
        m.FileNameGenerator.Leaf = carpeta;
        m.FileNameGenerator.FileName = archivo;
        cs.AddRecorderSettings(m);
        cs.SetRecordModeToManual();
        cs.FrameRatePlayback = FrameRatePlayback.Constant;
        cs.FrameRate = Fps;
        cs.CapFrameRate = true;
        _rec = new RecorderController(cs);
        _rec.PrepareRecording();
        if (!_rec.StartRecording()) Debug.LogError("[Demo] el Recorder no pudo empezar");
        else Debug.Log($"[Demo] grabando 1920x1080 a {Fps} fps -> {carpeta}/{archivo}.mp4");
    }

    static void Vigilar()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Vigilar; return; }
        if (_demo == null || !_demo.Terminado) return;
        EditorApplication.update -= Vigilar;
        if (_rec != null && _rec.IsRecording()) _rec.StopRecording();
        _rec = null;
        var informe = _demo.Informe + $"DURACION {_demo.Duracion:0.0} s\n";
        Debug.Log("[Demo]\n" + informe);
        string salida = SessionState.GetString(KSalida, "");
        if (salida != "") File.WriteAllText(salida, informe);
        EditorApplication.ExitPlaymode();
    }
}
