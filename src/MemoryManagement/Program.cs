using MemoryManagement;

// See https://aka.ms/new-console-template for more information
Console.OutputEncoding = System.Text.Encoding.UTF8;

var demos = new List<(string titulo, Action demo)>
{
    ("01 · Stack vs Heap",                  StackVsHeapDemo.Run),
    ("02 · Garbage Collector (Gen 0/1/2)",  GarbageCollectorDemo.Run),
    ("03 · Span<T>",                        SpanDemo.Run),
    ("04 · Memory<T>",                      MemoryDemo.Run),
    ("05 · Boxing & Unboxing",              BoxingUnboxingDemo.Run),
    ("06 · IDisposable & using",            DisposableDemo.Run),
    ("07 · ArrayPool<T>",                   ArrayPoolDemo.Run),
    ("08 · WeakReference<T>",               WeakReferenceDemo.Run),
};

foreach (var (titulo, demo) in demos)
{
    Helpers.PrintHeader(titulo);
    demo();
    Console.WriteLine();
}

Console.WriteLine("✅  Todos os exemplos executados com sucesso!");
