# Lifecycle rules (to implement in service layer)

## Walk through the project

1. As Admin, open the asset inventory, register an asset and open its QR label. The printed link opens the inspection for staff or the damage report for a visitor.
2. As Inspector, scan the tag or choose **New inspection** on the assets map. Save a rating of 1 or 2 with a photo, then use **Create work order**. You can also resume from the inspection history on the asset.
3. As Admin, open the work order from its notification or the work order list, then assign a technician whose specialties cover the asset.
4. As Technician, open the assigned order from notifications, **My work orders**, or its map pin. Start the repair and complete it with the after photo and actual cost.
5. As Inspector or Admin, open the completed order and verify the repair. Open the linked asset to see its updated rating and location on the map.
6. For a public report, use the printed QR or **Report damage without signing in**. The Admin reviews submissions in **Citizen reports** and can open the resulting work order after conversion.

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
