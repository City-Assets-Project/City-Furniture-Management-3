namespace CityAssets.Core.Entities;

public class User
{
    public int Id { get; set; }

    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;

    public string FullName { get; set; } = string.Empty;

    /// <summary>Always stored in lower case; unique.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>BCrypt hash. The plain password is never stored.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>Required for inspectors (their dashboard is limited to it); optional for admins.</summary>
    public int? DistrictId { get; set; }
    public District? District { get; set; }

    /// <summary>A deactivated user cannot log in (FR-06).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Technician only: the asset types this technician can repair (FR-09).
    public ICollection<TechnicianSpecialty> Specialties { get; set; } = new List<TechnicianSpecialty>();

    public ICollection<Inspection> Inspections { get; set; } = new List<Inspection>();
    public ICollection<WorkOrder> AssignedWorkOrders { get; set; } = new List<WorkOrder>();
    public ICollection<WorkOrder> CreatedWorkOrders { get; set; } = new List<WorkOrder>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
