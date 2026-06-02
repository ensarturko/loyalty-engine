import { Button, Checkbox, InputNumber, Select, Space, Tag } from 'antd';
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons';
import { ActionType, PolicyType } from '../types/loyaltyPolicy';
import type { CreateActionRequest } from '../types/loyaltyPolicy';

const ACTION_TYPE_OPTIONS = (policyType: PolicyType) => {
  if (policyType === PolicyType.Earning) {
    return [
      { value: ActionType.BonusPointRate, label: 'Bonus Point Rate' },
      { value: ActionType.InstallmentAsCash, label: 'Installment As Cash' },
    ];
  }
  return [{ value: ActionType.PointUsage, label: 'Point Usage' }];
};

interface Props {
  value: CreateActionRequest[];
  onChange: (v: CreateActionRequest[]) => void;
  policyType: PolicyType;
}

export default function ActionBuilder({ value, onChange, policyType }: Props) {
  const defaultAction = (): CreateActionRequest =>
    policyType === PolicyType.Earning
      ? { actionType: ActionType.BonusPointRate, applicablePriceType: 'CurrentPointsOnTop', isRollingDiscount: false, installmentAsCash: false }
      : { actionType: ActionType.PointUsage, isRollingDiscount: false, installmentAsCash: false };

  const add = () => onChange([...value, defaultAction()]);
  const update = (idx: number, patch: Partial<CreateActionRequest>) =>
    onChange(value.map((r, i) => (i === idx ? { ...r, ...patch } : r)));
  const remove = (idx: number) => onChange(value.filter((_, i) => i !== idx));

  return (
    <div>
      {value.map((row, idx) => (
        <div key={idx} style={{ border: '1px solid #f0f0f0', borderRadius: 8, padding: 16, marginBottom: 12, background: '#fafafa' }}>
          <Space wrap align="start">
            <div>
              <div style={{ fontSize: 12, color: '#888', marginBottom: 4 }}>Action Type</div>
              <Select
                value={row.actionType}
                style={{ width: 220 }}
                onChange={(v) => update(idx, { actionType: v })}
                options={ACTION_TYPE_OPTIONS(policyType)}
              />
            </div>

            {row.actionType === ActionType.BonusPointRate && (
              <>
                <div>
                  <div style={{ fontSize: 12, color: '#888', marginBottom: 4 }}>Applicable On</div>
                  <Select
                    value={row.applicablePriceType ?? 'CurrentPointsOnTop'}
                    style={{ width: 180 }}
                    onChange={(v) => update(idx, { applicablePriceType: v })}
                    options={[{ value: 'CurrentPointsOnTop', label: 'Current Points On Top' }]}
                  />
                </div>
                <div>
                  <div style={{ fontSize: 12, color: '#888', marginBottom: 4 }}>
                    Rate (%) <Tag color="orange">Over 100% allowed</Tag>
                  </div>
                  <InputNumber
                    value={row.rate}
                    min={1}
                    placeholder="e.g. 20"
                    style={{ width: 140 }}
                    onChange={(v) => update(idx, { rate: v ?? undefined })}
                  />
                </div>
              </>
            )}

            {row.actionType === ActionType.InstallmentAsCash && (
              <div style={{ paddingTop: 28 }}>
                <Checkbox
                  checked={row.installmentAsCash}
                  onChange={(e) => update(idx, { installmentAsCash: e.target.checked })}
                >
                  Earn full points on installment purchases
                </Checkbox>
              </div>
            )}

            {row.actionType === ActionType.PointUsage && (
              <>
                <div>
                  <div style={{ fontSize: 12, color: '#888', marginBottom: 4 }}>Points To Use</div>
                  <InputNumber value={row.pointsToUse} min={1} placeholder="e.g. 2500" style={{ width: 140 }} onChange={(v) => update(idx, { pointsToUse: v ?? undefined })} />
                </div>
                <div>
                  <div style={{ fontSize: 12, color: '#888', marginBottom: 4 }}>Value Equivalent (TL)</div>
                  <InputNumber value={row.pointValueEquivalent} min={1} placeholder="e.g. 18500" style={{ width: 160 }} onChange={(v) => update(idx, { pointValueEquivalent: v ?? undefined })} />
                </div>
                <div>
                  <div style={{ fontSize: 12, color: '#888', marginBottom: 4 }}>Max Value</div>
                  <InputNumber value={row.maxValue} min={1} placeholder="Optional" style={{ width: 130 }} onChange={(v) => update(idx, { maxValue: v ?? undefined })} />
                </div>
                <div style={{ paddingTop: 28 }}>
                  <Checkbox
                    checked={row.isRollingDiscount}
                    onChange={(e) => update(idx, { isRollingDiscount: e.target.checked })}
                  >
                    Apply Rolling Discount
                  </Checkbox>
                </div>
              </>
            )}

            <div style={{ paddingTop: 24 }}>
              <Button danger icon={<DeleteOutlined />} onClick={() => remove(idx)} />
            </div>
          </Space>
        </div>
      ))}
      <Button type="dashed" icon={<PlusOutlined />} onClick={add}>Add Action</Button>
    </div>
  );
}
