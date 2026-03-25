namespace MemoryManagement;

// ─────────────────────────────────────────────────────────
//  Tipos de apoio
// ─────────────────────────────────────────────────────────

/// <summary>
/// Simula um recurso não-gerenciado (ex: arquivo, conexão de banco, socket).
/// Implementa o padrão IDisposable completo (Dispose Pattern).
/// </summary>
class RecursoNaoGerenciado : IDisposable
{
    private bool _liberado = false;
    public string Nome { get; }

    public RecursoNaoGerenciado(string nome)
    {
        Nome = nome;
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"    [+] '{nome}' aberto / alocado");
        Console.ResetColor();
    }

    public void Usar()
    {
        if (_liberado) throw new ObjectDisposedException(Nome);
        Console.WriteLine($"    [~] Usando '{Nome}'...");
    }

    // ── Padrão IDisposable completo ───────────────────────
    public void Dispose()
    {
        Dispose(liberandoGerenciado: true);
        GC.SuppressFinalize(this);  // diz ao GC: "não precisa chamar o finalizer"
    }

    protected virtual void Dispose(bool liberandoGerenciado)
    {
        if (_liberado) return;

        if (liberandoGerenciado)
        {
            // libera recursos gerenciados (outros IDisposable)
        }

        // libera recursos NÃO gerenciados (handles, memória nativa, etc.)
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"    [-] '{Nome}' fechado / liberado via Dispose()");
        Console.ResetColor();

        _liberado = true;
    }

    // Finalizer — segurança: chamado pelo GC se Dispose() não foi chamado
    ~RecursoNaoGerenciado()
    {
        Dispose(liberandoGerenciado: false);
        Console.ForegroundColor = ConsoleColor.DarkYellow;
        Console.WriteLine($"    ⚠️  '{Nome}' liberado pelo FINALIZER (esqueceram de chamar Dispose!)");
        Console.ResetColor();
    }
}

/// <summary>
/// Versão assíncrona — IAsyncDisposable para uso com 'await using'.
/// </summary>
class ConexaoAsync : IAsyncDisposable
{
    public string Url { get; }

    public ConexaoAsync(string url)
    {
        Url = url;
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"    [+] Conectado em '{url}'");
        Console.ResetColor();
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Delay(1); // simula fechamento assíncrono (flush, etc.)
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"    [-] Conexão '{Url}' fechada (DisposeAsync)");
        Console.ResetColor();
    }
}

// ─────────────────────────────────────────────────────────
//  Demo principal
// ─────────────────────────────────────────────────────────
public static class DisposableDemo
{
    public static void Run()
    {
        DemoUsingStatement();
        Helpers.Separador();
        DemoUsingDeclaration();
        Helpers.Separador();
        DemoMultiplosRecursos();
        Helpers.Separador();
        DemoAsyncDisposable();
        Helpers.Separador();
        DemoEsqueciDispose();
    }

    // ── 1. using statement (bloco) ────────────────────────
    static void DemoUsingStatement()
    {
        Console.WriteLine("\n  🔒 using statement — Dispose() chamado ao sair do bloco");

        using (var recurso = new RecursoNaoGerenciado("Arquivo.txt"))
        {
            recurso.Usar();
        } // ← Dispose() chamado AUTOMATICAMENTE aqui, mesmo se exception ocorrer
    }

    // ── 2. using declaration (C# 8+) ──────────────────────
    static void DemoUsingDeclaration()
    {
        Console.WriteLine("\n  ✨ using declaration (C# 8+) — mais conciso");

        using var recurso = new RecursoNaoGerenciado("Conexão DB");
        recurso.Usar();
        // Dispose() será chamado ao sair do escopo do método
    }

    // ── 3. Múltiplos recursos ─────────────────────────────
    static void DemoMultiplosRecursos()
    {
        Console.WriteLine("\n  📚 Múltiplos recursos — Dispose na ordem INVERSA de criação");

        using var r1 = new RecursoNaoGerenciado("Stream");
        using var r2 = new RecursoNaoGerenciado("StreamReader");
        using var r3 = new RecursoNaoGerenciado("Buffer");

        r1.Usar();
        r2.Usar();
        r3.Usar();
        // Saindo do método: r3.Dispose() → r2.Dispose() → r1.Dispose()
    }

    // ── 4. IAsyncDisposable ───────────────────────────────
    static void DemoAsyncDisposable()
    {
        Console.WriteLine("\n  ⏳ IAsyncDisposable — para recursos com fechamento assíncrono");

        FecharConexaoAsync().GetAwaiter().GetResult();
    }

    static async Task FecharConexaoAsync()
    {
        await using var conn = new ConexaoAsync("https://api.exemplo.com");
        Console.WriteLine("    [~] Fazendo requisição...");
        await Task.Delay(1);
        // await DisposeAsync() é chamado automaticamente
    }

    // ── 5. Esqueci de chamar Dispose ──────────────────────
    static void DemoEsqueciDispose()
    {
        Console.WriteLine("\n  ⚠️  O que acontece se esquecer de chamar Dispose()?");

        EsqueciDispose();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        Console.WriteLine("  👆 O Finalizer salvou, mas causou delay (2 coletas do GC)");
        Console.WriteLine("  ❌ Nunca confie no Finalizer — sempre chame Dispose() / use 'using'");
    }

    [System.Runtime.CompilerServices.MethodImpl(
        System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void EsqueciDispose()
    {
        _ = new RecursoNaoGerenciado("Recurso-Órfão");
        // Dispose() NUNCA chamado — o finalizer terá que fazer o trabalho
    }
}

