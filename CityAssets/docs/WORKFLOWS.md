# Lifecycle rules (to implement in service layer)

## WorkOrder
- Create from inspection → Open (asset UnderMaintenance)
- Open → Assigned (admin assigns matching technician specialty)
- Assigned → InProgress (assigned technician starts)
- InProgress → Completed (after photo + actual cost required)
- Completed → Verified (inspector/admin; asset Active and condition 5)
- Completed → Assigned (reopen with reason)
- Open/Assigned → Cancelled (admin; asset Active)
- Verified and Cancelled are final.

## Asset
- Create → Active
- Active → UnderMaintenance (work order created)
- UnderMaintenance → Active (verified/cancelled)
- Active → Removed (admin retire; final)
- Cannot retire while UnderMaintenance.

API must reject invalid transitions (400) and duplicate open work order per asset (409).
