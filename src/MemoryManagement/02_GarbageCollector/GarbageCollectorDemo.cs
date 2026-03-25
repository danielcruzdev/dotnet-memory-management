namespace MemoryManagement;

// ─────────────────────────────────────────────────────────
//  Tipos de apoio
// ─────────────────────────────────────────────────────────

/// <summary>Objeto pequeno — candidato natural às gerações 0 e 1.</summary>
class ObjetoPequeno
{
    public int Id { get; }
    public byte[] Dados { get; } = new byte[64]; // 64 bytes — pequeno
    public ObjetoPequeno(int id) => Id = id;
}

/// <summary>
/// Objeto com Finalizer (destrutor em C#).
/// O GC chama o finalizer antes de liberar — mas em 2 passos!
/// </summary>
class ObjetoComFinalizer
{
    public string Nome { get; }
    public ObjetoComFinalizer(string nome) => Nome = nome;

    ~ObjetoComFinalizer()
    {
        // Finalizers são executados em uma thread separada pelo GC.
        // ATENÇÃO: objetos com finalizer sobrevivem 1 coleta extra (Gen 0→1)
        // antes de serem de fato liberados.
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"  🗑️  Finalizer chamado para: {Nome}");
        Console.ResetColor();
    }
}

/// <summary>Objeto grande (>85.000 bytes) → vai direto para o LOH.</summary>
class ObjetoGrande
{
    // Large Object Heap (LOH): objetos ≥ 85.000 bytes são alocados
    // diretamente na Gen 2 e raramente são coletados.
    public byte[] Dados { get; } = new byte[100_000]; // 100 KB → LOH
}

// ─────────────────────────────────────────────────────────
//  Demo principal
// ─────────────────────────────────────────────────────────
public static class GarbageCollectorDemo
{
    public static void Run()
    {
        DemoGeracoes();
        Helpers.Separador();
        DemoFinalizer();
        Helpers.Separador();
        DemoLOH();
        Helpers.Separador();
        DemoEstatisticas();
    }

    // ── 1. Gerações 0, 1 e 2 ─────────────────────────────
    static void DemoGeracoes()
    {
        Console.WriteLine("\n  🔄 Gerações do GC (Gen 0 → Gen 1 → Gen 2)");

        // Recém-criado → Gen 0
        var obj = new ObjetoPequeno(1);
        Console.WriteLine($"\n  Objeto recém-criado → Gen {GC.GetGeneration(obj)}  (esperado: 0)");

        // Força coleta da Gen 0 → objetos que sobrevivem sobem para Gen 1
        GC.Collect(0, GCCollectionMode.Forced, blocking: true);
        Console.WriteLine($"  Após GC.Collect(0)   → Gen {GC.GetGeneration(obj)}  (esperado: 1)");

        // Força coleta da Gen 1 → sobreviventes sobem para Gen 2
        GC.Collect(1, GCCollectionMode.Forced, blocking: true);
        Console.WriteLine($"  Após GC.Collect(1)   → Gen {GC.GetGeneration(obj)}  (esperado: 2)");

        Console.WriteLine("\n  Regra geral:");
        Console.WriteLine("  Gen 0 → objetos novos / de curta duração (coletada com frequência)");
        Console.WriteLine("  Gen 1 → buffer entre Gen 0 e Gen 2");
        Console.WriteLine("  Gen 2 → objetos de longa duração (coletada raramente, mais caro)");

        // Contadores de coletas
        Console.WriteLine($"\n  Coletas realizadas → Gen0: {GC.CollectionCount(0)}  Gen1: {GC.CollectionCount(1)}  Gen2: {GC.CollectionCount(2)}");
    }

    // ── 2. Finalizer ─────────────────────────────────────
    static void DemoFinalizer()
    {
        Console.WriteLine("\n  🏁 Finalizer — objetos com destrutor sobrevivem 1 coleta extra");

        // Criamos o objeto dentro de um método auxiliar para garantir
        // que não existe mais referência na stack quando chamarmos GC.Collect()
        CriarObjetoComFinalizer();

        Console.WriteLine("  Referência saiu de escopo. Chamando GC.Collect()...");
        GC.Collect();
        GC.WaitForPendingFinalizers(); // aguarda a thread de finalização terminar
        GC.Collect();                  // coleta o objeto após o finalizer ter rodado

        Console.WriteLine("  👉 2 coletas são necessárias: 1ª executa o finalizer, 2ª libera a memória");
    }

    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void CriarObjetoComFinalizer()
    {
        // NoInlining garante que o JIT não mantenha a referência "viva" na stack
        _ = new ObjetoComFinalizer("Demo-Finalizer");
    }

    // ── 3. Large Object Heap (LOH) ────────────────────────
    static void DemoLOH()
    {
        Console.WriteLine("\n  🐘 Large Object Heap (LOH) — objetos ≥ 85.000 bytes");

        var antes = GC.GetTotalMemory(false);
        var grande = new ObjetoGrande();
        var depois = GC.GetTotalMemory(false);

        var gen = GC.GetGeneration(grande);
        Console.WriteLine($"  ObjetoGrande (100 KB) → Geração: {gen}  (LOH = Gen 2)");
        Console.WriteLine($"  Memória alocada:        {Helpers.Bytes(depois - antes)}");
        Console.WriteLine("  👉 LOH raramente é compactado → pode gerar fragmentação");

        GC.KeepAlive(grande); // garante que o GC não colete antes desta linha
    }

    // ── 4. Estatísticas do GC ─────────────────────────────
    static void DemoEstatisticas()
    {
        Console.WriteLine("\n  📊 Estatísticas do GC");

        var info = GC.GetGCMemoryInfo();
        Helpers.Print("Heap total comprometido", Helpers.Bytes((long)info.TotalCommittedBytes));
        Helpers.Print("Heap disponível",         Helpers.Bytes((long)info.TotalAvailableMemoryBytes));
        Helpers.Print("Memória total gerenciada", Helpers.Bytes(GC.GetTotalMemory(false)));
        Helpers.Print("Modo do GC (Server?)",     System.Runtime.GCSettings.IsServerGC);
        Helpers.Print("Modo de latência",         System.Runtime.GCSettings.LatencyMode);
    }
}

