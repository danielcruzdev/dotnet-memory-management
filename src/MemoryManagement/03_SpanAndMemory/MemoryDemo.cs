namespace MemoryManagement;

public static class MemoryDemo
{
    public static void Run()
    {
        DemoBasico();
        Helpers.Separador();
        DemoAssincrono();
        Helpers.Separador();
        DemoMemoryVsSpan();
    }

    // ── 1. Conceito básico ────────────────────────────────
    static void DemoBasico()
    {
        Console.WriteLine("\n  🧠 Memory<T> — como Span<T>, mas pode ser usada em campos e async");

        int[] array = { 10, 20, 30, 40, 50 };

        // Memory<T> pode ser armazenada em campos de classe, listas, etc.
        // Span<T> NÃO pode (é um ref struct, só vive na Stack).
        Memory<int> memoria = array;
        Memory<int> fatia = memoria.Slice(1, 3); // [20, 30, 40]

        // Para operar, converta para Span<T>
        Span<int> span = fatia.Span;
        span[0] = 999; // modifica o array original

        Console.Write("  Array após modificar via Memory: ");
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(string.Join(", ", array)); // [10, 999, 30, 40, 50]
        Console.ResetColor();
        Console.WriteLine("  👉 Memory.Slice() também é zero-cópia");
    }

    // ── 2. Uso assíncrono ─────────────────────────────────
    static void DemoAssincrono()
    {
        Console.WriteLine("\n  ⏳ Memory<T> em métodos async (Span<T> não pode ser await-ada)");

        // Executamos de forma síncrona para manter o exemplo simples
        var resultado = ProcessarAsync(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }).GetAwaiter().GetResult();
        Helpers.Print("Soma dos bytes processados", resultado);
        Console.WriteLine("  👉 Memory<T> atravessa pontos de 'await' — Span<T> não consegue");
    }

    static async Task<int> ProcessarAsync(byte[] dados)
    {
        // Memory<T> pode ser passada para métodos async sem problema.
        // Span<T> (ref struct) não pode ser usado após um 'await' em C# 12.
        // Padrão: use o Span ANTES do await, ou delegue para método síncrono.
        Memory<byte> memoria = dados;

        await Task.Delay(1); // simula I/O assíncrono (ex: ler da rede)

        // Delega o trabalho com Span a um método síncrono
        return SomarBytes(memoria);
    }

    // Método síncrono pode usar Span<T> livremente
    static int SomarBytes(Memory<byte> memoria)
    {
        int soma = 0;
        foreach (var b in memoria.Span)
            soma += b;
        return soma;
    }

    // ── 3. Diferença Memory vs Span ───────────────────────
    static void DemoMemoryVsSpan()
    {
        Console.WriteLine("\n  ⚖️  Memory<T> vs Span<T> — quando usar cada um?");

        Console.WriteLine("""
  ┌─────────────────────────────┬──────────────┬──────────────┐
  │ Característica              │   Span<T>    │  Memory<T>   │
  ├─────────────────────────────┼──────────────┼──────────────┤
  │ Vive na Stack (ref struct)  │      ✅      │      ❌      │
  │ Pode ser campo de classe    │      ❌      │      ✅      │
  │ Funciona com async/await    │      ❌      │      ✅      │
  │ Suporta stackalloc          │      ✅      │      ❌      │
  │ Acesso direto sem overhead  │      ✅      │  via .Span   │
  │ Pode ser guardada em lista  │      ❌      │      ✅      │
  └─────────────────────────────┴──────────────┴──────────────┘
""");
        Console.WriteLine("  👉 Prefira Span<T> para sync; use Memory<T> quando precisar de async ou armazenar");
    }
}

