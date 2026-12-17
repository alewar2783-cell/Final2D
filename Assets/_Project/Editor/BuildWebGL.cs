using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Build WebGL de la entrega en Entregable/Juego_WebGL.
/// Menú Herramientas → Build WebGL, o en batch con -executeMethod BuildWebGL.Build.
/// Usa Gzip con descompresión de respaldo, así funciona en cualquier servidor (itch.io, GitHub Pages, servidor local)
/// sin configurar encabezados. Desde file:// el navegador no la deja cargar: hay que servirla.
/// </summary>
public static class BuildWebGL
{
    const string Salida = "Entregable/Juego_WebGL";
    const string Titulo = "La Cripta del Bosque";

    [MenuItem("Herramientas/Build WebGL")]
    public static void Build()
    {
        // El nombre del producto se cambia solo para la build (título de la página) y se restaura después,
        // para no mover la carpeta de guardado de la versión de escritorio.
        string nombreAnterior = PlayerSettings.productName;
        var compresionAnterior = PlayerSettings.WebGL.compressionFormat;
        bool respaldoAnterior = PlayerSettings.WebGL.decompressionFallback;
        try
        {
            PlayerSettings.productName = Titulo;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            var opciones = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = Salida,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var reporte = BuildPipeline.BuildPlayer(opciones);
            var resumen = reporte.summary;
            Debug.Log($"BuildWebGL: {resumen.result}, {resumen.totalSize / (1024 * 1024)} MB, {resumen.totalErrors} errores");
            if (Application.isBatchMode && resumen.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
        finally
        {
            PlayerSettings.productName = nombreAnterior;
            PlayerSettings.WebGL.compressionFormat = compresionAnterior;
            PlayerSettings.WebGL.decompressionFallback = respaldoAnterior;
            AssetDatabase.SaveAssets();
        }
    }
}
