namespace MemoryManagement;

public static class Helpers
{
    public static void PrintHeader(string titulo)
    {
        var linha = new string('═', titulo.Length + 4);
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\n╔{linha}╗");
        Console.WriteLine($"║  {titulo}  ║");
        Console.WriteLine($"╚{linha}╝");
        Console.ResetColor();
    }

    public static void Print(string label, object valor, ConsoleColor cor = ConsoleColor.Yellow)
    {
        Console.Write($"  {label}: ");
        Console.ForegroundColor = cor;
        Console.WriteLine(valor);
        Console.ResetColor();
    }

    public static void Separador() => Console.WriteLine("  " + new string('─', 50));

    public static string Bytes(long bytes) =>
        bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            _ => $"{bytes / (1024.0 * 1024):F1} MB"
        };
}

