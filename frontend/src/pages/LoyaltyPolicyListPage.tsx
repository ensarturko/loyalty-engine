import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Badge,
  Button,
  Popconfirm,
  Space,
  Table,
  Tag,
  Tooltip,
  Typography,
  message,
} from 'antd';
import {
  CheckOutlined,
  CloseOutlined,
  DeleteOutlined,
  EditOutlined,
  PlusOutlined,
  SendOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import dayjs from 'dayjs';
import { loyaltyPolicyApi } from '../api/loyaltyPolicyApi';
import { PolicyStatus, PolicyType } from '../types/loyaltyPolicy';
import type { LoyaltyPolicyListDto } from '../types/loyaltyPolicy';

const { Title } = Typography;

const STATUS_COLORS: Record<PolicyStatus, string> = {
  [PolicyStatus.Draft]: 'default',
  [PolicyStatus.PendingApproval]: 'processing',
  [PolicyStatus.Approved]: 'success',
  [PolicyStatus.Rejected]: 'error',
};

const STATUS_LABELS: Record<PolicyStatus, string> = {
  [PolicyStatus.Draft]: 'Draft',
  [PolicyStatus.PendingApproval]: 'Pending Approval',
  [PolicyStatus.Approved]: 'Approved',
  [PolicyStatus.Rejected]: 'Rejected',
};

const TYPE_LABELS: Record<PolicyType, string> = {
  [PolicyType.Earning]: 'Earning',
  [PolicyType.Usage]: 'Redemption',
};

export default function LoyaltyPolicyListPage() {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [messageApi, contextHolder] = message.useMessage();

  const { data, isLoading } = useQuery({
    queryKey: ['loyalty-policies'],
    queryFn: () => loyaltyPolicyApi.getAll(),
  });

  const deleteMut = useMutation({
    mutationFn: loyaltyPolicyApi.delete,
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['loyalty-policies'] }); messageApi.success('Policy deleted'); },
    onError: () => messageApi.error('Delete failed'),
  });

  const submitMut = useMutation({
    mutationFn: loyaltyPolicyApi.submitForApproval,
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['loyalty-policies'] }); messageApi.success('Submitted for approval'); },
  });

  const approveMut = useMutation({
    mutationFn: (id: string) => loyaltyPolicyApi.approve(id),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['loyalty-policies'] }); messageApi.success('Approval recorded'); },
  });

  const rejectMut = useMutation({
    mutationFn: (id: string) => loyaltyPolicyApi.reject(id, 'Rejected'),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['loyalty-policies'] }); messageApi.warning('Policy rejected'); },
  });

  const columns = [
    { title: 'Priority', dataIndex: 'priority', width: 80, sorter: (a: LoyaltyPolicyListDto, b: LoyaltyPolicyListDto) => a.priority - b.priority },
    { title: 'Code', dataIndex: 'code', render: (v: string) => <strong>{v}</strong> },
    { title: 'External Code', dataIndex: 'externalCode' },
    {
      title: 'Type',
      dataIndex: 'policyType',
      render: (v: PolicyType) => (
        <Tag color={v === PolicyType.Earning ? 'blue' : 'purple'}>{TYPE_LABELS[v]}</Tag>
      ),
      filters: [
        { text: 'Earning', value: PolicyType.Earning },
        { text: 'Usage', value: PolicyType.Usage },
      ],
      onFilter: (value: unknown, record: LoyaltyPolicyListDto) => record.policyType === value,
    },
    { title: 'Start Date', dataIndex: 'startDate', render: (v: string) => v ? dayjs(v).format('DD.MM.YYYY') : '-' },
    { title: 'End Date', dataIndex: 'endDate', render: (v: string) => v ? dayjs(v).format('DD.MM.YYYY') : '-' },
    {
      title: 'Status',
      dataIndex: 'status',
      render: (v: PolicyStatus) => <Badge status={STATUS_COLORS[v] as any} text={STATUS_LABELS[v]} />,
    },
    {
      title: 'Active',
      dataIndex: 'isActive',
      render: (v: boolean) => <Tag color={v ? 'green' : 'red'}>{v ? 'Active' : 'Inactive'}</Tag>,
    },
    {
      title: 'Actions',
      width: 220,
      render: (_: unknown, record: LoyaltyPolicyListDto) => (
        <Space>
          <Tooltip title="Edit">
            <Button size="small" icon={<EditOutlined />} onClick={() => navigate(`/loyalty-policies/${record.id}/edit`)} />
          </Tooltip>

          {(record.status === PolicyStatus.Draft || record.status === PolicyStatus.Rejected) && (
            <Tooltip title="Submit for Approval">
              <Button size="small" icon={<SendOutlined />} type="primary" ghost onClick={() => submitMut.mutate(record.id)} />
            </Tooltip>
          )}

          {record.status === PolicyStatus.PendingApproval && (
            <>
              <Tooltip title="Approve">
                <Button size="small" icon={<CheckOutlined />} type="primary" onClick={() => approveMut.mutate(record.id)} />
              </Tooltip>
              <Tooltip title="Reject">
                <Button size="small" icon={<CloseOutlined />} danger onClick={() => rejectMut.mutate(record.id)} />
              </Tooltip>
            </>
          )}

          <Popconfirm
            title="Delete policy"
            description="Are you sure you want to delete this policy?"
            onConfirm={() => deleteMut.mutate(record.id)}
            okText="Yes"
            cancelText="No"
          >
            <Button size="small" danger icon={<DeleteOutlined />} />
          </Popconfirm>
        </Space>
      ),
    },
  ];

  return (
    <div style={{ padding: 24 }}>
      {contextHolder}
      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 16 }}>
        <Title level={4} style={{ margin: 0 }}>Loyalty Policies</Title>
        <Button type="primary" icon={<PlusOutlined />} onClick={() => navigate('/loyalty-policies/new')}>
          Add Policy
        </Button>
      </div>

      <Table
        rowKey="id"
        loading={isLoading}
        dataSource={data}
        columns={columns}
        pagination={{ pageSize: 20 }}
        size="middle"
        bordered
      />
    </div>
  );
}
