using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.WorkOrders;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

[Route("api/work-orders")]
[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Inspector + "," + RoleNames.Technician)]
public sealed class WorkOrdersController(IWorkOrderService service) : ApiControllerBase
{
    /// <summary>FR-17–21: search, filter and page work orders; technicians see only their own.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<WorkOrderDto>>> List([FromQuery] WorkOrderQuery query, CancellationToken ct)
    {
        var result = await service.ListAsync(query, User.GetUserId(), User.GetRole(), ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WorkOrderDto>> GetById(int id, CancellationToken ct)
    {
        var result = await service.GetAsync(id, User.GetUserId(), User.GetRole(), ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-19: paged list for the logged-in technician.</summary>
    [HttpGet("my")]
    [Authorize(Roles = RoleNames.Technician)]
    public async Task<ActionResult<PagedResult<WorkOrderDto>>> My([FromQuery] WorkOrderQuery query, CancellationToken ct)
    {
        var result = await service.ListAsync(query, User.GetUserId(), RoleNames.Technician, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-19: all non-final orders assigned to the current technician, for Leaflet.</summary>
    [HttpGet("my/map")]
    [Authorize(Roles = RoleNames.Technician)]
    public Task<List<WorkOrderMapPoint>> MyMap(CancellationToken ct) => service.MyMapAsync(User.GetUserId(), ct);

    /// <summary>FR-18: only active technicians with the asset's specialty.</summary>
    [HttpGet("{id:int}/eligible-technicians")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<List<EligibleTechnicianDto>>> EligibleTechnicians(int id, CancellationToken ct)
    {
        var result = await service.EligibleTechniciansAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-17: create a work order from a damaged inspection. Duplicate open orders return 409.</summary>
    [HttpPost]
    [Audit("WorkOrderCreated", "WorkOrder")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Inspector)]
    public async Task<ActionResult<WorkOrderDto>> Create(CreateWorkOrderRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, User.GetUserId(), User.GetRole(), ct);
        if (!result.IsSuccess) return ServiceProblem(result);
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPatch("{id:int}/assign")]
    [Audit("WorkOrderAssigned", "WorkOrder")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<WorkOrderDto>> Assign(int id, AssignWorkOrderRequest request, CancellationToken ct) =>
        Respond(await service.AssignAsync(id, request.TechnicianId, ct));

    [HttpPatch("{id:int}/start")]
    [Audit("WorkOrderStarted", "WorkOrder")]
    [Authorize(Roles = RoleNames.Technician)]
    public async Task<ActionResult<WorkOrderDto>> Start(int id, CancellationToken ct) =>
        Respond(await service.StartAsync(id, User.GetUserId(), ct));

    [HttpPatch("{id:int}/complete")]
    [Audit("WorkOrderCompleted", "WorkOrder")]
    [Authorize(Roles = RoleNames.Technician)]
    public async Task<ActionResult<WorkOrderDto>> Complete(int id, CompleteWorkOrderRequest request, CancellationToken ct) =>
        Respond(await service.CompleteAsync(id, User.GetUserId(), request, ct));

    [HttpPatch("{id:int}/verify")]
    [Audit("WorkOrderVerified", "WorkOrder")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Inspector)]
    public async Task<ActionResult<WorkOrderDto>> Verify(int id, CancellationToken ct) =>
        Respond(await service.VerifyAsync(id, ct));

    [HttpPatch("{id:int}/reopen")]
    [Audit("WorkOrderReopened", "WorkOrder")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Inspector)]
    public async Task<ActionResult<WorkOrderDto>> Reopen(int id, ReopenWorkOrderRequest request, CancellationToken ct) =>
        Respond(await service.ReopenAsync(id, request, ct));

    [HttpPatch("{id:int}/cancel")]
    [Audit("WorkOrderCancelled", "WorkOrder")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<WorkOrderDto>> Cancel(int id, CancellationToken ct) =>
        Respond(await service.CancelAsync(id, ct));

    private ActionResult<WorkOrderDto> Respond(ServiceResult<WorkOrderDto> result) =>
        result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
}
