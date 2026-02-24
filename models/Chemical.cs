namespace MyCrudApi.Models;

public class Chemical
{
    public int id { get; set; }
    public string name { get; set; }
    public WasteCode wasteCode { get; set; }
    public string? state { get; set; } // Nullable, as seen in your JSON
}

public class WasteCode
{
    public string code { get; set; }
    public string? Class { get; set; }
    public string? subclass { get; set; }
    public string? group { get; set; }
}

public class Drum
{
    public int id { get; set; }
    public string DrumId { get; set; }
    public string Status { get; set; }
    public string TreatmentCode { get; set; }
    public string Generator { get; set; }
    public string Address { get; set; }
    public string EpaId { get; set; }
    public string DrumSize { get; set; }
    public string DrumType { get; set; }
    public string Psn { get; set; }
    public string UnNumber { get; set; }
    public string HazardClass { get; set; }
    public string Pg { get; set; }
    public bool Oxidizer { get; set; }
    public string NfpaClass { get; set; }
    public List<DrumChemicalItem> Contents { get; set; }
    public DateTime UpdatedAt { get; set; }

    }

    public class DrumChemicalItem
{
    // The relationship data
    public string qty { get; set; }
    public string size { get; set; }
    public string slg { get; set; }
    public string ox { get; set; }
    public string nfpa { get; set; }

    // The actual chemical information
    public int ChemicalId { get; set; }
    public Chemical Chemical { get; set; }
}