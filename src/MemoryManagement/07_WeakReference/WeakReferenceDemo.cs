using System.Text;

namespace MemoryManagement;

public static class WeakReferenceDemo
{
    public static void Run()
    {
        DemoConceito();
        Helpers.Separador();
        DemoCache();
        Helpers.Separador();
        DemoCondicionalAlive();
    }

    // ── 1. Conceito ───────────────────────────────────────
    static void DemoConceito()
    {
        Console.WriteLine("\n  🕸️  WeakReference<T> — referência que não impede o GC de coletar");

        var obj = new StringBuilder("Dados importantes");

        // WeakReference<T> não "segura" o objeto — o GC pode coletá-lo livremente
        var weak = new WeakReference<StringBuilder>(obj);

        // Enquanto 'obj' (referência forte) existe, TryGetTarget() funciona
        if (weak.TryGetTarget(out var alvo))
        {
            Helpers.Print("Objeto acessível via WeakRef", alvo.ToString(), ConsoleColor.Green);
        }

        // Remove a referência forte → objeto fica elegível para coleta
        obj = null!;
        GC.Collect();
        GC.WaitForPendingFinalizers();

        if (weak.TryGetTarget(out _))
            Console.WriteLine("  Objeto ainda vivo (raro, depende do GC)");
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  ❌ Objeto foi coletado pelo GC!");
            Console.ResetColor();
        }

        Console.WriteLine("  👉 WeakReference não conta como referência viva para o GC");
    }

    // ── 2. Cache com WeakReference ────────────────────────
    static void DemoCache()
    {
        Console.WriteLine("\n  🗄️  WeakReference como cache leve (auto-expira com o GC)");

        var cache = new Dictionary<string, WeakReference<byte[]>>();

        // Adiciona item grande ao cache
        byte[] dadosGrandes = new byte[50_000];
        new Random().NextBytes(dadosGrandes);
        cache["relatorio"] = new WeakReference<byte[]>(dadosGrandes);

        // Simula uso
        if (cache["relatorio"].TryGetTarget(out var dados))
        {
            Helpers.Print("Cache hit!", $"{dados.Length:N0} bytes disponíveis", ConsoleColor.Green);
        }

        // Simula pressão de memória (outra parte do sistema alocou muito)
        dadosGrandes = null!; // remove referência forte
        GC.Collect();

        // Tenta acessar do cache novamente
        if (cache["relatorio"].TryGetTarget(out _))
            Console.WriteLine("  Cache ainda válido");
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  Cache miss → GC coletou. Recalcular/recarregar os dados...");
            Console.ResetColor();
        }

        Console.WriteLine("  👉 O cache se auto-esvazia sob pressão de memória — sem vazamento!");
    }

    // ── 3. Verificação condicional ────────────────────────
    static void DemoCondicionalAlive()
    {
        Console.WriteLine("\n  🔁 Padrão de uso seguro — sempre verifique TryGetTarget");

        var fraco = CriarReferencia();
        GC.Collect();

        // Padrão correto: TryGetTarget dentro de if
        if (fraco.TryGetTarget(out var obj))
        {
            Console.WriteLine($"  Objeto vivo: {obj}");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  Objeto foi coletado — trate o caso de miss adequadamente");
            Console.ResetColor();
        }

        Console.WriteLine("\n  📋 Quando usar WeakReference<T>:");
        Console.WriteLine("""
  ✅ Caches que devem ceder memória sob pressão
  ✅ Observers/event handlers para evitar memory leaks
  ✅ Objetos opcionais que podem ser recriados
  ❌ Objetos críticos que NUNCA podem ser perdidos
""");
    }

    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static WeakReference<string> CriarReferencia()
    {
        return new WeakReference<string>(new string('X', 1000));
    }
}

