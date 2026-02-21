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
        [CosmosDBInput("Waste-db", "chemicals", Connection = "CosmosDbConnection", SqlQuery = "SELECT * FROM c")]
        IEnumerable<Chemical> Chemicals)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(Chemicals);
        return response;
    }
    // GET ALL: api/items
    [Function("GetAllDrums")]
    public async Task<HttpResponseData> GetDrums(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "drums")] HttpRequestData req,
        [CosmosDBInput("Waste-db", "drum", Connection = "CosmosDbConnection", SqlQuery = "SELECT * FROM c")]
        IEnumerable<Chemical> Chemicals)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(Chemicals);
        return response;
    }
    // CREATE: api/items
    [Function("CreateChemical")]
    [CosmosDBOutput("Waste-db", "chemicals", Connection = "CosmosDbConnection")]
    public async Task<Chemical> Create(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "chemicals")] HttpRequestData req)
    {
        return await req.ReadFromJsonAsync<Chemical>();
    }
}