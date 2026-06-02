export enum PolicyType {
  Earning = 1,
  Usage = 2,
}

export enum PolicyStatus {
  Draft = 1,
  PendingApproval = 2,
  Approved = 3,
  Rejected = 4,
}

export enum ActionType {
  BonusPointRate = 1,
  InstallmentAsCash = 2,
  PointUsage = 3,
}

export enum ConditionType {
  TriggerProduct = 1,
  CustomerSegment = 2,
  CrmId = 3,
  TriggerCondition = 4,
  AppliedProduct = 5,
  ItemTag = 6,
}

export enum ApprovalStatus {
  Pending = 1,
  FirstApproved = 2,
  FullyApproved = 3,
  Rejected = 4,
}

export interface ConditionDto {
  id: string;
  conditionType: ConditionType;
  code: string;
  secondaryCode?: string;
  operator: string;
  value: string;
}

export interface ActionDto {
  id: string;
  actionType: ActionType;
  applicablePriceType?: string;
  rate?: number;
  pointsToUse?: number;
  pointValueEquivalent?: number;
  maxValue?: number;
  isRollingDiscount: boolean;
  installmentAsCash: boolean;
}

export interface ApprovalDto {
  id: string;
  requestedBy: string;
  firstApprovalBy?: string;
  firstApprovalAt?: string;
  secondApprovalBy?: string;
  secondApprovalAt?: string;
  status: ApprovalStatus;
  notes?: string;
  createdAt: string;
}

export interface LoyaltyPolicyListDto {
  id: string;
  storeId: string;
  code: string;
  externalCode?: string;
  policyType: PolicyType;
  startDate?: string;
  endDate?: string;
  priority: number;
  isActive: boolean;
  status: PolicyStatus;
  createdAt: string;
}

export interface LoyaltyPolicyDetailDto extends LoyaltyPolicyListDto {
  storefrontDescription?: string;
  showOnProductDetailEvenIfConditionNotMet: boolean;
  appliedProductsSameAsTrigger: boolean;
  createdBy: string;
  updatedAt: string;
  conditions: ConditionDto[];
  actions: ActionDto[];
  approvals: ApprovalDto[];
}

export interface CreateConditionRequest {
  conditionType: ConditionType;
  code: string;
  secondaryCode?: string;
  operator: string;
  value: string;
}

export interface CreateActionRequest {
  actionType: ActionType;
  applicablePriceType?: string;
  rate?: number;
  pointsToUse?: number;
  pointValueEquivalent?: number;
  maxValue?: number;
  isRollingDiscount: boolean;
  installmentAsCash: boolean;
}

export interface CreateLoyaltyPolicyRequest {
  storeId: string;
  code: string;
  externalCode?: string;
  storefrontDescription?: string;
  policyType: PolicyType;
  showOnProductDetailEvenIfConditionNotMet: boolean;
  startDate?: string;
  endDate?: string;
  priority: number;
  isActive: boolean;
  appliedProductsSameAsTrigger: boolean;
  conditions: CreateConditionRequest[];
  actions: CreateActionRequest[];
}
