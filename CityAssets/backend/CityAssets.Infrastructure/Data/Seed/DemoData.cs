using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;

namespace CityAssets.Infrastructure.Data.Seed;

/// <summary>
/// Builds the demo data in memory: 1 admin, 2 inspectors, 3 technicians, 6 asset types,
/// 4 districts of Amman, 64 assets, 80 inspections, 25 work orders in every status.
/// Every record follows the workflow rules in brief section 5, so the data looks like it
/// was made by the real application. Dates are relative to "now", so the dashboard
/// (last 30 days, last 6 months) always shows numbers.
/// </summary>
internal sealed class DemoData
{
    private const string DamagePhoto = "/uploads/seed/inspection-damage.svg";
    private const string AfterPhoto = "/uploads/seed/after-repair.svg";

    // Fixed seed: every team member gets exactly the same data.
    private readonly Random _rng = new(2026);
    private readonly DateTime _now;
    private readonly Dictionary<string, Role> _roles;

    private readonly Dictionary<District, User> _inspectorByDistrict = new();
    private readonly List<User> _technicians = new();
    private readonly List<User> _admins = new();

    public List<District> Districts { get; } = new();
    public List<AssetType> AssetTypes { get; } = new();
    public List<User> Users { get; } = new();
    public List<Asset> Assets { get; } = new();
    public List<Inspection> Inspections { get; } = new();
    public List<WorkOrder> WorkOrders { get; } = new();
    public List<CitizenReport> CitizenReports { get; } = new();

    /// <summary>Each notification with the work order it links to.</summary>
    public List<(Notification Notification, WorkOrder WorkOrder)> Notifications { get; } = new();

    private sealed record DistrictSeed(string Name, double Lat, double Lng, string[] Streets);

    private sealed record TypeSeed(string Name, string Prefix, string Icon, string[] DamageNotes);

    // Four real districts of Amman, Jordan, with real street names around each centre.
    private static readonly DistrictSeed[] DistrictSeeds =
    {
        new("Al-Balad", 31.9522, 35.9346,
            new[] { "King Faisal St", "King Talal St", "Hashemi St", "Quraysh St" }),
        new("Jabal Amman", 31.9497, 35.9198,
            new[] { "Rainbow St", "Al-Mutanabbi St", "Omar Bin Al-Khattab St", "Prince Muhammad St" }),
        new("Shmeisani", 31.9716, 35.9002,
            new[] { "Abdul Hameed Shoman St", "Isam Al-Ajlouni St", "Al-Sharif Abdul Hamid Sharaf St", "Queen Noor St" }),
        new("Sweifieh", 31.9567, 35.8606,
            new[] { "Wakalat St", "Ali Nasouh Al-Taher St", "Abdul Rahim Al-Haj Mohammad St", "Prince Hashem Bin Al-Hussein St" }),
    };

    private static readonly TypeSeed[] TypeSeeds =
    {
        new("Bench", "BEN", "event_seat", new[] { "Backrest slats broken", "Seat boards cracked and loose" }),
        new("Streetlight", "STL", "light", new[] { "Lamp does not turn on at night", "Pole leaning after a car hit it" }),
        new("Bin", "BIN", "delete", new[] { "Lid missing and bin overflowing", "Bin body cracked and leaking" }),
        new("Sign", "SGN", "signpost", new[] { "Sign face faded and unreadable", "Sign post bent" }),
        new("Bus Shelter", "BSH", "directions_bus", new[] { "Glass side panel shattered", "Roof panel leaking" }),
        new("Planter", "PLN", "park", new[] { "Planter cracked, soil spilling on the pavement", "Plants dead, irrigation broken" }),
    };

    private static readonly string[] GoodNotes =
    {
        "Good condition", "Minor scratches only", "Paint wearing slightly", "Clean and fully working", "Small dent, no repair needed",
    };

    public DemoData(Dictionary<string, Role> roles, DateTime utcNow)
    {
        _roles = roles;
        _now = utcNow;
    }

