
namespace MemoryManagement;

public static class SpanDemo
{
    public static void Run()
    {
        DemoBasico();
        Helpers.Separador();
        DemoSliceSemAlocacao();
        Helpers.Separador();
        DemoStackalloc();
        Helpers.Separador();
        DemoParsingSemAlocacao();
    }

    // ── 1. Conceito básico ────────────────────────────────
    static void DemoBasico()
    {
        Console.WriteLine("\n  📐 Span<T> — janela sobre memória já existente, sem cópias");

        int[] array = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

        // Span aponta para o array original — ZERO bytes extras alocados
        Span<int> span = array;

        // Modificar via Span altera o array original
        span[0] = 999;

        Helpers.Print("array[0] após span[0]=999", array[0], ConsoleColor.Green);
        Console.WriteLine("  👉 Span e o array compartilham a MESMA memória");
    }

    // ── 2. Slice sem alocação ─────────────────────────────
    static void DemoSliceSemAlocacao()
    {
        Console.WriteLine("\n  ✂️  Slice com Span — sem copiar dados");

        int[] array = Enumerable.Range(1, 10).ToArray(); // [1..10]

        // Span<T>.Slice(start, length) — janela sobre um sub-intervalo
        // Não aloca um novo array — apenas ajusta ponteiro + comprimento
        Span<int> meio = array.AsSpan(3, 4); // índices 3,4,5,6 → valores 4,5,6,7

        Console.Write("  array completo : ");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(string.Join(", ", array));
        Console.ResetColor();

        Console.Write("  slice (3..7)   : ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(string.Join(", ", meio.ToArray()));
        Console.ResetColor();

        // Compare com o jeito "antigo" que aloca um novo array:
        // int[] subArray = array.Skip(3).Take(4).ToArray(); // ← ALOCA!

        Console.WriteLine("  👉 array.AsSpan(3, 4) = zero alocação vs array.Skip().Take().ToArray()");
    }

    // ── 3. stackalloc com Span ────────────────────────────
    static void DemoStackalloc()
    {
        Console.WriteLine("\n  ⚡ Span<T> + stackalloc — buffer temporário sem pressão no GC");

        // stackalloc aloca memória na Stack; Span<T> é o wrapper seguro
        Span<byte> buffer = stackalloc byte[256];

        // Preenche com valores 0-255
        for (int i = 0; i < buffer.Length; i++)
            buffer[i] = (byte)i;

        byte soma = 0;
        foreach (var b in buffer) soma = (byte)(soma + b);

        Helpers.Print("Tamanho do buffer (stack)", buffer.Length);
        Helpers.Print("Soma dos bytes", soma);
        Console.WriteLine("  👉 256 bytes alocados na Stack → zero GC pressure");
    }

    // ── 4. Parsing de string sem substring (sem alocação) ──
    static void DemoParsingSemAlocacao()
    {
        Console.WriteLine("\n  🔍 Parsing sem alocação com ReadOnlySpan<char>");

        const string csv = "Ana,27,Engenheira";

        // string.Split() → aloca um array de strings + 3 novas strings
        // ReadOnlySpan + IndexOf → zero alocações extras
        ReadOnlySpan<char> restante = csv.AsSpan();

        Console.WriteLine("  Campos extraídos:");
        int campo = 0;
        string[] nomes = { "Nome", "Idade", "Cargo" };

        while (!restante.IsEmpty)
        {
            int virgula = restante.IndexOf(',');
            ReadOnlySpan<char> token = virgula < 0 ? restante : restante[..virgula];

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"    {nomes[campo++]}: {token}");
            Console.ResetColor();

            restante = virgula < 0 ? ReadOnlySpan<char>.Empty : restante[(virgula + 1)..];
        }

        Console.WriteLine("  👉 Nenhuma string nova alocada no Heap — apenas janelas sobre a original");
    }
}

