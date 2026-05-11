using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("Prueba de concepto: Task, Thread y colecciones concurrentes\n");

        var queue = new ConcurrentQueue<int>();
        var bag = new ConcurrentBag<int>();
        var dictionary = new ConcurrentDictionary<int, string>();

        int producersCount = 3;
        int consumersCount = 2;
        int itemsPerProducer = 20;
        int totalItems = producersCount * itemsPerProducer;

        bool producersCompleted = false;
        int consumedItems = 0;

        // Thread puro para demostración
        var directThread = new Thread(() =>
        {
            Console.WriteLine($"[Thread] Identificador: {Thread.CurrentThread.ManagedThreadId} - Inicio de trabajo en Thread.");
            Thread.Sleep(300);
            Console.WriteLine($"[Thread] Identificador: {Thread.CurrentThread.ManagedThreadId} - Fin de trabajo en Thread.\n");
        });

        directThread.Start();

        // Productores con Task
        var producerTasks = Enumerable.Range(1, producersCount)
            .Select(id => Task.Run(() => ProduceItems(queue, dictionary, id, itemsPerProducer)))
            .ToArray();

        // Consumidores con Task
        var consumerTasks = Enumerable.Range(1, consumersCount)
            .Select(id => Task.Run(() => ConsumeItems(queue, bag, id, ref consumedItems, totalItems, () => producersCompleted)))
            .ToArray();

        await Task.WhenAll(producerTasks);
        producersCompleted = true;

        await Task.WhenAll(consumerTasks);
        directThread.Join();

        Console.WriteLine("\nResultados finales:");
        Console.WriteLine($"- Elementos producidos en la cola: {totalItems}");
        Console.WriteLine($"- Elementos consumidos en la bolsa concurrente: {bag.Count}");
        Console.WriteLine($"- Claves registradas en el diccionario concurrente: {dictionary.Count}\n");

        Console.WriteLine("Primeros 10 elementos consumidos (orden no garantizado):");
        foreach (var item in bag.Take(10))
        {
            Console.WriteLine($"  -> {item}");
        }

        Console.WriteLine("\nEjemplo de diccionario concurrente: claves y valores de los productores:");
        foreach (var kvp in dictionary.OrderBy(k => k.Key).Take(10))
        {
            Console.WriteLine($"  {kvp.Key} => {kvp.Value}");
        }

        Console.WriteLine("\nPrueba de concepto completada.");
    }

    static void ProduceItems(ConcurrentQueue<int> queue, ConcurrentDictionary<int, string> dictionary, int producerId, int count)
    {
        for (int i = 1; i <= count; i++)
        {
            int value = producerId * 100 + i;
            queue.Enqueue(value);
            dictionary.TryAdd(value, $"Productor-{producerId}");
            Console.WriteLine($"[Producer {producerId}] Enqueue {value}");
            Thread.Sleep(20);
        }

        Console.WriteLine($"[Producer {producerId}] Terminó de encolar {count} elementos.");
    }

    static void ConsumeItems(ConcurrentQueue<int> queue, ConcurrentBag<int> bag, int consumerId, ref int consumedItems, int totalItems, Func<bool> producersCompleted)
    {
        while (!producersCompleted() || !queue.IsEmpty)
        {
            if (queue.TryDequeue(out int item))
            {
                bag.Add(item);
                int current = Interlocked.Increment(ref consumedItems);
                Console.WriteLine($"[Consumer {consumerId}] Dequeue {item} (Total consumidos: {current})");
                Thread.Sleep(30);
            }
            else
            {
                Thread.Yield();
            }
        }

        Console.WriteLine($"[Consumer {consumerId}] Terminó de procesar elementos.");
    }
}