    public void Build()
    {
        CreateDistricts();
        CreateAssetTypes();
        CreateUsers();
        CreateAssets();
        CreateHistory();
        CreateCitizenReports();
    }

    private void CreateDistricts()
    {
        foreach (var seed in DistrictSeeds)
        {
            Districts.Add(new District { Name = seed.Name });
        }
    }

    private void CreateAssetTypes()
    {
        foreach (var seed in TypeSeeds)
        {
            AssetTypes.Add(new AssetType { Name = seed.Name, Prefix = seed.Prefix, IconName = seed.Icon });
        }
    }

    private void CreateUsers()
    {
        var adminHash = BCrypt.Net.BCrypt.HashPassword(DbSeeder.AdminPassword);
        var inspectorHash = BCrypt.Net.BCrypt.HashPassword(DbSeeder.InspectorPassword);
        var technicianHash = BCrypt.Net.BCrypt.HashPassword(DbSeeder.TechnicianPassword);

        _admins.Add(NewUser("Rana Khalil", "admin@cityassets.local", "+962790000001", RoleNames.Admin, null, adminHash));

        var inspector1 = NewUser("Omar Saleh", "inspector1@cityassets.local", "+962790000002", RoleNames.Inspector, Districts[0], inspectorHash);
        var inspector2 = NewUser("Sara Nasser", "inspector2@cityassets.local", "+962790000003", RoleNames.Inspector, Districts[2], inspectorHash);

        // Two inspectors cover four districts: each walks their own district and the one next to it.
        _inspectorByDistrict[Districts[0]] = inspector1;
        _inspectorByDistrict[Districts[1]] = inspector1;
        _inspectorByDistrict[Districts[2]] = inspector2;
        _inspectorByDistrict[Districts[3]] = inspector2;

        // Together the three technicians cover all six asset types.
        NewTechnician("Khaled Mansour", "technician1@cityassets.local", "+962790000004", Districts[0], technicianHash, "BEN", "BIN", "PLN");
        NewTechnician("Yousef Azzam", "technician2@cityassets.local", "+962790000005", Districts[1], technicianHash, "STL", "SGN");
        NewTechnician("Hadi Qasem", "technician3@cityassets.local", "+962790000006", Districts[3], technicianHash, "BSH", "BEN", "SGN");
    }

    private User NewUser(string name, string email, string phone, string role, District? district, string passwordHash)
    {
        var user = new User
        {
            FullName = name,
            Email = email,
            PhoneNumber = phone,
            PasswordHash = passwordHash,
            Role = _roles[role],
            District = district,
            IsActive = true,
            CreatedAt = _now.AddDays(-365),
        };
        Users.Add(user);
        return user;
    }

    private void NewTechnician(string name, string email, string phone, District district, string passwordHash, params string[] prefixes)
    {
        var technician = NewUser(name, email, phone, RoleNames.Technician, district, passwordHash);
        foreach (var prefix in prefixes)
        {
            technician.Specialties.Add(new TechnicianSpecialty { AssetType = AssetTypes.Single(t => t.Prefix == prefix) });
        }
        _technicians.Add(technician);
    }

