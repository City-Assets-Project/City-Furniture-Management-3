import { OrderStatus, Priority, Role } from '../../shared/maintenance/maintenance-models';

export type AssetStatus = 'Active' | 'UnderMaintenance' | 'Removed';
export type ConditionGroup = 'good' | 'fair' | 'poor' | 'none';
export type CitizenReportStatus = 'New' | 'Converted' | 'Dismissed';
export const ROLES: Role[] = ['Admin', 'Inspector', 'Technician'];

export interface User {
  id: number; fullName: string; email: string; phoneNumber: string; role: Role;
  districtId: number | null; districtName: string | null; isActive: boolean; createdAt: string;
}
export interface UserInput { fullName: string; email: string; phoneNumber: string; role: string; districtId: number | null; password: string; }
export interface Specialty { assetTypeId: number; name: string; }
export interface AssetType { id: number; name: string; prefix: string; iconName: string; assetCount: number; }
export type AssetTypeInput = Pick<AssetType, 'name' | 'prefix' | 'iconName'>;
export interface District { id: number; name: string; assetCount: number; userCount: number; }

export interface Asset {
  id: number; code: string; assetTypeId: number; assetTypeName: string; assetTypeIconName: string;
  districtId: number; districtName: string; street: string; latitude: number; longitude: number; installDate: string;
  photoUrl: string | null; conditionRating: number | null; status: AssetStatus; lastInspectedAt: string | null;
}
export type AssetInput = Pick<Asset, 'assetTypeId' | 'districtId' | 'street' | 'latitude' | 'longitude' | 'installDate' | 'photoUrl'>;
export interface AssetMarker {
  id: number; code: string; assetTypeName: string; street: string; latitude: number; longitude: number;
  conditionRating: number | null; condition: ConditionGroup; status: AssetStatus;
}

export interface DashboardOrder { id: number; title: string; assetCode: string; priority: Priority; status: OrderStatus; dueDate: string; isOverdue: boolean; }
export interface DashboardMonth { year: number; month: number; opened: number; completed: number; }
export interface DamagedDistrict { districtId: number; name: string; damaged: number; }
export interface Dashboard {
  scope: string; totalAssets: number | null; assetsUnderMaintenance: number | null;
  conditions: { good: number; fair: number; poor: number; notInspected: number } | null;
  openOrders: number; overdueOrders: number; assignedOrders: number; inProgressOrders: number; awaitingVerification: number;
  newCitizenReports: number | null; dueNext: DashboardOrder[];
  averageRepairDays: number | null; completedThisMonth: number; monthlyOrders: DashboardMonth[]; damagedByDistrict: DamagedDistrict[];
}
export interface AppNotification { id: number; title: string; message: string; link: string | null; isRead: boolean; createdAt: string; }

export interface ReportCount { name: string; orders: number; }
export interface ReportGroup extends ReportCount { finished: number; cost: number; averageRepairDays: number | null; }
export interface MaintenanceReport {
  from: string; to: string; totalOrders: number; finishedOrders: number; overdueOrders: number; totalCost: number;
  averageRepairDays: number | null; byStatus: ReportCount[]; byPriority: ReportCount[]; byDistrict: ReportGroup[];
  byAssetType: ReportGroup[]; byTechnician: ReportGroup[]; byMonth: { year: number; month: number; orders: number; cost: number }[];
}
export interface AuditEntry { id: number; timestamp: string; userName: string; action: string; entityName: string; entityId: number; details: string | null; }
export interface CitizenReport {
  id: number; assetId: number | null; assetCode: string | null; latitude: number; longitude: number; description: string;
  photoUrl: string | null; status: CitizenReportStatus; workOrderId: number | null; createdAt: string;
}
export interface ConvertReportInput { assetId: number | null; title: string; priority: string; dueDate: string; }
export interface ReportAsset { code: string; type: string; street: string; }
