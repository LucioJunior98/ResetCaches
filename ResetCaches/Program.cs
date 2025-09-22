using StackExchange.Redis;

namespace ResetCaches
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            // Altere conforme sua configuração
            Console.WriteLine("Iniciando....");
            Console.WriteLine("Informe a connectionString: ");

            string connectionString = Console.ReadLine() ?? ""; // Exemplo local

            if (string.IsNullOrWhiteSpace(connectionString))
                Main(args);

            // Pattern de busca
            Console.Write("Informe o padrão da chave (ex: FB.Platform.Entity.ServiceExecution_FB.Platform.Entity.ServiceExecution_ServerId_{0}_ServiceType_FBWebhookUpdatePixKeyActionApp): ");
            string pattern = Console.ReadLine() ?? "";

            if (string.IsNullOrWhiteSpace(pattern))
            {
                Console.WriteLine("Nenhuma chave informada!");
                Main(args);
            }

            Console.WriteLine("Remoção em lote ? (S/N): ");
            bool isBatch = Console.ReadLine()?.Trim().ToUpper() == "S";

            if (isBatch)
            {

                Console.WriteLine("Informe a quantidade total de chaves a serem removidas: ");
                Console.WriteLine("(Ex: se o padrão for prefixo* e houver 1000 chaves, informe 1000)");
                Console.WriteLine("Atenção: Isso pode levar algum tempo dependendo da quantidade de chaves.");
                Console.WriteLine("Ex de chave: 'System.String_FB.Platform.Entity.BoletoIn_BoletoInCacheById_{0}' ou 'FB.Platform.Entity.ServiceExecution_FB.Platform.Entity.ServiceExecution_ServerId_{0}_ServiceType_FBWebhookUpdatePixKeyActionApp' ");
                Console.WriteLine("A quantidade ira refletir na montagem das keys (Ex: 1000 = System.String_FB.Platform.Entity.BoletoIn_BoletoInCacheById_0 até System.String_FB.Platform.Entity.BoletoIn_BoletoInCacheById_1000)");
                Console.WriteLine("Quantidade Total: ");

                int totalCount = int.Parse(Console.ReadLine() ?? "0");

                int batchSize = 1000; // Ajuste conforme necessário 
                int parallelism = 10; // Ajuste conforme necessário

                Console.WriteLine("Montando Keys ....");
                var keys = Enumerable.Range(0, totalCount + 1).Select(i => (RedisKey)(string.Format(pattern, i.ToString()))).ToList();

                var keyBatches = keys.Chunk(batchSize);

                Console.WriteLine("Conectando ao Redis...");
                using var redis = await ConnectionMultiplexer.ConnectAsync(connectionString);
                IDatabase db = redis.GetDatabase();

                await Parallel.ForEachAsync(keyBatches, new ParallelOptions { MaxDegreeOfParallelism = parallelism }, async (batch, token) =>
                {
                    try
                    {
                        long removed = await db.KeyDeleteAsync(batch.ToArray());
                        Console.WriteLine("Lote deletado, chaves removidas: " + removed);

                        Task.Delay(TimeSpan.FromSeconds(5));
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Erro ao deletar lote: {ex.Message}");
                    }
                });
            }
            else
            {
                Console.WriteLine("Conectando ao Redis...");
                using var redis = await ConnectionMultiplexer.ConnectAsync(connectionString);
                IDatabase db = redis.GetDatabase();

                await db.KeyDeleteAsync(pattern);
            }

            Console.WriteLine($"Finalizou....");
            Console.ReadLine();
        }
    }
}