    private void CreateAssets()
    {
        var counters = AssetTypes.ToDictionary(t => t, _ => 0);

        for (var d = 0; d < Districts.Count; d++)
        {
            var seed = DistrictSeeds[d];
            for (var i = 0; i < 16; i++)
            {
                var type = AssetTypes[(i + d) % AssetTypes.Count];
                counters[type]++;

                Assets.Add(new Asset
                {
                    Code = $"{type.Prefix}-{counters[type]:D6}",
                    AssetType = type,
                    District = Districts[d],
                    Street = seed.Streets[_rng.Next(seed.Streets.Length)],
                    // About 500 m around the district centre.
                    Latitude = Math.Round(seed.Lat + (_rng.NextDouble() * 2 - 1) * 0.0045, 6),
                    Longitude = Math.Round(seed.Lng + (_rng.NextDouble() * 2 - 1) * 0.0055, 6),
                    InstallDate = new DateTime(2016, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(_rng.Next(0, 3285)),
                    Status = AssetStatus.Active,
                    ConditionRating = null,
                    CreatedAt = _now.AddDays(-_rng.Next(300, 330)),
                });
            }
        }
    }

    /// <summary>
    /// Splits the 64 assets into scenarios:
    /// 6 never inspected (grey markers), 25 with a work order (4 Open, 4 Assigned, 4 InProgress,
    /// 4 Completed, 6 Verified, 3 Cancelled) and 33 inspected without a work order (2 of them retired).
    /// Inspections: 25 + 33 + 22 earlier ones = 80.
    /// </summary>
    private void CreateHistory()
    {
        var shuffled = Assets.OrderBy(_ => _rng.Next()).ToList();
        var index = 0;
        List<Asset> Take(int count)
        {
            var part = shuffled.Skip(index).Take(count).ToList();
            index += count;
            return part;
        }

        Take(6); // never inspected: ConditionRating stays null
        var open = Take(4);
        var assigned = Take(4);
        var inProgress = Take(4);
        var completed = Take(4);
        var verified = Take(6);
        var cancelled = Take(3);
        var healthy = shuffled.Skip(index).ToList(); // 33

        // "Days ago" of the inspection that created each order. Spread over 6 months for the charts.
        var withWorkOrder = new List<(Asset Asset, WorkOrderStatus Status, int DaysAgo)>();
        withWorkOrder.AddRange(Zip(open, WorkOrderStatus.Open, 1, 3, 6, 10));
        withWorkOrder.AddRange(Zip(assigned, WorkOrderStatus.Assigned, 4, 9, 12, 18));
        withWorkOrder.AddRange(Zip(inProgress, WorkOrderStatus.InProgress, 6, 11, 16, 25));
        withWorkOrder.AddRange(Zip(completed, WorkOrderStatus.Completed, 8, 14, 22, 33));
        withWorkOrder.AddRange(Zip(verified, WorkOrderStatus.Verified, 170, 140, 110, 80, 55, 38));
        withWorkOrder.AddRange(Zip(cancelled, WorkOrderStatus.Cancelled, 150, 90, 45));

        for (var i = 0; i < withWorkOrder.Count; i++)
        {
            var (asset, status, daysAgo) = withWorkOrder[i];
            CreateWorkOrderCase(
                asset, status, daysAgo,
                withEarlierInspection: i % 2 == 0 && i < 22,      // 11 of the 25
                forceUrgent: i == 0,                              // newest Open order is Urgent
                reopened: status == WorkOrderStatus.Assigned && daysAgo == 12);
        }

        for (var i = 0; i < healthy.Count; i++)
        {
            var asset = healthy[i];
            var daysAgo = _rng.Next(1, 176);
            if (i < 11)
            {
                AddInspection(asset, daysAgo + _rng.Next(30, 61), _rng.Next(3, 6));
            }

            // The last 3 are damaged but no work order has been created yet.
            var rating = i >= healthy.Count - 3 ? 2 : _rng.Next(3, 6);
            AddInspection(asset, daysAgo, rating);
        }

        // Two retired assets: hidden from the map, history kept (FR-14).
        healthy[11].Status = AssetStatus.Removed;
        healthy[12].Status = AssetStatus.Removed;
    }

    private static IEnumerable<(Asset, WorkOrderStatus, int)> Zip(List<Asset> assets, WorkOrderStatus status, params int[] daysAgo) =>
        assets.Select((asset, i) => (asset, status, daysAgo[i]));

    private void CreateWorkOrderCase(Asset asset, WorkOrderStatus status, int daysAgo, bool withEarlierInspection, bool forceUrgent, bool reopened)
    {
        if (withEarlierInspection)
        {
            AddInspection(asset, daysAgo + _rng.Next(30, 61), _rng.Next(3, 5));
        }

        var rating = forceUrgent ? 1 : _rng.Next(1, 3);
        var inspection = AddInspection(asset, daysAgo, rating);

        var priority = forceUrgent
            ? WorkOrderPriority.Urgent
            : rating == 1
                ? (_rng.Next(3) == 0 ? WorkOrderPriority.Urgent : WorkOrderPriority.High)
                : (_rng.Next(2) == 0 ? WorkOrderPriority.Medium : WorkOrderPriority.Low);

        var createdAt = inspection.InspectedAt.AddMinutes(_rng.Next(5, 60));
        var workOrder = new WorkOrder
        {
            Asset = asset,
            Inspection = inspection,
            CreatedBy = inspection.Inspector,
            Title = $"Repair {asset.AssetType.Name.ToLowerInvariant()} {asset.Code} on {asset.Street}",
            Description = inspection.Notes ?? "Damage found during inspection",
            Priority = priority,
            Status = status,
            CreatedAt = createdAt,
            DueDate = createdAt.AddDays(DueDays(priority)),
        };
        WorkOrders.Add(workOrder);

        // Workflow side effect: creating an order puts the asset under maintenance; urgent orders notify admins.
        asset.Status = AssetStatus.UnderMaintenance;
        if (priority == WorkOrderPriority.Urgent)
        {
            foreach (var admin in _admins)
            {
                Notify(admin, workOrder, createdAt, "Urgent work order created",
                    $"Urgent work order for {asset.Code}: {workOrder.Description}.");
            }
        }

        var isAssigned = status is WorkOrderStatus.Assigned or WorkOrderStatus.InProgress
            or WorkOrderStatus.Completed or WorkOrderStatus.Verified
            || (status == WorkOrderStatus.Cancelled && _rng.Next(2) == 0); // cancelled while Open or Assigned

        if (isAssigned)
        {
            var technician = PickTechnician(asset.AssetType);
            workOrder.AssignedTo = technician;
            workOrder.AssignedAt = createdAt.AddHours(_rng.Next(2, 21));
            Notify(technician, workOrder, workOrder.AssignedAt.Value, "Work order assigned",
                $"You have been assigned to repair {asset.Code} on {asset.Street}.");
        }

        if (status is WorkOrderStatus.InProgress or WorkOrderStatus.Completed or WorkOrderStatus.Verified)
        {
            workOrder.StartedAt = workOrder.AssignedAt!.Value.AddHours(_rng.Next(12, 31));
        }

        if (status is WorkOrderStatus.Completed or WorkOrderStatus.Verified)
        {
            workOrder.CompletedAt = workOrder.StartedAt!.Value.AddHours(_rng.Next(4, 97));
            workOrder.AfterPhotoUrl = AfterPhoto;
            workOrder.ActualCost = _rng.Next(2000, 80001) / 100m; // 20.00 to 800.00
            Notify(workOrder.CreatedBy, workOrder, workOrder.CompletedAt.Value, "Work order completed",
                $"{asset.Code} has been repaired and is waiting for your verification.");
        }

        if (status == WorkOrderStatus.Verified)
        {
            workOrder.VerifiedAt = workOrder.CompletedAt!.Value.AddHours(_rng.Next(6, 41));
            Notify(workOrder.AssignedTo!, workOrder, workOrder.VerifiedAt.Value, "Work order verified",
                $"Your repair of {asset.Code} has been verified.");

            // Verify: the asset becomes Active with rating 5.
            asset.Status = AssetStatus.Active;
            asset.ConditionRating = 5;
        }

        if (status == WorkOrderStatus.Cancelled)
        {
            // Cancel: the asset goes back to Active (rating stays as inspected).
            asset.Status = AssetStatus.Active;
        }

        if (reopened)
        {
            // Completed once, then reopened by the inspector: back to Assigned with a reason.
            workOrder.ReopenReason = "The repair did not hold: the damage is visible again.";
            Notify(workOrder.AssignedTo!, workOrder, createdAt.AddDays(4), "Work order reopened",
                $"The repair of {asset.Code} was reopened: {workOrder.ReopenReason}");
        }
    }

    private Inspection AddInspection(Asset asset, int daysAgo, int rating)
    {
        var typeSeed = TypeSeeds.Single(t => t.Prefix == asset.AssetType.Prefix);
        var notes = rating <= 2
            ? typeSeed.DamageNotes[_rng.Next(typeSeed.DamageNotes.Length)]
            : GoodNotes[_rng.Next(GoodNotes.Length)];

        var inspection = new Inspection
        {
            Asset = asset,
            Inspector = _inspectorByDistrict[asset.District],
            ConditionRating = rating,
            Notes = notes,
            PhotoUrl = rating <= 2 ? DamagePhoto : null, // photo required at 2 or below
            InspectedAt = DaysAgo(daysAgo),
        };
        Inspections.Add(inspection);

        // Saving an inspection updates the asset (FR-16). Inspections are added oldest first.
        asset.ConditionRating = rating;
        asset.LastInspectedAt = inspection.InspectedAt;
        return inspection;
    }

    private void CreateCitizenReports()
    {
        var bench = Assets.First(a => a.AssetType.Prefix == "BEN" && a.Status == AssetStatus.Active);
        var sign = Assets.First(a => a.AssetType.Prefix == "SGN" && a.Status == AssetStatus.Active);
        var sweifieh = DistrictSeeds[3];

        // 192.0.2.x is a range reserved for documentation, not a real address.
        CitizenReports.Add(new CitizenReport
        {
            Asset = bench, Latitude = bench.Latitude, Longitude = bench.Longitude,
            Description = "The bench seat is broken and has sharp edges.",
            PhotoUrl = DamagePhoto, Status = CitizenReportStatus.New,
            SubmitterIp = "192.0.2.10", CreatedAt = DaysAgo(2),
        });
        CitizenReports.Add(new CitizenReport
        {
            Asset = null, Latitude = sweifieh.Lat + 0.0012, Longitude = sweifieh.Lng - 0.0015,
            Description = "A streetlight pole is leaning over the pavement near the roundabout.",
            Status = CitizenReportStatus.New, SubmitterIp = "192.0.2.24", CreatedAt = DaysAgo(1),
        });
        CitizenReports.Add(new CitizenReport
        {
            Asset = sign, Latitude = sign.Latitude, Longitude = sign.Longitude,
            Description = "Sticker on the sign.",
            Status = CitizenReportStatus.Dismissed, SubmitterIp = "192.0.2.10", CreatedAt = DaysAgo(20),
        });
    }

    private User PickTechnician(AssetType type)
    {
        // FR-18: only a technician whose specialties include the asset type.
        var qualified = _technicians.Where(t => t.Specialties.Any(s => s.AssetType == type)).ToList();
        return qualified[_rng.Next(qualified.Count)];
    }

    private void Notify(User user, WorkOrder workOrder, DateTime at, string title, string message)
    {
        var notification = new Notification
        {
            User = user,
            Title = title,
            Message = message,
            CreatedAt = at,
            IsRead = at < _now.AddDays(-7), // older ones already read
        };
        Notifications.Add((notification, workOrder));
    }

    private static int DueDays(WorkOrderPriority priority) => priority switch
    {
        WorkOrderPriority.Urgent => 2,
        WorkOrderPriority.High => 5,
        WorkOrderPriority.Medium => 10,
        _ => 21,
    };

    /// <summary>A UTC time during working hours (09:00-16:59 Amman, UTC+3) on the day "daysAgo" days before today.</summary>
    private DateTime DaysAgo(int daysAgo) =>
        _now.Date.AddDays(-daysAgo).AddHours(_rng.Next(6, 14)).AddMinutes(_rng.Next(0, 60));
}
