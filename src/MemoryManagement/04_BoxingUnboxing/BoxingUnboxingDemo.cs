namespace MemoryManagement;

public static class BoxingUnboxingDemo
{
    public static void Run()
    {
        DemoConceito();
        Helpers.Separador();
        DemoCustoPerfomance();
        Helpers.Separador();
        DemoComoEvitar();
    }

    // ── 1. Conceito ───────────────────────────────────────
    static void DemoConceito()
    {
        Console.WriteLine("\n  📦 Boxing — embalar um valor-type no Heap");

        int numero = 42;                  // int na Stack
        object boxed = numero;            // Boxing: copia o int para um objeto no Heap

        Console.WriteLine("\n  Boxing:");
        Helpers.Print("numero (int, Stack)", numero);
        Helpers.Print("boxed  (object, Heap)", boxed);

        Console.WriteLine("\n  Unboxing:");
        int unboxed = (int)boxed;         // Unboxing: extrai de volta para Stack
        Helpers.Print("unboxed (int)", unboxed);

        // IMPORTANTE: boxing cria uma CÓPIA no Heap
        numero = 100;
        Helpers.Print("numero alterado para", numero);
        Helpers.Print("boxed ainda vale",     boxed);
        Console.WriteLine("  👉 Boxing cria cópia — alterar 'numero' NÃO afeta 'boxed'");
    }

    // ── 2. Custo de performance ───────────────────────────
    static void DemoCustoPerfomance()
    {
        Console.WriteLine("\n  ⏱️  Boxing tem custo: alocação no Heap + pressão no GC");

        const int iteracoes = 1_000_000;

        // COM boxing (List<object> guarda object = boxing de int)
        var listaBoxed = new List<object>(iteracoes);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < iteracoes; i++)
            listaBoxed.Add(i); // Boxing a cada iteração!
        sw.Stop();
        long memoriaBoxed = GC.GetTotalMemory(false);
        Helpers.Print($"  List<object> ({iteracoes:N0} ints) tempo", $"{sw.ElapsedMilliseconds} ms", ConsoleColor.Red);

        GC.Collect();

        // SEM boxing (List<int> usa generics → sem boxing)
        var listaInt = new List<int>(iteracoes);
        sw.Restart();
        for (int i = 0; i < iteracoes; i++)
            listaInt.Add(i); // SEM boxing — int fica no array interno da List
        sw.Stop();
        Helpers.Print($"  List<int>    ({iteracoes:N0} ints) tempo", $"{sw.ElapsedMilliseconds} ms", ConsoleColor.Green);

        Console.WriteLine($"\n  👉 List<T> (genérica) evita boxing — use sempre que possível");
    }

    // ── 3. Como evitar boxing ─────────────────────────────
    static void DemoComoEvitar()
    {
        Console.WriteLine("\n  ✅ Como evitar Boxing:");

        Console.WriteLine("""
  1. Use genéricos: List<int> em vez de List<object>
  2. Use interfaces genéricas: IComparable<T> em vez de IComparable
  3. Evite passar structs para parâmetros do tipo 'object'
  4. Cuidado com string.Format("{0}", meuStruct) → causa boxing
     → Prefira interpolação: $"{meuStruct}"  (usa .ToString() direto)
  5. Use 'in' para passar structs grandes sem copiar e sem boxear:
     static void Processar(in PontoStruct p) { ... }
""");
    }
}

