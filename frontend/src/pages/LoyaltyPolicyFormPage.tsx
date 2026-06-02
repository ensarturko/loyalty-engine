import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Button,
  Checkbox,
  Col,
  DatePicker,
  Form,
  Input,
  InputNumber,
  Row,
  Select,
  Space,
  Tabs,
  Tag,
  Timeline,
  Typography,
  message,
} from 'antd';
import { useNavigate, useParams } from 'react-router-dom';
import dayjs from 'dayjs';
import { loyaltyPolicyApi } from '../api/loyaltyPolicyApi';
import { ApprovalStatus, ConditionType, PolicyType } from '../types/loyaltyPolicy';
import type { CreateLoyaltyPolicyRequest } from '../types/loyaltyPolicy';
import ConditionBuilder from '../components/ConditionBuilder';
import ActionBuilder from '../components/ActionBuilder';
import { useEffect, useState } from 'react';

const { Title, Text } = Typography;

const APPROVAL_STATUS_LABELS: Record<ApprovalStatus, string> = {
  [ApprovalStatus.Pending]: 'Pending',
  [ApprovalStatus.FirstApproved]: '1st Approval Given',
  [ApprovalStatus.FullyApproved]: 'Fully Approved',
  [ApprovalStatus.Rejected]: 'Rejected',
};

