using AgenteComparador.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Threading.Tasks;

namespace AgenteComparador.Functions;

public class BlobTrigger
{
    private readonly ILogger<BlobTrigger> _logger;

    public BlobTrigger(ILogger<BlobTrigger> logger)
    {
        _logger = logger;
    }

    [Function(nameof(BlobTrigger))]
    public async Task Run([BlobTrigger("curriculos/{name}", Connection = "caminho_storage")] Stream stream, string name)
    {
        using var blobStreamReader = new StreamReader(stream);
        var content = await blobStreamReader.ReadToEndAsync();
        _logger.LogInformation("C# Blob trigger function Processed blob\n Name: {name} \n Data: {content}", name, content);


        Agent.Execute();
    }
}