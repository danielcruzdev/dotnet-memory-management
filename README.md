# 🧠 .NET Memory Management — Guia Completo

> Um projeto prático com exemplos executáveis para entender como o .NET gerencia memória.  
> Cada conceito tem código real que você pode rodar e ver o resultado no terminal.

---

## 📋 Índice

1. [Como rodar o projeto](#-como-rodar-o-projeto)
2. [Stack vs Heap](#-stack-vs-heap)
3. [Garbage Collector — Gen 0, 1 e 2](#-garbage-collector--gen-0-1-e-2)
4. [Span\<T\>](#-spant)
5. [Memory\<T\>](#-memoryt)
6. [Boxing & Unboxing](#-boxing--unboxing)
7. [IDisposable & using](#-idisposable--using)
8. [ArrayPool\<T\>](#-arraypoolt)
9. [WeakReference\<T\>](#-weakreferencet)
10. [Resumo Geral](#-resumo-geral)

---

## 🚀 Como rodar o projeto

```bash
git clone <repo>
cd dotnet-memory-management/src/MemoryManagement
dotnet run
```

> Requisito: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

---

## 📦 Stack vs Heap

### O que são?

Pense na memória do seu programa como dois "armários" diferentes:

```
┌─────────────────────────────────────────────────────────────┐
│                         MEMÓRIA RAM                         │
│                                                             │
│  ┌──────────────────────┐   ┌──────────────────────────┐   │
│  │        STACK         │   │          HEAP            │   │
│  │  (Pilha)             │   │  (Monte)                 │   │
│  │                      │   │                          │   │
│  │  ✅ Rápida           │   │  ✅ Grande               │   │
│  │  ✅ Automática       │   │  ✅ Flexível             │   │
│  │  ✅ Tamanho fixo     │   │  ✅ Tamanho dinâmico     │   │
│  │  ❌ Limitada (~1MB)  │   │  ❌ Mais lenta           │   │
│  │  ❌ Só tipos simples │   │  ❌ Precisa do GC        │   │
│  │                      │   │                          │   │
│  │  int, double, bool   │   │  objetos, arrays,        │   │
│  │  struct, char        │   │  strings, classes        │   │
│  └──────────────────────┘   └──────────────────────────┘   │
└─────────────────────────────────────────────────────────────┘
```

### Stack — A Pilha

A Stack funciona como uma pilha de pratos: o último que entra é o primeiro que sai.

- Cada vez que um método é chamado, um "bloco" (stack frame) é empilhado
- Quando o método termina, o bloco é desempilhado automaticamente — **zero trabalho extra**
- Tipos que vivem na Stack: `int`, `double`, `bool`, `char`, `struct`

```csharp
void MeuMetodo()
{
    int x = 10;       // 'x' vive na Stack
    double y = 3.14;  // 'y' vive na Stack
    // quando o método termina → x e y somem automaticamente
}
```

### Heap — O Monte

O Heap é uma área maior e mais flexível para objetos que precisam viver além de um método.

- Objetos de `class` sempre vão para o Heap
- A variável na Stack guarda apenas o **endereço** (referência) do objeto no Heap
- O **Garbage Collector** é responsável por limpar o que não é mais usado

```csharp
void MeuMetodo()
{
    var pessoa = new Pessoa("Ana");
    //  ↑ stack: guarda endereço     Heap: { Nome = "Ana" }
}
// pessoa (endereço) some da Stack, mas o objeto no Heap
// aguarda o GC passar e limpá-lo
```

### Struct vs Class — A diferença prática

```
STRUCT (cópia por valor):
┌────────┐   atribuição   ┌────────┐
│ ponto1 │ ─────────────► │ ponto2 │   (cópia independente)
│ X=1    │                │ X=1    │
│ Y=2    │                │ Y=2    │
└────────┘                └────────┘
Alterar ponto2.X NÃO afeta ponto1

CLASS (cópia por referência):
┌─────────┐               ┌──────────────┐
│ ref1    │─────────────► │  Objeto Heap │
└─────────┘               │  X=1, Y=2    │
┌─────────┐               └──────────────┘
│ ref2    │─────────────►        ↑
└─────────┘           mesma localização!
Alterar via ref2 AFETA ref1 — apontam para o mesmo objeto!
```

```csharp
// STRUCT — cópia independente
var p1 = new PontoStruct { X = 1, Y = 2 };
var p2 = p1;    // cópia completa
p2.X = 99;
Console.WriteLine(p1.X); // 1 — p1 não mudou!

// CLASS — referência compartilhada
var c1 = new PontoClass { X = 1, Y = 2 };
var c2 = c1;    // mesmo objeto
c2.X = 99;
Console.WriteLine(c1.X); // 99 — c1 também mudou!
```

### `stackalloc` — Array direto na Stack

```csharp
// Cria um array de 256 bytes DIRETO na Stack — zero alocação no Heap
Span<int> numeros = stackalloc int[5] { 10, 20, 30, 40, 50 };
// Liberado automaticamente ao sair do método — sem GC!
```

> 📁 **Código:** [`01_StackVsHeap/StackVsHeapDemo.cs`](src/MemoryManagement/01_StackVsHeap/StackVsHeapDemo.cs)

---

## 🗑️ Garbage Collector — Gen 0, 1 e 2

### O que é o GC?

O Garbage Collector é o "zelador" do seu programa. Ele fica de olho nos objetos no Heap e, quando ninguém mais usa um objeto, o GC o remove e libera a memória.

**Você não precisa liberar memória manualmente** — o GC faz isso por você. Mas entender como ele funciona ajuda a escrever código mais rápido.

### As Três Gerações

O GC divide os objetos em 3 "gerações" baseado em quanto tempo eles vivem:

```
┌─────────────────────────────────────────────────────────────────┐
│                    HEAP GERENCIADO                              │
│                                                                 │
│  ┌──────────────┐  ┌──────────────┐  ┌────────────────────┐   │
│  │   Gen 0      │  │   Gen 1      │  │       Gen 2        │   │
│  │  (bebês)     │  │  (jovens)    │  │  (veteranos + LOH) │   │
│  │              │  │              │  │                    │   │
│  │ Novos objetos│  │ Sobreviveram │  │ Sobreviveram       │   │
│  │ ~256 KB      │  │ 1 coleta     │  │ 2+ coletas         │   │
│  │              │  │              │  │ Obj grandes (>85KB)│   │
│  │ Coletada:    │  │ Coletada:    │  │ Coletada:          │   │
│  │ MUITAS vezes │  │ às vezes     │  │ RARAMENTE          │   │
│  │ (mais rápido)│  │              │  │ (mais caro!)       │   │
│  └──────────────┘  └──────────────┘  └────────────────────┘   │
│        │                  │                                     │
│        └── sobreviveu? ──►│── sobreviveu? ──────────────────►  │
└─────────────────────────────────────────────────────────────────┘
```

### Como funciona na prática?

```csharp
var obj = new ObjetoPequeno();
// GC.GetGeneration(obj) → 0  (recém nascido na Gen 0)

GC.Collect(0); // força coleta da Gen 0
// Se 'obj' ainda está sendo usado → promovido para Gen 1
// GC.GetGeneration(obj) → 1

GC.Collect(1); // força coleta da Gen 1
// GC.GetGeneration(obj) → 2
```

### A regra de ouro

| Geração | Quem vai? | Frequência de coleta | Custo |
|---------|-----------|----------------------|-------|
| **Gen 0** | Objetos novos | Alta (milissegundos) | Baixo |
| **Gen 1** | Sobreviveram 1 coleta | Média | Médio |
| **Gen 2** | Objetos antigos | Baixa (segundos/minutos) | Alto |

> 💡 **Dica:** Objetos de curta duração (criados e descartados em um método) são ótimos — eles vivem e morrem na Gen 0, que é a mais barata de coletar.

### Finalizers (Destrutores)

Se um objeto tem um finalizer (`~MinhaClasse()`), o GC precisa de **duas coletas** para liberá-lo:

```
Coleta 1: GC identifica que não há mais referências
          → coloca o objeto na "fila de finalização"
          → NÃO libera ainda

Fila de finalização: finalizer é executado (~MeuObjeto() roda)

Coleta 2: agora sim — memória é liberada
```

```csharp
class ComFinalizer
{
    ~ComFinalizer()
    {
        // ⚠️ Isso faz o objeto "sobreviver" uma coleta extra!
        // Use IDisposable + GC.SuppressFinalize() para evitar isso
        Console.WriteLine("Finalizer chamado");
    }
}
```

### Large Object Heap (LOH)

Objetos com **85.000 bytes ou mais** vão direto para uma área especial chamada LOH (Large Object Heap), que sempre é tratada como Gen 2:

```csharp
byte[] pequeno = new byte[1_000];   // → Gen 0 (normal)
byte[] grande  = new byte[100_000]; // → LOH (Gen 2) direto!
```

> ⚠️ O LOH raramente é compactado, o que pode causar **fragmentação de memória** em aplicações de alta performance.

> 📁 **Código:** [`02_GarbageCollector/GarbageCollectorDemo.cs`](src/MemoryManagement/02_GarbageCollector/GarbageCollectorDemo.cs)

---

## 🪟 Span\<T\>

### O que é?

`Span<T>` é como uma **janela** sobre uma área de memória já existente. Em vez de copiar dados, você cria uma "vista" sobre eles — **sem alocar nada novo no Heap**.

```
Array original:  [ 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 ]
                           ↑               ↑
                     Span<int>(2, 5):  [ 3 | 4 | 5 | 6 | 7 ]
                     (aponta para o mesmo array, sem copiar!)
```

### Casos de uso principais

**1. Slice sem alocação:**
```csharp
int[] array = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

// ❌ Jeito antigo — aloca um novo array!
int[] sub = array.Skip(3).Take(4).ToArray();

// ✅ Com Span — zero alocação, apenas uma janela
Span<int> sub = array.AsSpan(3, 4); // [4, 5, 6, 7]
```

**2. Modificar sem copiar:**
```csharp
Span<int> span = array; // janela sobre o array
span[0] = 999;          // modifica o array original!
// array[0] agora é 999
```

**3. Buffer temporário na Stack:**
```csharp
// Aloca 256 bytes na STACK — zero pressão no GC!
Span<byte> buffer = stackalloc byte[256];
buffer.Fill(0);
// liberado automaticamente ao sair do escopo
```

**4. Parsing de texto sem alocação:**
```csharp
const string csv = "Ana,27,Engenheira";

// ❌ string.Split() → aloca array + 3 novas strings
string[] partes = csv.Split(',');

// ✅ ReadOnlySpan<char> → zero alocações!
ReadOnlySpan<char> texto = csv.AsSpan();
int virgula = texto.IndexOf(',');
ReadOnlySpan<char> nome = texto[..virgula]; // "Ana" — sem nova string!
```

### Limitações do Span\<T\>

Por ser um `ref struct` (vive **apenas na Stack**), Span tem restrições:

- ❌ Não pode ser campo de uma classe
- ❌ Não pode ser usado após um `await`
- ❌ Não pode ser boxeado ou em interfaces
- ✅ Perfeito para operações síncronas e de alta performance

> 📁 **Código:** [`03_SpanAndMemory/SpanDemo.cs`](src/MemoryManagement/03_SpanAndMemory/SpanDemo.cs)

---

## 🧠 Memory\<T\>

### O que é?

`Memory<T>` é o "irmão mais flexível" do `Span<T>`. Funciona da mesma forma (janela sobre memória existente, sem cópia), mas **pode viver no Heap**, o que permite:

- ✅ Ser campo de uma classe
- ✅ Ser usado em métodos `async`
- ✅ Ser guardado em listas, dicionários, etc.

### Comparação direta

| Característica | `Span<T>` | `Memory<T>` |
|---|:---:|:---:|
| Vive na Stack (ref struct) | ✅ | ❌ |
| Pode ser campo de classe | ❌ | ✅ |
| Funciona com async/await | ❌ | ✅ |
| Suporta `stackalloc` | ✅ | ❌ |
| Acesso direto sem overhead | ✅ | via `.Span` |
| Pode ser guardada em lista | ❌ | ✅ |

### Uso básico

```csharp
int[] array = { 10, 20, 30, 40, 50 };

Memory<int> memoria = array;
Memory<int> fatia   = memoria.Slice(1, 3); // [20, 30, 40]

// Para operar: converta para Span temporariamente
Span<int> span = fatia.Span;
span[0] = 999; // modifica o array original
```

### Uso em métodos async

```csharp
// Span<T> não pode atravessar um 'await' — Memory<T> pode!
async Task ProcessarAsync(byte[] dados)
{
    Memory<byte> memoria = dados; // OK — Memory pode estar no Heap

    await Task.Delay(100); // simula I/O

    // Para usar Span, extraia em método síncrono separado
    int soma = SomarBytes(memoria);
}

// Método síncrono pode usar Span livremente
int SomarBytes(Memory<byte> memoria)
{
    int soma = 0;
    foreach (var b in memoria.Span) // .Span aqui é seguro!
        soma += b;
    return soma;
}
```

> 💡 **Regra prática:** Use `Span<T>` para métodos síncronos de alta performance. Use `Memory<T>` quando precisar guardar a referência ou passar por um `await`.

> 📁 **Código:** [`03_SpanAndMemory/MemoryDemo.cs`](src/MemoryManagement/03_SpanAndMemory/MemoryDemo.cs)

---

## 📬 Boxing & Unboxing

### O que é?

**Boxing** é quando um tipo de valor (Stack) precisa ser tratado como objeto (Heap). O .NET cria uma "caixinha" no Heap e coloca o valor dentro — daí o nome "boxing" (encaixotamento).

```
BOXING:
Stack           Heap
┌───────┐       ┌──────────────┐
│ int   │ ────► │  object box  │
│  42   │  cópia│    [ 42 ]    │
└───────┘       └──────────────┘
                  nova alocação!

UNBOXING:
Heap            Stack
┌──────────────┐       ┌───────┐
│  object box  │ ────► │ int   │
│    [ 42 ]    │  cópia│  42   │
└──────────────┘       └───────┘
```

### Quando acontece?

```csharp
int numero = 42;

// Boxing ocorre:
object boxed = numero;          // explícito
ArrayList lista = new();
lista.Add(numero);              // ArrayList é List<object> → boxing!
string.Format("{0}", numero);   // Format recebe object → boxing!

// Unboxing:
int volta = (int)boxed;         // cast explícito
```

### Por que é problema?

```csharp
// ❌ Boxing a cada iteração — 1.000.000 alocações no Heap!
List<object> ruim = new();
for (int i = 0; i < 1_000_000; i++)
    ruim.Add(i); // boxing aqui!

// ✅ Sem boxing — usa generics
List<int> bom = new();
for (int i = 0; i < 1_000_000; i++)
    bom.Add(i); // sem boxing, int fica no array interno
```

Em benchmarks reais, `List<object>` pode ser **10-15x mais lenta** que `List<int>` para inteiros, além de causar muito mais pressão no GC.

### Como evitar?

1. Use **generics**: `List<int>` em vez de `List<object>`
2. Use **interfaces genéricas**: `IComparable<T>` em vez de `IComparable`
3. Prefira interpolação `$"{valor}"` ao invés de `string.Format("{0}", valor)`
4. Use `in` para passar `struct` grandes sem copiar: `void Processar(in MinhaStruct s)`

> 📁 **Código:** [`04_BoxingUnboxing/BoxingUnboxingDemo.cs`](src/MemoryManagement/04_BoxingUnboxing/BoxingUnboxingDemo.cs)

---

## 🔒 IDisposable & using

### O problema

Alguns recursos **não são gerenciados pelo GC**: arquivos abertos, conexões de banco de dados, sockets, handles do sistema operacional. Se você não fechar explicitamente, eles ficam ocupados até o programa terminar (ou pior: forever).

### A solução: IDisposable

```csharp
class ConexaoBanco : IDisposable
{
    private bool _liberado = false;

    public void Dispose()
    {
        if (_liberado) return;
        // fecha conexão, libera handles, etc.
        Console.WriteLine("Conexão fechada!");
        _liberado = true;
        GC.SuppressFinalize(this); // diz ao GC: não precisa chamar o finalizer
    }

    ~ConexaoBanco() // finalizer de segurança
    {
        Dispose(); // chamado pelo GC se Dispose() foi esquecido
    }
}
```

### A palavra-chave `using`

`using` garante que `Dispose()` é chamado automaticamente, **mesmo se uma exception ocorrer**:

```csharp
// Estilo bloco (antes do C# 8)
using (var conn = new ConexaoBanco())
{
    conn.Executar("SELECT ...");
} // ← Dispose() chamado aqui, garantido!

// Estilo declaração (C# 8+) — mais limpo
using var conn = new ConexaoBanco();
conn.Executar("SELECT ...");
// Dispose() chamado ao sair do escopo do método
```

### Múltiplos recursos — ordem inversa

```csharp
using var arquivo = new FileStream("dados.txt", FileMode.Open);   // 1º aberto
using var leitor  = new StreamReader(arquivo);                     // 2º aberto
using var buffer  = new BufferedReader(leitor);                    // 3º aberto

// Ao sair: buffer.Dispose() → leitor.Dispose() → arquivo.Dispose()
// Ordem INVERSA de criação — correto!
```

### IAsyncDisposable (para async)

```csharp
class ConexaoHttp : IAsyncDisposable
{
    public async ValueTask DisposeAsync()
    {
        await _cliente.FlushAsync(); // flush assíncrono
        _cliente.Dispose();
    }
}

// uso:
await using var conn = new ConexaoHttp();
await conn.FazerRequisicaoAsync();
// DisposeAsync() chamado automaticamente
```

### O que acontece se esquecer?

```
Sem Dispose():
  1. GC detecta que não há referência
  2. Finalizer é colocado na fila
  3. Thread de finalização executa (atraso imprevisível!)
  4. GC precisa de 2 coletas para liberar o objeto
  ⚠️ O recurso (arquivo, conexão) fica preso por tempo indeterminado!
```

> 💡 **Regra de ouro:** Se uma classe implementa `IDisposable`, **sempre** use `using`.

> 📁 **Código:** [`05_IDisposable/DisposableDemo.cs`](src/MemoryManagement/05_IDisposable/DisposableDemo.cs)

---

## 🏊 ArrayPool\<T\>

### O problema com `new T[]`

Toda vez que você escreve `new byte[4096]`, o .NET:
1. Pede memória ao sistema operacional (ou ao GC)
2. Aloca um novo array no Heap
3. Quando você termina, o array vira lixo para o GC
4. O GC precisa coletar isso eventualmente

Em **hot paths** (código chamado milhares de vezes por segundo), isso cria pressão enorme no GC.

### A solução: ArrayPool\<T\>

`ArrayPool<T>` é uma **piscina de arrays reutilizáveis**. Em vez de criar e descartar, você pega emprestado e devolve:

```
           ┌──────────────────────────────┐
           │        ArrayPool.Shared      │
           │  [ buf1 ][ buf2 ][ buf3 ]   │
           └──────────────────────────────┘
                ↑ Rent()      Return() ↑
                │                      │
           ┌────┴──────────────────────┴────┐
           │          Seu código            │
           │  byte[] buf = pool.Rent(1024)  │
           │  // usa buf...                 │
           │  pool.Return(buf)              │
           └────────────────────────────────┘
```

### Uso básico

```csharp
// Aluga um array (pode ser maior que o pedido — use só o necessário!)
byte[] buffer = ArrayPool<byte>.Shared.Rent(1024);
try
{
    Span<byte> dados = buffer.AsSpan(0, 1024); // usa só os primeiros 1024 bytes
    // ... trabalha com 'dados' ...
}
finally
{
    // SEMPRE devolva! Se esquecer, o pool perde o buffer.
    ArrayPool<byte>.Shared.Return(buffer, clearArray: false);
}
```

### Impacto real em performance

Resultado de `10.000` alocações de `4 KB`:

| Abordagem | Tempo | Heap alocado |
|-----------|-------|-------------|
| `new byte[4096]` | ~3 ms | ~3,4 MB |
| `ArrayPool.Rent(4096)` | ~0 ms | ~12 KB |

**ArrayPool aloca ~280x menos no Heap!**

### Boas práticas

```csharp
// ✅ Sempre use try/finally
var buf = ArrayPool<byte>.Shared.Rent(tamanho);
try { /* usa buf */ }
finally { ArrayPool<byte>.Shared.Return(buf); }

// ✅ Dados sensíveis? Limpe antes de devolver
ArrayPool<byte>.Shared.Return(buf, clearArray: true);

// ❌ NUNCA use após devolver
ArrayPool<byte>.Shared.Return(buf);
buf[0] = 1; // bug! outro thread pode estar usando esse buf

// ✅ Use apenas o tamanho pedido
var buf2 = ArrayPool<byte>.Shared.Rent(100);
// buf2.Length pode ser 128 — use buf2.AsSpan(0, 100)!
```

> 📁 **Código:** [`06_ArrayPool/ArrayPoolDemo.cs`](src/MemoryManagement/06_ArrayPool/ArrayPoolDemo.cs)

---

## 🕸️ WeakReference\<T\>

### O que é?

Uma `WeakReference<T>` é uma referência que **não impede o GC de coletar o objeto**. É como segurar um balão por um barbante muito fino — o vento (GC) pode levar o balão a qualquer momento.

```
Referência FORTE:          Referência FRACA:
┌──────┐                   ┌──────┐
│ ref  │════════► [Objeto] │ weak │╌╌╌╌╌╌╌► [Objeto]
└──────┘  GC não coleta    └──────┘  GC PODE coletar!
```

### Uso básico

```csharp
var obj = new DadosGrandes();

// Cria referência fraca
var weak = new WeakReference<DadosGrandes>(obj);

// Enquanto 'obj' (referência forte) existe, funciona:
if (weak.TryGetTarget(out var alvo))
    alvo.Processar();

// Remove a referência forte:
obj = null;
GC.Collect(); // GC pode coletar agora

// Sempre verifique se ainda existe:
if (weak.TryGetTarget(out var dados))
    dados.Processar();  // ainda vivo
else
    Console.WriteLine("Foi coletado — recalcule!");
```

### Caso de uso: cache inteligente

```csharp
// Cache que "cede" memória sob pressão — sem memory leak!
var cache = new Dictionary<string, WeakReference<byte[]>>();

// Adiciona dado grande ao cache
byte[] relatorio = GerarRelatorio(); // 50KB
cache["rel2024"] = new WeakReference<byte[]>(relatorio);

// Uso normal:
if (cache["rel2024"].TryGetTarget(out var dados))
{
    ExibirRelatorio(dados); // cache hit!
}
else
{
    dados = GerarRelatorio(); // cache miss — regenera
    cache["rel2024"] = new WeakReference<byte[]>(dados);
    ExibirRelatorio(dados);
}
```

Quando a memória aperta, o GC limpa automaticamente os itens do cache — **sem nenhum código extra de expiração**!

### Caso de uso: evitar memory leak em eventos

```csharp
// ❌ Problema clássico de memory leak com eventos:
publisher.OnDados += handler.Processar;
// Se 'handler' for descartado mas o subscriber ainda existir,
// 'handler' NUNCA será coletado pelo GC — memory leak!

// ✅ Com WeakReference:
var weakHandler = new WeakReference<Handler>(handler);
publisher.OnDados += dados =>
{
    if (weakHandler.TryGetTarget(out var h))
        h.Processar(dados);
    // se o handler foi coletado, simplesmente ignora
};
```

### Quando usar e quando não usar

| Situação | Use? |
|----------|------|
| Cache que pode ser descartado | ✅ |
| Event handlers para evitar leak | ✅ |
| Objetos opcionais recriáveis | ✅ |
| Dados críticos que nunca podem ser perdidos | ❌ |
| Substituir referências normais | ❌ |

> 📁 **Código:** [`07_WeakReference/WeakReferenceDemo.cs`](src/MemoryManagement/07_WeakReference/WeakReferenceDemo.cs)

---

## 📊 Resumo Geral

### Onde cada tipo vive?

| Tipo | Onde vive | Gerenciado por |
|------|-----------|----------------|
| `int`, `double`, `bool`, `char` | Stack | Automático (escopo) |
| `struct` | Stack (ou inline no Heap se campo de classe) | Automático |
| `class` | Heap | Garbage Collector |
| `string` | Heap | GC (imutável + internamento) |
| `array` | Heap | GC |
| `stackalloc` | Stack | Automático (escopo) |
| `Span<T>` sobre stackalloc | Stack | Automático |
| `Span<T>` sobre array | Stack (header) + Heap (dados) | GC (dados) |

### Quando usar cada ferramenta?

```
Tenho um buffer temporário para processar dados?
  └─ É pequeno (<1KB) e síncrono?
       └─ SIM → stackalloc + Span<T>
       └─ NÃO, é grande ou reutilizado?
            └─ Use ArrayPool<T>

Preciso de uma "janela" sobre dados existentes?
  └─ Método síncrono?     → Span<T>
  └─ Método async ou campo de classe? → Memory<T>

Tenho recursos não-gerenciados (arquivo, DB, socket)?
  └─ Sempre → IDisposable + using

Preciso de um cache que não vaze memória?
  └─ WeakReference<T>

Tenho structs grandes sendo passadas para métodos?
  └─ Use o modificador 'in' para evitar cópia sem boxing
```

### Os 7 mandamentos do gerenciamento de memória no .NET

1. **Prefira `struct` para tipos pequenos e imutáveis** — evita alocações no Heap
2. **Use `using` em tudo que implementa `IDisposable`** — nunca confie no Finalizer
3. **Evite boxing** — use generics (`List<T>`, `IComparable<T>`)
4. **Hot paths com buffers?** — `ArrayPool<T>` ou `stackalloc + Span<T>`
5. **Slice de dados?** — `Span<T>` / `Memory<T>` em vez de `.ToArray()` / `.Substring()`
6. **Objetos de curta duração são baratos** — o GC é ótimo na Gen 0
7. **Meça antes de otimizar** — use BenchmarkDotNet e dotnet-trace para encontrar gargalos reais

---

## 🛠️ Ferramentas úteis

| Ferramenta | Para que serve |
|-----------|----------------|
| [BenchmarkDotNet](https://benchmarkdotnet.org/) | Medir performance de código |
| [dotnet-trace](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-trace) | Coletar traces do GC |
| [dotnet-counters](https://learn.microsoft.com/dotnet/core/diagnostics/dotnet-counters) | Monitorar GC em tempo real |
| [PerfView](https://github.com/microsoft/perfview) | Análise detalhada de memória e CPU |
| [Visual Studio Diagnostics](https://learn.microsoft.com/visualstudio/profiling/) | Profiler integrado |

---

## 📚 Referências

- [Documentação oficial: Gerenciamento de Memória no .NET](https://learn.microsoft.com/dotnet/standard/garbage-collection/)
- [Span\<T\> e Memory\<T\> — Uso e internos](https://learn.microsoft.com/dotnet/standard/memory-and-spans/)
- [ArrayPool\<T\>](https://learn.microsoft.com/dotnet/api/system.buffers.arraypool-1)
- [IDisposable Pattern](https://learn.microsoft.com/dotnet/standard/garbage-collection/implementing-dispose)
- [Fundamentals of Garbage Collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/fundamentals)

---

<div align="center">
  <sub>Feito para aprender e praticar conceitos de gerenciamento de memória no .NET 🚀</sub>
</div>

