using System.Buffers;

namespace MemoryManagement;

public static class ArrayPoolDemo
{
    public static void Run()
    {
        DemoBasico();
        Helpers.Separador();
        DemoComparacao();
        Helpers.Separador();
        DemoBoasePraticas();
    }

    // ── 1. Conceito básico ────────────────────────────────
    static void DemoBasico()
    {
        Console.WriteLine("\n  🏊 ArrayPool<T> — reutilize arrays em vez de recriar");

        // Aluga um array do pool (pode ser MAIOR que o solicitado!)
        byte[] buffer = ArrayPool<byte>.Shared.Rent(1024);

        try
        {
            Console.WriteLine($"  Solicitado: 1024 bytes  |  Recebido: {buffer.Length} bytes");
            Console.WriteLine("  ⚠️  O pool pode retornar um array maior — use apenas o que pediu!");

            // Usa apenas os primeiros 1024 bytes
            var fatia = buffer.AsSpan(0, 1024);
            fatia.Fill(0xAB);

            Helpers.Print("Primeiro byte", $"0x{fatia[0]:X2}");
            Helpers.Print("Último byte",   $"0x{fatia[1023]:X2}");
        }
        finally
        {
            // SEMPRE devolva o array ao pool!
            // clearArray: true → limpa antes de devolver (segurança, mas tem custo)
            ArrayPool<byte>.Shared.Return(buffer, clearArray: false);
            Console.WriteLine("  ✅ Array devolvido ao pool");
        }
    }

    // ── 2. Comparação com new[] ───────────────────────────
    static void DemoComparacao()
    {
        Console.WriteLine("\n  ⏱️  ArrayPool vs new byte[] — impacto no GC");

        const int iteracoes = 10_000;
        const int tamanho = 4096; // 4 KB por buffer

        // COM new[] — cada iteração aloca e abandona um array
        long antes = GC.GetTotalMemory(true);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < iteracoes; i++)
        {
            byte[] buf = new byte[tamanho]; // aloca
            buf[0] = 1;
            // buf é abandonado → vira lixo para o GC
        }
        sw.Stop();
        long aloc1 = GC.GetTotalMemory(false) - antes;
        long tempoNew = sw.ElapsedMilliseconds;

        GC.Collect();
        GC.WaitForPendingFinalizers();

        // COM ArrayPool — reutiliza os arrays
        antes = GC.GetTotalMemory(true);
        sw.Restart();
        for (int i = 0; i < iteracoes; i++)
        {
            byte[] buf = ArrayPool<byte>.Shared.Rent(tamanho);
            buf[0] = 1;
            ArrayPool<byte>.Shared.Return(buf);
        }
        sw.Stop();
        long aloc2 = GC.GetTotalMemory(false) - antes;
        long tempoPool = sw.ElapsedMilliseconds;

        string header  = $"\n  {"Abordagem",-20} {"Tempo (ms)",12} {"Heap alocado",16}";
        string linha   = "  " + new string('─', 52);
        string rowNew  = $"  {"new byte[]",-20} {tempoNew,12} {Helpers.Bytes(aloc1),16}";
        string rowPool = $"  {"ArrayPool.Rent()",-20} {tempoPool,12} {Helpers.Bytes(aloc2),16}";

        Console.WriteLine(header);
        Console.WriteLine(linha);
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(rowNew);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(rowPool);
        Console.ResetColor();
        Console.WriteLine($"\n  👉 ArrayPool reduz drasticamente a pressão no GC em hot paths");
    }

    // ── 3. Boas práticas ──────────────────────────────────
    static void DemoBoasePraticas()
    {
        Console.WriteLine("\n  📋 Boas práticas com ArrayPool<T>:");
        Console.WriteLine("""
  1. Sempre use try/finally para garantir o Return()
  2. Não use o array após devolvê-lo ao pool (outro thread pode pegá-lo)
  3. clearArray: true em dados sensíveis (senhas, tokens)
  4. Use ArrayPool para buffers temporários em hot paths (APIs, parsers)
  5. Para .NET 6+, prefira MemoryPool<T> para mais flexibilidade
  6. Não guarde referência ao array além do escopo de uso
""");

        // Exemplo idiomático com using + Span
        Console.WriteLine("  Exemplo idiomático:");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("""
      var buffer = ArrayPool<byte>.Shared.Rent(tamanho);
      try
      {
          var span = buffer.AsSpan(0, tamanho);
          // ... usar span ...
      }
      finally
      {
          ArrayPool<byte>.Shared.Return(buffer);
      }
""");
        Console.ResetColor();
    }
}

