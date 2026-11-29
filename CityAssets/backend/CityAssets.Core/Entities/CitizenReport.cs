using CityAssets.Core.Enums;

namespace CityAssets.Core.Entities;

/// <summary>Extra feature (brief 10.1): public damage report from a citizen who is not logged in.</summary>
public class CitizenReport
{
    public int Id { get; set; }

    /// <summary>Set when the citizen scanned a QR tag; null when they picked a point on the map.</summary>
    public int? AssetId { get; set; }
    public Asset? Asset { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public CitizenReportStatus Status { get; set; } = CitizenReportStatus.New;

    /// <summary>Used for the "5 per hour per IP address" spam limit.</summary>
    public string? SubmitterIp { get; set; }

    /// <summary>The work order created when an admin converts the report.</summary>
    public int? WorkOrderId { get; set; }
    public WorkOrder? WorkOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
