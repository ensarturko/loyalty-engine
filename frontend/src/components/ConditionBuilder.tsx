import { Button, Input, Select, Space } from 'antd';
import { DeleteOutlined, PlusOutlined } from '@ant-design/icons';
import { ConditionType } from '../types/loyaltyPolicy';
import type { CreateConditionRequest } from '../types/loyaltyPolicy';

const CONDITION_CODES: Record<ConditionType, { code: string; label: string; secondaryCodes?: string[] }[]> = {
  [ConditionType.TriggerProduct]: [
    { code: 'item-attribute', label: 'Item Attribute', secondaryCodes: ['year', 'season', 'brand', 'category'] },
  ],
  [ConditionType.CustomerSegment]: [
    { code: 'Customer-Segment', label: 'Customer Segment' },
  ],
  [ConditionType.CrmId]: [
    { code: 'CRM-ID', label: 'CRM ID' },
  ],
  [ConditionType.TriggerCondition]: [
    { code: 'paid-total', label: 'Paid Total' },
  ],
  [ConditionType.AppliedProduct]: [
    { code: 'item-attribute', label: 'Item Attribute', secondaryCodes: ['year', 'season', 'brand', 'category'] },
  ],
  [ConditionType.ItemTag]: [
    { code: 'item-tag', label: 'Item Tag' },
  ],
};

const OPERATORS = ['=', '!=', 'in', 'not-in', '>=', '<=', '>', '<'];

const CONDITION_TYPE_LABELS: Record<ConditionType, string> = {
  [ConditionType.TriggerProduct]: 'Trigger Product',
  [ConditionType.CustomerSegment]: 'Customer Segment',
  [ConditionType.CrmId]: 'CRM ID',
  [ConditionType.TriggerCondition]: 'Trigger Condition',
  [ConditionType.AppliedProduct]: 'Applied Product',
  [ConditionType.ItemTag]: 'Item Tag',
};

interface Props {
  value: CreateConditionRequest[];
  onChange: (v: CreateConditionRequest[]) => void;
  hideTypes?: ConditionType[];
}

export default function ConditionBuilder({ value, onChange, hideTypes = [] }: Props) {
  const add = () =>
    onChange([...value, { conditionType: ConditionType.TriggerProduct, code: 'item-attribute', operator: '=', value: '' }]);

  const update = (idx: number, patch: Partial<CreateConditionRequest>) =>
    onChange(value.map((r, i) => (i === idx ? { ...r, ...patch } : r)));

  const remove = (idx: number) => onChange(value.filter((_, i) => i !== idx));

  const availableTypes = Object.values(ConditionType)
    .filter((t): t is ConditionType => typeof t === 'number' && !hideTypes.includes(t));

  return (
    <div>
      {value.map((row, idx) => {
        const codes = CONDITION_CODES[row.conditionType] ?? [];
        const selectedCode = codes.find((c) => c.code === row.code);
        return (
          <Space key={idx} style={{ display: 'flex', marginBottom: 8 }} align="start">
            <Select
              value={row.conditionType}
              style={{ width: 180 }}
              onChange={(v) => {
                const defaultCode = CONDITION_CODES[v]?.[0]?.code ?? '';
                update(idx, { conditionType: v, code: defaultCode, secondaryCode: undefined });
              }}
              options={availableTypes.map((t) => ({ value: t, label: CONDITION_TYPE_LABELS[t] }))}
            />
            <Select
              value={row.code}
              style={{ width: 160 }}
              onChange={(v) => update(idx, { code: v, secondaryCode: undefined })}
              options={codes.map((c) => ({ value: c.code, label: c.label }))}
            />
            {selectedCode?.secondaryCodes && (
              <Select
                value={row.secondaryCode}
                placeholder="Secondary Code"
                style={{ width: 120 }}
                onChange={(v) => update(idx, { secondaryCode: v })}
                options={selectedCode.secondaryCodes.map((s) => ({ value: s, label: s }))}
              />
            )}
            <Select
              value={row.operator}
              style={{ width: 90 }}
              onChange={(v) => update(idx, { operator: v })}
              options={OPERATORS.map((o) => ({ value: o, label: o }))}
            />
            <Input
              value={row.value}
              placeholder="Value (use ; for multiple)"
              style={{ width: 260 }}
              onChange={(e) => update(idx, { value: e.target.value })}
            />
            <Button danger icon={<DeleteOutlined />} onClick={() => remove(idx)} />
          </Space>
        );
      })}
      <Button type="dashed" icon={<PlusOutlined />} onClick={add}>Add Condition</Button>
    </div>
  );
}
