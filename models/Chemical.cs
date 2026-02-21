namespace MyCrudApi.Models;

public class Chemical
{
    public Guid id { get; set; }
    public string name { get; set; }
    public WasteCode wasteCode { get; set; }
    public string? state { get; set; } // Nullable, as seen in your JSON
}

public class WasteCode
{
    public string? code { get; set; }
    public string? Class { get; set; }
    public string? subclass { get; set; }
    public string? group { get; set; }
}