export default function LoyaltyPolicyFormPage() {
  const { id } = useParams<{ id?: string }>();
  const isEdit = Boolean(id);
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [messageApi, contextHolder] = message.useMessage();
  const [form] = Form.useForm();
  const [policyType, setPolicyType] = useState<PolicyType>(PolicyType.Earning);

  const { data: detail } = useQuery({
    queryKey: ['loyalty-policy', id],
    queryFn: () => loyaltyPolicyApi.getById(id!),
    enabled: isEdit,
  });

  useEffect(() => {
    if (detail) {
      setPolicyType(detail.policyType);
      form.setFieldsValue({
        ...detail,
        startDate: detail.startDate ? dayjs(detail.startDate) : null,
        endDate: detail.endDate ? dayjs(detail.endDate) : null,
      });
    }
  }, [detail, form]);

  const createMut = useMutation({
    mutationFn: loyaltyPolicyApi.create,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['loyalty-policies'] });
      messageApi.success('Policy created');
      navigate('/loyalty-policies');
    },
    onError: (err: any) => messageApi.error(err?.response?.data?.message ?? 'Error occurred'),
  });

  const updateMut = useMutation({
    mutationFn: ({ id, data }: { id: string; data: CreateLoyaltyPolicyRequest }) =>
      loyaltyPolicyApi.update(id, data),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['loyalty-policies'] });
      qc.invalidateQueries({ queryKey: ['loyalty-policy', id] });
      messageApi.success('Policy updated');
    },
    onError: (err: any) => messageApi.error(err?.response?.data?.message ?? 'Error occurred'),
  });

  const onFinish = (values: any) => {
    const payload: CreateLoyaltyPolicyRequest = {
      ...values,
      startDate: values.startDate?.toISOString(),
      endDate: values.endDate?.toISOString(),
      conditions: values.conditions ?? [],
      actions: values.actions ?? [],
    };
    if (isEdit) updateMut.mutate({ id: id!, data: payload });
    else createMut.mutate(payload);
  };

  const isPending = createMut.isPending || updateMut.isPending;

  const tabItems = [
    {
      key: 'main',
      label: 'Main',
      children: (
        <Row gutter={24}>
          <Col span={12}>
            <Form.Item label="Storefront" name="storeId" rules={[{ required: true }]}>
              <Select options={[{ value: 'Beymen', label: 'Beymen' }, { value: 'BeymenClub', label: 'Beymen Club' }]} />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item label="Policy Type" name="policyType" rules={[{ required: true }]}>
              <Select
                onChange={(v) => setPolicyType(v)}
                options={[
                  { value: PolicyType.Earning, label: 'Earning' },
                  { value: PolicyType.Usage, label: 'Usage' },
                ]}
              />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item label="Code" name="code" rules={[{ required: true }]}>
              <Input />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item label="External Code" name="externalCode">
              <Input />
            </Form.Item>
          </Col>
          <Col span={24}>
            <Form.Item label="Storefront Description" name="storefrontDescription">
              <Input.TextArea rows={2} />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item label="Start Date" name="startDate">
              <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
            </Form.Item>
          </Col>
          <Col span={12}>
            <Form.Item label="End Date" name="endDate">
              <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" />
            </Form.Item>
          </Col>
          <Col span={6}>
            <Form.Item label="Priority" name="priority" rules={[{ required: true }]}>
              <InputNumber min={1} style={{ width: '100%' }} />
            </Form.Item>
          </Col>
          <Col span={18}>
            <Form.Item label=" " colon={false}>
              <Space>
                <Form.Item name="isActive" valuePropName="checked" noStyle>
                  <Checkbox>Active</Checkbox>
                </Form.Item>
                <Form.Item name="showOnProductDetailEvenIfConditionNotMet" valuePropName="checked" noStyle>
                  <Checkbox>Show on product detail even if condition not met</Checkbox>
                </Form.Item>
              </Space>
            </Form.Item>
          </Col>
        </Row>
      ),
    },
    {
      key: 'conditions',
      label: 'Conditions',
      children: (
        <div>
          <Title level={5}>Trigger Products</Title>
          <Text type="secondary" style={{ display: 'block', marginBottom: 12 }}>
            Determines which products in the cart trigger this policy
          </Text>
          <Form.Item name="conditions" noStyle>
            <ConditionBuilderField hideTypes={[ConditionType.AppliedProduct]} />
          </Form.Item>
          <div style={{ marginTop: 24 }}>
            <Form.Item name="appliedProductsSameAsTrigger" valuePropName="checked">
              <Checkbox>Applied products same as trigger products?</Checkbox>
            </Form.Item>
          </div>
        </div>
      ),
    },
    {
      key: 'actions',
      label: 'Actions',
      children: (
        <div>
          <Title level={5}>Actions</Title>
          <Text type="secondary" style={{ display: 'block', marginBottom: 12 }}>
            Defines how the policy affects earning or redemption
          </Text>
          <Form.Item name="actions" noStyle>
            <ActionBuilderField policyType={policyType} />
          </Form.Item>
        </div>
      ),
    },
    ...(isEdit && detail?.approvals?.length
      ? [{
          key: 'approvals',
          label: 'Approval History',
          children: (
            <Timeline
              items={detail.approvals.map((a) => ({
                color: a.status === ApprovalStatus.FullyApproved ? 'green' : a.status === ApprovalStatus.Rejected ? 'red' : 'blue',
                children: (
                  <div>
                    <Tag>{APPROVAL_STATUS_LABELS[a.status]}</Tag>
                    <Text> — Requested by: {a.requestedBy}</Text>
                    {a.firstApprovalBy && (
                      <div><Text type="secondary">Approved by: {a.firstApprovalBy} — {dayjs(a.firstApprovalAt).format('DD.MM.YYYY HH:mm')}</Text></div>
                    )}
                    {a.notes && <div><Text type="secondary">Notes: {a.notes}</Text></div>}
                  </div>
                ),
              }))}
            />
          ),
        }]
      : []),
  ];

  return (
    <div style={{ padding: 24, maxWidth: 1100 }}>
      {contextHolder}
      <div style={{ marginBottom: 16 }}>
        <Button onClick={() => navigate('/loyalty-policies')} style={{ marginRight: 8 }}>← Back to List</Button>
        <Title level={4} style={{ display: 'inline', margin: 0 }}>
          {isEdit ? 'Edit Policy' : 'New Policy'}
        </Title>
      </div>

      <Form
        form={form}
        layout="vertical"
        onFinish={onFinish}
        initialValues={{
          storeId: 'Beymen',
          policyType: PolicyType.Earning,
          priority: 1,
          isActive: true,
          showOnProductDetailEvenIfConditionNotMet: false,
          appliedProductsSameAsTrigger: false,
          conditions: [],
          actions: [],
        }}
      >
        <Tabs items={tabItems} />
        <div style={{ marginTop: 16 }}>
          <Space>
            <Button type="primary" htmlType="submit" loading={isPending}>
              {isEdit ? 'Save' : 'Create'}
            </Button>
            <Button onClick={() => navigate('/loyalty-policies')}>Cancel</Button>
          </Space>
        </div>
      </Form>
    </div>
  );
}

function ConditionBuilderField({ value, onChange, hideTypes = [] }: { value?: any[]; onChange?: (v: any[]) => void; hideTypes?: ConditionType[] }) {
  return <ConditionBuilder value={value ?? []} onChange={onChange ?? (() => {})} hideTypes={hideTypes} />;
}

function ActionBuilderField({ value, onChange, policyType }: { value?: any[]; onChange?: (v: any[]) => void; policyType: PolicyType }) {
  return <ActionBuilder value={value ?? []} onChange={onChange ?? (() => {})} policyType={policyType} />;
}
