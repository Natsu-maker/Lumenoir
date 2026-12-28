namespace Lumenoir.Engine;

public static class Log
{
    public static void Info(string msg) => Console.WriteLine($"[Lumenoir] {msg}");
    public static void Warn(string msg) => Console.WriteLine($"[Lumenoir:WARN] {msg}");
    public static void Error(string msg) => Console.WriteLine($"[Lumenoir:ERR] {msg}");
}
