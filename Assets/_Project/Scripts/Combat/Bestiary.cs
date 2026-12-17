using System.Collections.Generic;

/// <summary>
/// Lo que el jugador ya vio hacer a cada enemigo. Sirve para mostrar «???» en las habilidades que
/// todavía no usó. Dura mientras el juego esté abierto y se borra con una Nueva Partida.
/// </summary>
public static class Bestiary
{
    private static readonly HashSet<string> Seen = new HashSet<string>();

    private static string Key(string enemy, string abilityId) => enemy + "/" + abilityId;

    public static void Learn(string enemy, string abilityId) => Seen.Add(Key(enemy, abilityId));

    public static bool Knows(string enemy, string abilityId) => Seen.Contains(Key(enemy, abilityId));

    public static void Clear() => Seen.Clear();
}
