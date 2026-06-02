import axios from 'axios';
import { PolicyStatus, PolicyType } from '../types/loyaltyPolicy';
import type { LoyaltyPolicyDetailDto, LoyaltyPolicyListDto, CreateLoyaltyPolicyRequest } from '../types/loyaltyPolicy';

const api = axios.create({
  baseURL: 'http://localhost:5000/api',
  headers: { 'Content-Type': 'application/json' },
});

const userId = () => localStorage.getItem('userId') || 'backoffice-user';

api.interceptors.request.use((config) => {
  config.headers['X-User-Id'] = userId();
  return config;
});

export const loyaltyPolicyApi = {
  getAll: (params?: { type?: PolicyType; status?: PolicyStatus; isActive?: boolean }) =>
    api.get<LoyaltyPolicyListDto[]>('/loyalty-policies', { params }).then((r) => r.data),

  getById: (id: string) =>
    api.get<LoyaltyPolicyDetailDto>(`/loyalty-policies/${id}`).then((r) => r.data),

  create: (data: CreateLoyaltyPolicyRequest) =>
    api.post<LoyaltyPolicyDetailDto>('/loyalty-policies', data).then((r) => r.data),

  update: (id: string, data: CreateLoyaltyPolicyRequest) =>
    api.put<LoyaltyPolicyDetailDto>(`/loyalty-policies/${id}`, data).then((r) => r.data),

  delete: (id: string) => api.delete(`/loyalty-policies/${id}`),

  submitForApproval: (id: string) =>
    api.post(`/loyalty-policies/${id}/submit-approval`, { requestedBy: userId() }),

  approve: (id: string, notes = '') =>
    api.post(`/loyalty-policies/${id}/approve`, { notes }),

  reject: (id: string, notes: string) =>
    api.post(`/loyalty-policies/${id}/reject`, { notes }),
};

export const engineApi = {
  getActivePolicies: (type?: PolicyType) =>
    api.get<LoyaltyPolicyListDto[]>('/engine/policies/active', { params: { type } }).then((r) => r.data),
};
