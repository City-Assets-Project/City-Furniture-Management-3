export type Role = 'Admin' | 'Inspector' | 'Technician';
export type Priority = 'Low' | 'Medium' | 'High' | 'Urgent';
export type OrderStatus = 'Open' | 'Assigned' | 'InProgress' | 'Completed' | 'Verified' | 'Cancelled';
export const PRIORITIES: Priority[] = ['Low', 'Medium', 'High', 'Urgent'];
export const STATUSES: OrderStatus[] = ['Open', 'Assigned', 'InProgress', 'Completed', 'Verified', 'Cancelled'];
export interface CurrentUser { id: number; fullName: string; email: string; phoneNumber: string; role: Role; districtId: number | null; districtName: string | null; }
export interface LoginResponse { token: string; expiresAt: string; user: CurrentUser; }
export interface InspectionAsset {
  id: number; code: string; assetTypeId: number; assetType: string; district: string; street: string;
  status: string; conditionRating: number | null; photoUrl: string | null; latitude: number; longitude: number;
}
export interface Inspection {
  id: number; assetId: number; assetCode: string; inspectorId: number; inspectorName: string;
  conditionRating: number; notes: string | null; photoUrl: string | null; inspectedAt: string;
  workOrderId: number | null; canCreateWorkOrder: boolean;
}
export interface WorkOrder {
  id: number; assetId: number; assetCode: string; assetTypeId: number; assetType: string; district: string;
  street: string; assetStatus: string; inspectionId: number | null; createdById: number; createdByName: string;
  assignedToId: number | null; technicianName: string | null; title: string; description: string;
  priority: Priority; status: OrderStatus; dueDate: string; createdAt: string; assignedAt: string | null;
  startedAt: string | null; completedAt: string | null; verifiedAt: string | null; beforePhotoUrl: string | null;
  afterPhotoUrl: string | null; actualCost: number | null; reopenReason: string | null; isOverdue: boolean;
  latitude: number; longitude: number;
}
export interface MapPoint {
  id: number; assetCode: string; title: string; priority: Priority; status: OrderStatus;
  isOverdue: boolean; latitude: number; longitude: number;
}
export interface Page<T> { items: T[]; totalCount: number; page: number; pageSize: number; totalPages: number; }
export interface EligibleTechnician { id: number; fullName: string; }
export interface InspectionInput { assetId: number; conditionRating: number; notes: string; photoUrl: string | null; }
export interface OrderInput { inspectionId: number; title: string; description: string; priority: string; dueDate: string; }
