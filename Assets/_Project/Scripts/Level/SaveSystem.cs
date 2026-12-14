using System;
using System.IO;
using UnityEngine;

/// <summary>Foto del recorrido en un momento dado.</summary>
[Serializable]
public class LevelSnapshot
{
    public float position;
    public float furthest;
    public float torch;
    public string[] resolved;
    public int[] heroHp;
    public int damageBonus;
}

[Serializable]
public class SaveFile
{
    public LevelSnapshot current;
    public LevelSnapshot checkpoint; // estado al entrar en la zona
}

/// <summary>Un solo espacio de guardado en disco.</summary>
public static class SaveSystem
{
    private static string _filePath;

    public static string FilePath
    {
        get => _filePath ?? (_filePath = Path.Combine(Application.persistentDataPath, "partida.json"));
        set => _filePath = value;
    }

    /// <summary>Devuelve null si no hay partida o el archivo está dañado.</summary>
    public static SaveFile Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            var save = JsonUtility.FromJson<SaveFile>(File.ReadAllText(FilePath));
            return IsValid(save?.current) && IsValid(save.checkpoint) ? save : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] No se pudo leer la partida: {e.Message}");
            return null;
        }
    }

    private static bool IsValid(LevelSnapshot s) => s != null && s.heroHp != null && s.heroHp.Length > 0;

    public static void Write(SaveFile save)
    {
        try
        {
            // Se escribe aparte y se reemplaza: cerrar a mitad no rompe la partida anterior.
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(save));
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
            else File.Move(temp, FilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] No se pudo guardar la partida: {e.Message}");
        }
    }

    public static void Delete()
    {
        try
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] No se pudo borrar la partida: {e.Message}");
        }
    }
}
