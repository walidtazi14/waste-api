using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using MyCrudApi.Models;
using System.Text.Json;

namespace HazardousWasteAPI
{
    public class ChemicalsFunction
    {
        private readonly ILogger _logger;

        public ChemicalsFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<ChemicalsFunction>();
        }

        // ---------------------------------------------------------
        // 1. GET ALL CHEMICALS (Your original function)
        // ---------------------------------------------------------
        [Function("GetChemicals")]
        public async Task<IActionResult> GetAll(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "chemicals")] HttpRequest req)
        {
            _logger.LogInformation("Getting all chemicals.");
            var chemicals = new List<Chemical>();
            string connectionString = Environment.GetEnvironmentVariable("SqlConnectionString");

            if (string.IsNullOrEmpty(connectionString)) return new StatusCodeResult(500);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    string query = @"
                        SELECT c.Id, c.Name, c.State,
                               w.Code, w.Class, w.Subclass, w.PackingGroup
                        FROM dbo.Chemicals c
                        INNER JOIN dbo.WasteCodes w ON c.WasteCodeId = w.Id";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            chemicals.Add(MapChemical(reader));
                        }
                    }
                }
                return new OkObjectResult(chemicals);
            }
            catch (SqlException e)
            {
                _logger.LogError(e, "SQL Database connection failed.");
                return new StatusCodeResult(500);
            }
        }

        // ---------------------------------------------------------
        // 2. GET ONE BY ID
        // ---------------------------------------------------------
        [Function("GetChemicalById")]
        public async Task<IActionResult> GetById(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "chemicals/{id:int}")] HttpRequest req,int id) // The ID is automatically pulled from the URL route
        {
            _logger.LogInformation($"Getting chemical by ID: {id}");
            string connectionString = Environment.GetEnvironmentVariable("SqlConnectionString");

            if (string.IsNullOrEmpty(connectionString)) return new StatusCodeResult(500);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    string query = @"
                        SELECT c.Id, c.Name, c.State,
                               w.Code, w.Class, w.Subclass, w.PackingGroup
                        FROM dbo.Chemicals c
                        INNER JOIN dbo.WasteCodes w ON c.WasteCodeId = w.Id
                        WHERE c.Id = @Id"; // Filter by ID

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id); // Safe parameterized query

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                return new OkObjectResult(MapChemical(reader));
                            }
                        }
                    }
                }
                return new NotFoundResult(); // Return 404 if the ID doesn't exist
            }
            catch (SqlException e)
            {
                _logger.LogError(e, "SQL Database connection failed.");
                return new StatusCodeResult(500);
            }
        }

        // ---------------------------------------------------------
        // 3. GET BY MULTIPLE PARAMETERS (Search)
        // ---------------------------------------------------------
        [Function("SearchChemicals")]
        public async Task<IActionResult> Search(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "chemicals/search")] HttpRequest req)
        {
            _logger.LogInformation("Searching chemicals.");

            // Extract query parameters from the URL (e.g., ?name=acid&state=liquid)
            string nameFilter = req.Query["name"];
            string stateFilter = req.Query["state"];
            string wasteCodeFilter = req.Query["wasteCode"];

            var chemicals = new List<Chemical>();
            string connectionString = Environment.GetEnvironmentVariable("SqlConnectionString");

            if (string.IsNullOrEmpty(connectionString)) return new StatusCodeResult(500);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // We start with 1=1 so we can dynamically append AND clauses
                    string query = @"
                        SELECT c.Id, c.Name, c.State,
                               w.Code, w.Class, w.Subclass, w.PackingGroup
                        FROM dbo.Chemicals c
                        INNER JOIN dbo.WasteCodes w ON c.WasteCodeId = w.Id
                        WHERE 1=1 ";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Dynamically build the SQL and add parameters to prevent SQL injection
                        if (!string.IsNullOrEmpty(nameFilter))
                        {
                            query += " AND c.Name LIKE @Name ";
                            cmd.Parameters.AddWithValue("@Name", $"%{nameFilter}%"); // Partial match
                        }

                        if (!string.IsNullOrEmpty(stateFilter))
                        {
                            query += " AND c.State = @State ";
                            cmd.Parameters.AddWithValue("@State", stateFilter); // Exact match
                        }

                        if (!string.IsNullOrEmpty(wasteCodeFilter))
                        {
                            query += " AND w.Code = @WasteCode ";
                            cmd.Parameters.AddWithValue("@WasteCode", wasteCodeFilter); // Exact match
                        }

                        cmd.CommandText = query; // Apply the dynamically built query

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                chemicals.Add(MapChemical(reader));
                            }
                        }
                    }
                }
                return new OkObjectResult(chemicals);
            }
            catch (SqlException e)
            {
                _logger.LogError(e, "SQL Database connection failed.");
                return new StatusCodeResult(500);
            }
        }

        // ---------------------------------------------------------
        // HELPER METHOD: Reusable SQL mapping logic
        // ---------------------------------------------------------
        private static Chemical MapChemical(SqlDataReader reader)
        {
            return new Chemical
            {
                id = reader.GetInt32(reader.GetOrdinal("Id")),
                name = reader.GetString(reader.GetOrdinal("Name")),
                state = reader.IsDBNull(reader.GetOrdinal("State")) ? null : reader.GetString(reader.GetOrdinal("State")),
                wasteCode = new WasteCode
                {
                    code = reader.GetString(reader.GetOrdinal("Code")),
                    Class = reader.IsDBNull(reader.GetOrdinal("Class")) ? null : reader.GetString(reader.GetOrdinal("Class")),
                    subclass = reader.IsDBNull(reader.GetOrdinal("Subclass")) ? null : reader.GetString(reader.GetOrdinal("Subclass")),
                    group = reader.IsDBNull(reader.GetOrdinal("PackingGroup")) ? null : reader.GetString(reader.GetOrdinal("PackingGroup"))
                }
            };
        }
    }


    public class DrumsFunction
    {
        private readonly ILogger _logger;

        public DrumsFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<DrumsFunction>();
        }

        // =========================================================
        // 1. GET ALL DRUMS
        // =========================================================
        [Function("GetDrums")]
        public async Task<IActionResult> GetAll(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "drums")] HttpRequest req)
        {
            _logger.LogInformation("Getting all drums.");
            string query = GetBaseDrumQuery(); // Uses the helper below
            return await ExecuteDrumQueryAsync(query, cmd => { });
        }

        // =========================================================
        // 2. GET DRUM BY ID
        // =========================================================
        [Function("GetDrumById")]
        public async Task<IActionResult> GetById(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "drums/{id:int}")] HttpRequest req,
            int id)
        {
            _logger.LogInformation($"Getting drum by ID: {id}");
            string query = GetBaseDrumQuery() + " WHERE d.Id = @Id";

            var result = await ExecuteDrumQueryAsync(query, cmd => cmd.Parameters.AddWithValue("@Id", id));

            // Extract the single item if it exists, otherwise return 404
            if (result is OkObjectResult okResult && okResult.Value is List<Drum> drums && drums.Any())
            {
                return new OkObjectResult(drums.First());
            }
            return new NotFoundResult();
        }

        // =========================================================
        // 3. SEARCH DRUMS
        // =========================================================
        [Function("SearchDrums")]
        public async Task<IActionResult> Search(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "drums/search")] HttpRequest req)
        {
            _logger.LogInformation("Searching drums.");
            string drumIdFilter = req.Query["drumId"];
            string statusFilter = req.Query["status"];

            string query = GetBaseDrumQuery() + " WHERE 1=1 ";

            return await ExecuteDrumQueryAsync(query, cmd =>
            {
                if (!string.IsNullOrEmpty(drumIdFilter))
                {
                    cmd.CommandText += " AND d.DrumId LIKE @DrumId ";
                    cmd.Parameters.AddWithValue("@DrumId", $"%{drumIdFilter}%");
                }
                if (!string.IsNullOrEmpty(statusFilter))
                {
                    cmd.CommandText += " AND d.Status = @Status ";
                    cmd.Parameters.AddWithValue("@Status", statusFilter);
                }
            });
        }

        // =========================================================
        // 4. CREATE A NEW DRUM (Empty container)
        // =========================================================
        [Function("CreateDrum")]
        public async Task<IActionResult> Create(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "drums")] HttpRequest req)
        {
            _logger.LogInformation("Creating a new drum.");
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var drum = JsonSerializer.Deserialize<Drum>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (drum == null || string.IsNullOrEmpty(drum.DrumId)) return new BadRequestObjectResult("Invalid drum data.");

            string connStr = Environment.GetEnvironmentVariable("SqlConnectionString");
            if (string.IsNullOrEmpty(connStr)) return new StatusCodeResult(500);

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    await conn.OpenAsync();
                    // Uses OUTPUT INSERTED.Id to immediately get the newly generated ID back from SQL
                    string query = @"
                        INSERT INTO dbo.Drums (DrumId, Status, TreatmentCode, Generator, Address, EpaId, DrumSize, DrumType, Psn, UnNumber, HazardClass, Pg, Oxidizer, NfpaClass, UpdatedAt)
                        OUTPUT INSERTED.Id
                        VALUES (@DrumId, @Status, @TreatmentCode, @Generator, @Address, @EpaId, @DrumSize, @DrumType, @Psn, @UnNumber, @HazardClass, @Pg, @Oxidizer, @NfpaClass, @UpdatedAt)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@DrumId", drum.DrumId);
                        cmd.Parameters.AddWithValue("@Status", (object)drum.Status ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@TreatmentCode", (object)drum.TreatmentCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Generator", (object)drum.Generator ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Address", (object)drum.Address ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@EpaId", (object)drum.EpaId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DrumSize", (object)drum.DrumSize ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DrumType", (object)drum.DrumType ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Psn", (object)drum.Psn ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@UnNumber", (object)drum.UnNumber ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@HazardClass", (object)drum.HazardClass ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Pg", (object)drum.Pg ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Oxidizer", drum.Oxidizer);
                        cmd.Parameters.AddWithValue("@NfpaClass", (object)drum.NfpaClass ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

                        drum.id = (int)await cmd.ExecuteScalarAsync(); // Grab the new ID
                        drum.Contents = new List<DrumChemicalItem>(); // Initialize empty contents
                    }
                }
                return new OkObjectResult(drum);
            }
            catch (SqlException e)
            {
                _logger.LogError(e, "Database error creating drum.");
                return new StatusCodeResult(500);
            }
        }

        // =========================================================
        // 5. ADD CHEMICAL TO DRUM (Insert into Junction Table)
        // =========================================================
        [Function("AddChemicalToDrum")]
        public async Task<IActionResult> AddChemical(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "drums/{drumId:int}/chemicals")] HttpRequest req,
            int drumId) // Matches the route parameter
        {
            _logger.LogInformation($"Adding chemical to drum ID: {drumId}");
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var item = JsonSerializer.Deserialize<DrumChemicalItem>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (item == null || item.ChemicalId <= 0) return new BadRequestObjectResult("Invalid mapping data. Requires ChemicalId.");

            string connStr = Environment.GetEnvironmentVariable("SqlConnectionString");
            if (string.IsNullOrEmpty(connStr)) return new StatusCodeResult(500);

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    await conn.OpenAsync();
                    string query = @"
                        INSERT INTO dbo.DrumChemicals (DrumId, ChemicalId, Qty, Size, Slg, Ox, Nfpa)
                        VALUES (@DrumId, @ChemicalId, @Qty, @Size, @Slg, @Ox, @Nfpa)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@DrumId", drumId); // From the URL route
                        cmd.Parameters.AddWithValue("@ChemicalId", item.ChemicalId); // From the JSON body
                        cmd.Parameters.AddWithValue("@Qty", (object)item.qty ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Size", (object)item.size ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Slg", (object)item.slg ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Ox", (object)item.ox ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Nfpa", (object)item.nfpa ?? DBNull.Value);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }
                return new OkResult(); // 200 OK
            }
            catch (SqlException e)
            {
                _logger.LogError(e, "Database error adding chemical to drum. Ensure ChemicalId and DrumId exist.");
                return new StatusCodeResult(500);
            }
        }

        // =========================================================
        // 6. UPDATE AN EXISTING DRUM
        // =========================================================
        [Function("UpdateDrum")]
        public async Task<IActionResult> Update(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "drums/{id:int}")] HttpRequest req,
            int id)
        {
            _logger.LogInformation($"Updating drum with ID: {id}");

            // 1. Read the updated data from the request body
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var drumUpdate = JsonSerializer.Deserialize<Drum>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (drumUpdate == null) return new BadRequestObjectResult("Invalid drum data.");

            string connStr = Environment.GetEnvironmentVariable("SqlConnectionString");
            if (string.IsNullOrEmpty(connStr)) return new StatusCodeResult(500);

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    await conn.OpenAsync();

                    // 2. The SQL UPDATE statement
                    string query = @"
                        UPDATE dbo.Drums
                        SET Status = @Status,
                            TreatmentCode = @TreatmentCode,
                            Generator = @Generator,
                            Address = @Address,
                            EpaId = @EpaId,
                            DrumSize = @DrumSize,
                            DrumType = @DrumType,
                            Psn = @Psn,
                            UnNumber = @UnNumber,
                            HazardClass = @HazardClass,
                            Pg = @Pg,
                            Oxidizer = @Oxidizer,
                            NfpaClass = @NfpaClass,
                            UpdatedAt = @UpdatedAt
                        WHERE Id = @Id";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // The ID comes from the URL route, not the body
                        cmd.Parameters.AddWithValue("@Id", id);

                        // All other fields come from the JSON body
                        cmd.Parameters.AddWithValue("@Status", (object)drumUpdate.Status ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@TreatmentCode", (object)drumUpdate.TreatmentCode ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Generator", (object)drumUpdate.Generator ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Address", (object)drumUpdate.Address ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@EpaId", (object)drumUpdate.EpaId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DrumSize", (object)drumUpdate.DrumSize ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@DrumType", (object)drumUpdate.DrumType ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Psn", (object)drumUpdate.Psn ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@UnNumber", (object)drumUpdate.UnNumber ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@HazardClass", (object)drumUpdate.HazardClass ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Pg", (object)drumUpdate.Pg ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Oxidizer", drumUpdate.Oxidizer);
                        cmd.Parameters.AddWithValue("@NfpaClass", (object)drumUpdate.NfpaClass ?? DBNull.Value);

                        // Automatically set the updated timestamp
                        cmd.Parameters.AddWithValue("@UpdatedAt", DateTime.UtcNow);

                        // ExecuteNonQuery returns the number of rows affected
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected == 0)
                        {
                            // If 0 rows were updated, the ID doesn't exist in the database
                            return new NotFoundObjectResult($"Drum with ID {id} not found.");
                        }
                    }
                }

                // Return a 200 OK to let the frontend know the update succeeded
                return new OkObjectResult(new { message = $"Drum {id} updated successfully." });
            }
            catch (SqlException e)
            {
                _logger.LogError(e, "Database error updating drum.");
                return new StatusCodeResult(500);
            }
        }

        // =========================================================
        // HELPER METHODS (Keeps the GET endpoints clean)
        // =========================================================
        private static string GetBaseDrumQuery()
        {
            return @"
                SELECT
                    d.Id AS Drum_Id, d.DrumId, d.Status, d.TreatmentCode, d.Generator,
                    d.Address, d.EpaId, d.DrumSize, d.DrumType, d.Psn, d.UnNumber,
                    d.HazardClass, d.Pg, d.Oxidizer, d.NfpaClass, d.UpdatedAt,

                    dc.Qty, dc.Size AS DcSize, dc.Slg, dc.Ox, dc.Nfpa,

                    c.Id AS Chemical_Id, c.Name AS Chemical_Name, c.State AS Chemical_State,

                    w.Code AS WasteCode_Code, w.Class AS WasteCode_Class,
                    w.Subclass AS WasteCode_Subclass, w.PackingGroup AS WasteCode_PackingGroup
                FROM dbo.Drums d
                LEFT JOIN dbo.DrumChemicals dc ON d.Id = dc.DrumId
                LEFT JOIN dbo.Chemicals c ON dc.ChemicalId = c.Id
                LEFT JOIN dbo.WasteCodes w ON c.WasteCodeId = w.Id";
        }

        private async Task<IActionResult> ExecuteDrumQueryAsync(string query, Action<SqlCommand> addParameters)
        {
            string connStr = Environment.GetEnvironmentVariable("SqlConnectionString");
            if (string.IsNullOrEmpty(connStr)) return new StatusCodeResult(500);

            var drumDictionary = new Dictionary<int, Drum>();

            try
            {
                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    await conn.OpenAsync();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        addParameters(cmd); // Inject any WHERE clauses dynamically

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                int currentDrumId = reader.GetInt32(reader.GetOrdinal("Drum_Id"));

                                // If we haven't mapped this drum yet, create it
                                if (!drumDictionary.TryGetValue(currentDrumId, out Drum currentDrum))
                                {
                                    currentDrum = new Drum
                                    {
                                        id = currentDrumId,
                                        DrumId = reader.GetString(reader.GetOrdinal("DrumId")),
                                        Status = reader.IsDBNull(reader.GetOrdinal("Status")) ? null : reader.GetString(reader.GetOrdinal("Status")),
                                        TreatmentCode = reader.IsDBNull(reader.GetOrdinal("TreatmentCode")) ? null : reader.GetString(reader.GetOrdinal("TreatmentCode")),
                                        Generator = reader.IsDBNull(reader.GetOrdinal("Generator")) ? null : reader.GetString(reader.GetOrdinal("Generator")),
                                        Address = reader.IsDBNull(reader.GetOrdinal("Address")) ? null : reader.GetString(reader.GetOrdinal("Address")),
                                        EpaId = reader.IsDBNull(reader.GetOrdinal("EpaId")) ? null : reader.GetString(reader.GetOrdinal("EpaId")),
                                        DrumSize = reader.IsDBNull(reader.GetOrdinal("DrumSize")) ? null : reader.GetString(reader.GetOrdinal("DrumSize")),
                                        DrumType = reader.IsDBNull(reader.GetOrdinal("DrumType")) ? null : reader.GetString(reader.GetOrdinal("DrumType")),
                                        Psn = reader.IsDBNull(reader.GetOrdinal("Psn")) ? null : reader.GetString(reader.GetOrdinal("Psn")),
                                        UnNumber = reader.IsDBNull(reader.GetOrdinal("UnNumber")) ? null : reader.GetString(reader.GetOrdinal("UnNumber")),
                                        HazardClass = reader.IsDBNull(reader.GetOrdinal("HazardClass")) ? null : reader.GetString(reader.GetOrdinal("HazardClass")),
                                        Pg = reader.IsDBNull(reader.GetOrdinal("Pg")) ? null : reader.GetString(reader.GetOrdinal("Pg")),
                                        Oxidizer = reader.GetBoolean(reader.GetOrdinal("Oxidizer")),
                                        NfpaClass = reader.IsDBNull(reader.GetOrdinal("NfpaClass")) ? null : reader.GetString(reader.GetOrdinal("NfpaClass")),
                                        UpdatedAt = reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
                                        Contents = new List<DrumChemicalItem>()
                                    };
                                    drumDictionary.Add(currentDrumId, currentDrum);
                                }

                                // If there is a linked chemical, map the junction details and the chemical details
                                if (!reader.IsDBNull(reader.GetOrdinal("Chemical_Id")))
                                {
                                    var item = new DrumChemicalItem
                                    {
                                        qty = reader.IsDBNull(reader.GetOrdinal("Qty")) ? null : reader.GetString(reader.GetOrdinal("Qty")),
                                        size = reader.IsDBNull(reader.GetOrdinal("DcSize")) ? null : reader.GetString(reader.GetOrdinal("DcSize")),
                                        slg = reader.IsDBNull(reader.GetOrdinal("Slg")) ? null : reader.GetString(reader.GetOrdinal("Slg")),
                                        ox = reader.IsDBNull(reader.GetOrdinal("Ox")) ? null : reader.GetString(reader.GetOrdinal("Ox")),
                                        nfpa = reader.IsDBNull(reader.GetOrdinal("Nfpa")) ? null : reader.GetString(reader.GetOrdinal("Nfpa")),
                                        ChemicalId = reader.GetInt32(reader.GetOrdinal("Chemical_Id")),

                                        // CORRECTED SECTION HERE:
                                        Chemical = new Chemical
                                        {
                                            id = reader.GetInt32(reader.GetOrdinal("Chemical_Id")),
                                            name = reader.GetString(reader.GetOrdinal("Chemical_Name")),
                                            state = reader.IsDBNull(reader.GetOrdinal("Chemical_State")) ? null : reader.GetString(reader.GetOrdinal("Chemical_State")),
                                            wasteCode = reader.IsDBNull(reader.GetOrdinal("WasteCode_Code")) ? null : new WasteCode
                                            {
                                                code = reader.GetString(reader.GetOrdinal("WasteCode_Code")),
                                                Class = reader.IsDBNull(reader.GetOrdinal("WasteCode_Class")) ? null : reader.GetString(reader.GetOrdinal("WasteCode_Class")),
                                                subclass = reader.IsDBNull(reader.GetOrdinal("WasteCode_Subclass")) ? null : reader.GetString(reader.GetOrdinal("WasteCode_Subclass")),
                                                group = reader.IsDBNull(reader.GetOrdinal("WasteCode_PackingGroup")) ? null : reader.GetString(reader.GetOrdinal("WasteCode_PackingGroup"))
                                            }
                                        }
                                    };
                                    currentDrum.Contents.Add(item);
                                }
                            }
                        }
                    }
                }
                return new OkObjectResult(drumDictionary.Values.ToList());
            }
            catch (SqlException e)
            {
                _logger.LogError(e, "Database query failed.");
                return new StatusCodeResult(500);
            }
        }
    }
}