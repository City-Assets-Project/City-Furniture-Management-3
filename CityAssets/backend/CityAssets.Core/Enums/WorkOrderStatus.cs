namespace CityAssets.Core.Enums;

/// <summary>Work order lifecycle (brief section 5.1). Verified and Cancelled are final.</summary>
public enum WorkOrderStatus
{
    Open,
    Assigned,
    InProgress,
    Completed,
    Verified,
    Cancelled
}
