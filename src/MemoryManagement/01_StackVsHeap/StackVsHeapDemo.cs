namespace MemoryManagement;

// ─────────────────────────────────────────────────────────
//  Tipos de apoio para o demo
// ─────────────────────────────────────────────────────────

/// <summary>
/// STRUCT → vive na Stack.
/// É copiada quando passada para um método ou atribuída a outra variável.
/// </summary>
struct PontoStruct
{
    public int X;
    public int Y;
    public override string ToString() => $"({X}, {Y})";
}

/// <summary>
/// CLASS → vive no Heap.
/// A variável guarda apenas uma REFERÊNCIA (endereço) para o objeto real.
/// </summary>
class PontoClass
{
    public int X;
    public int Y;
    public override string ToString() => $"({X}, {Y})";
}

// ─────────────────────────────────────────────────────────
//  Demo principal
// ─────────────────────────────────────────────────────────
public static class StackVsHeapDemo
{
    public static void Run()
    {
        DemoStruct();
        Helpers.Separador();
        DemoClass();
        Helpers.Separador();
        DemoStackalloc();
    }

    // ── 1. Struct (Stack) ─────────────────────────────────
    static void DemoStruct()
    {
        Console.WriteLine("\n  📦 STRUCT — cópia por valor (Stack)");

        var original = new PontoStruct { X = 1, Y = 2 };
        var copia = original;   // ← cópia completa é criada na stack
        copia.X = 99;

        // original NÃO foi alterado
        Helpers.Print("original (struct)", original, ConsoleColor.Green);
        Helpers.Print("copia    (struct)", copia,    ConsoleColor.Red);
        Console.WriteLine("  👉 Alterar 'copia' NÃO afeta 'original'");
    }

    // ── 2. Class (Heap) ──────────────────────────────────
    static void DemoClass()
    {
        Console.WriteLine("\n  🏗️  CLASS — cópia por referência (Heap)");

        var original = new PontoClass { X = 1, Y = 2 };
        var alias = original;   // ← ambas apontam para o MESMO objeto no Heap
        alias.X = 99;

        // original FOI alterado porque alias é apenas outro nome para o mesmo objeto
        Helpers.Print("original (class)", original, ConsoleColor.Green);
        Helpers.Print("alias    (class)", alias,    ConsoleColor.Red);
        Console.WriteLine("  👉 Alterar via 'alias' AFETA 'original' — mesma referência!");
    }

    // ── 3. stackalloc — array diretamente na Stack ────────
    static void DemoStackalloc()
    {
        Console.WriteLine("\n  ⚡ stackalloc — array sem alocação no Heap");

        // stackalloc retorna um Span<T> que aponta para memória na Stack
        // Sem GC overhead! O bloco é liberado automaticamente ao sair do método.
        Span<int> numeros = stackalloc int[5] { 10, 20, 30, 40, 50 };

        Console.Write("  Valores no stackalloc: ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(string.Join(", ", numeros.ToArray()));
        Console.ResetColor();

        long memoriaAntes = GC.GetTotalMemory(false);
        // Em um array normal: new int[5] → aloca no Heap
        int[] arrayHeap = new int[5] { 10, 20, 30, 40, 50 };
        long memoriaDepois = GC.GetTotalMemory(false);

        Helpers.Print("Heap alocado para int[5]", Helpers.Bytes(memoriaDepois - memoriaAntes), ConsoleColor.Magenta);
        Console.WriteLine("  👉 stackalloc: zero alocação no Heap, zero pressão no GC");
    }
}

