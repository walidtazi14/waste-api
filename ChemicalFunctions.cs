using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using MyCrudApi.Models;
using System.Net;

namespace MyCrudApi;

public class ChemicalFunctions
{
    // GET ALL: api/items
    [Function("GetAllChemicals")]
    public async Task<HttpResponseData> Get(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "chemicals")] HttpRequestData req,
        [CosmosDBInput("DatabaseName", "ContainerName", Connection = "CosmosDbConnection", SqlQuery = "SELECT * FROM c")]
        IEnumerable<Chemical> Chemicals)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(Chemicals);
        return response;
    }

    // CREATE: api/items
    [Function("CreateChemical")]
    [CosmosDBOutput("DatabaseName", "ContainerName", Connection = "CosmosDbConnection")]
    public async Task<Chemical> Create(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "chemicals")] HttpRequestData req)
    {
        return await req.ReadFromJsonAsync<Chemical>();
    }
}