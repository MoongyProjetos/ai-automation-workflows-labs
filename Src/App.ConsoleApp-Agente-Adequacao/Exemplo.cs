
using Azure.AI.Projects;
using Azure.AI.Extensions.OpenAI;
using Azure.Identity;
using OpenAI;
using OpenAI.Responses;
using System.Net.Http;
using System.Text;
using UglyToad.PdfPig;

#pragma warning disable OPENAI001

const string endpoint =    "https://fd-aiworkshop-jn.services.ai.azure.com/api/projects/aiworkshop-jn-proj";
const string agentName = "agente-adequacao";

// Oportunidade profissional
const string oportunidade = """
About the job

Overview:
We are looking for a Tech Lead Python to work with an international banking client.
The role streamlines the integration of new data and technologies such as data virtualization
and APIs, improving the accessibility and real-time availability of data across systems.

What will you do?
- Design, develop and maintain solutions.
- Design, secure and scale back-end architectures.
- Design, develop and maintain APIs, microservices and event-driven integrations.
- Implement solutions using APIs and data virtualization.
- Code and test software components.
- Industrialise solutions following CI/CD best practices.
- Contribute to architecture, modelling and implementation.
- Participate in the full software development lifecycle.
- Support Functional Testing and UAT.
- Collaborate with Business Analysts and Solution Architects.

What are we looking for?
- University Degree or equivalent experience.
- Mastery of Python development, including FastAPI and Flask.
- Strong experience in API design, RESTful services and microservices.
- Experience with PyTest or Unittest.
- Advanced SQL skills, preferably PostgreSQL.
- CI/CD, Git, code review, clean architecture and design patterns.
- Experience with AWS, IBM Cloud and Docker.
- Agile/DevOps experience.
- Experience with Jira, Confluence, Git and ALM.
- Good communication and teamwork.
- Fluent in English.
- Notions of French.
""";

// URL direta do PDF no GitHub
const string pdfUrl =
    "https://raw.githubusercontent.com/MoongyProjetos/ai-automation-workflows-labs/main/Documenta%C3%A7%C3%A3o/CV_Europass_Senior_Python_Developer_Completo.pdf";

try
{
    // 1. Descarregar PDF
    Console.WriteLine("A descarregar CV...");

    using var httpClient = new HttpClient();

    using var pdfResponse = await httpClient.GetAsync(pdfUrl);

    pdfResponse.EnsureSuccessStatusCode();

    byte[] blob = await pdfResponse.Content.ReadAsByteArrayAsync();

    // 2. Validar PDF
    if (blob.Length < 5 ||
        Encoding.ASCII.GetString(blob, 0, 5) != "%PDF-")
    {
        throw new Exception(
            "O conteúdo descarregado não é um PDF válido. Verifica a URL e as permissões do GitHub."
        );
    }

    Console.WriteLine($"PDF descarregado: {blob.Length} bytes");

    // 3. Converter PDF para texto
    Console.WriteLine("A extrair texto do CV...");

    string contentStr = ConvertPdfToString(blob);

    Console.WriteLine($"Texto extraído: {contentStr.Length} caracteres");

    if (string.IsNullOrWhiteSpace(contentStr))
    {
        throw new Exception(
            "Não foi possível extrair texto do PDF. O documento poderá necessitar de OCR."
        );
    }

    // 4. Construir mensagem para o agente
    string userMessage = $"""
    Analisa a adequação do candidato à oportunidade profissional.

    ## OPORTUNIDADE PROFISSIONAL

    {oportunidade}

    ## CURRÍCULO DO CANDIDATO

    {contentStr}    
    """;

    // 5. Autenticação Azure
    Console.WriteLine("A ligar ao Azure AI Projects...");

    AIProjectClient projectClient = new(
        endpoint: new Uri(endpoint),
        tokenProvider: new DefaultAzureCredential()
    );

    // 6. Obter cliente do agente
    ProjectResponsesClient agentClient =
        projectClient.ProjectOpenAIClient
            .GetProjectResponsesClientForAgentEndpoint(agentName);

    // 7. Criar conversa
    ProjectConversationsClient conversationClient = new(
        agentClient.Pipeline,
        new OpenAIClientOptions
        {
            Endpoint = agentClient.Endpoint
        }
    );

    ProjectConversation conversation =
        conversationClient.CreateProjectConversation();

    // 8. Criar cliente de respostas associado à conversa
    ProjectResponsesClient responseClient =
        projectClient.ProjectOpenAIClient
            .GetProjectResponsesClientForAgentEndpoint(
                agentName,
                defaultConversationId: conversation.Id
            );

    // 9. Executar agente
    Console.WriteLine("A analisar a adequação do candidato...");

    ResponseResult response =
        responseClient.CreateResponse(userMessage);

    // 10. Apresentar resultado
    Console.WriteLine();
    Console.WriteLine("======================================");
    Console.WriteLine("RESULTADO DA ANÁLISE DE ADEQUAÇÃO");
    Console.WriteLine("======================================");
    Console.WriteLine();

    Console.WriteLine(response.GetOutputText());
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Erro no download do PDF: {ex.Message}");
}
catch (Exception ex)
{
    Console.WriteLine($"Erro: {ex.Message}");
}


// Método para converter PDF em texto
static string ConvertPdfToString(byte[] blob)
{
    using var stream = new MemoryStream(blob);

    using var pdf = PdfDocument.Open(stream);

    var text = new StringBuilder();

    foreach (var page in pdf.GetPages())
    {
        text.AppendLine(page.Text);
    }

    return text.ToString();
}
