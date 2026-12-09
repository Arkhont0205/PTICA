using System.IO;

namespace PTICA.Data;

// Класс ScenePaths: хранит пути к файлам сцен.
public static class ScenePaths
{
    public const string Root = "Assets/Scenes";
    public const string Default = Root + "/test-2d.json";

    public static string Full(string relative) =>
        Path.Combine(AppContext.BaseDirectory, relative);

    public static bool Exists(string relative) =>
        File.Exists(Full(relative));

    public static void EnsureRoot()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, Root);
        Directory.CreateDirectory(dir);
    }
}
