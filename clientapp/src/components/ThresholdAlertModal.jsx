import { useEffect, useState } from 'react';
import { createBiAlertRule, updateBiAlertRule } from '../api';

const METRIC_OPTIONS = [
  { code: 'CNY/VND', label: 'Tỷ giá CNY/VND (1688)', unit: 'VND', category: 'FX' },
  { code: 'USD/VND', label: 'Tỷ giá USD/VND', unit: 'VND', category: 'FX' },
  { code: 'USD/CNY', label: 'Tỷ giá USD/CNY', unit: 'CNY', category: 'FX' },
  { code: 'BRENT_OIL', label: 'Dầu thô Brent', unit: 'USD/thùng', category: 'Commodity' },
  { code: 'GOLD_XAU', label: 'Vàng Thế giới (XAU)', unit: 'USD/oz', category: 'Commodity' },
  { code: 'FREIGHT_TEU', label: 'Cước Biển Container FEU', unit: 'USD/FEU', category: 'Freight' },
  { code: 'VN_SERVICES_GROWTH', label: 'Tăng trưởng Dịch vụ VN', unit: '% YoY', category: 'Macro' },
  { code: 'BTC', label: 'Bitcoin (Thanh khoản)', unit: 'USD', category: 'FX' }
];

/**
 * Modal cấu hình Quy tắc Cảnh báo Ngưỡng Vĩ mô (ThresholdAlertModal).
 */
export default function ThresholdAlertModal({
  isOpen,
  initialRule = null,
  onClose,
  onSaved
}) {
  const [form, setForm] = useState({
    id: null,
    ruleCode: '',
    ruleName: '',
    assetOrMetricCode: 'CNY/VND',
    category: 'FX',
    comparator: 'GT',
    thresholdValue: 3550,
    unit: 'VND',
    severity: 'Warning',
    isEnabled: true,
    notes: ''
  });
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!isOpen) return;
    setError('');
    if (initialRule) {
      setForm({
        id: initialRule.id ?? null,
        ruleCode: initialRule.ruleCode || '',
        ruleName: initialRule.ruleName || '',
        assetOrMetricCode: initialRule.assetOrMetricCode || 'CNY/VND',
        category: initialRule.category || 'FX',
        comparator: initialRule.comparator || 'GT',
        thresholdValue: Number(initialRule.thresholdValue ?? 3550),
        unit: initialRule.unit || 'VND',
        severity: initialRule.severity || 'Warning',
        isEnabled: initialRule.isEnabled !== false,
        notes: initialRule.notes || ''
      });
    } else {
      setForm({
        id: null,
        ruleCode: '',
        ruleName: '',
        assetOrMetricCode: 'CNY/VND',
        category: 'FX',
        comparator: 'GT',
        thresholdValue: 3550,
        unit: 'VND',
        severity: 'Warning',
        isEnabled: true,
        notes: ''
      });
    }
  }, [isOpen, initialRule]);

  if (!isOpen) return null;

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!form.ruleName.trim()) {
      setError('Vui lòng nhập tên quy tắc cảnh báo.');
      return;
    }
    setBusy(true);
    setError('');
    try {
      const payload = {
        ruleCode: form.ruleCode,
        ruleName: form.ruleName.trim(),
        assetOrMetricCode: form.assetOrMetricCode,
        category: form.category,
        comparator: form.comparator,
        thresholdValue: Number(form.thresholdValue),
        unit: form.unit,
        severity: form.severity,
        isEnabled: form.isEnabled,
        notes: form.notes
      };
      const saved = form.id
        ? await updateBiAlertRule(form.id, payload)
        : await createBiAlertRule(payload);
      onSaved?.(saved);
      onClose?.();
    } catch (err) {
      setError(err?.message || 'Không thể lưu quy tắc cảnh báo ngưỡng.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div
      data-testid="threshold-alert-modal"
      role="dialog"
      aria-modal="true"
      aria-label="Cấu hình Quy tắc Cảnh báo Ngưỡng"
      style={{
        position: 'fixed',
        inset: 0,
        zIndex: 1450,
        background: 'rgba(2, 6, 23, 0.78)',
        backdropFilter: 'blur(6px)',
        display: 'grid',
        placeItems: 'center',
        padding: 12
      }}
      onClick={() => onClose?.()}
    >
      <div
        className="card-box"
        style={{
          width: 'min(520px, calc(100vw - 24px))',
          maxHeight: '90dvh',
          overflowY: 'auto',
          background: '#0b1426',
          border: '1px solid rgba(56,189,248,0.45)',
          padding: 18
        }}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="card-title" style={{ marginBottom: 12 }}>
          <span style={{ fontSize: 14, fontWeight: 800 }}>
            {form.id ? '✏️ Cập nhật Quy tắc Cảnh báo Ngưỡng' : '🚨 Tạo Quy tắc Cảnh báo Ngưỡng BI'}
          </span>
          <button type="button" className="crumb-btn" onClick={() => onClose?.()}>✕</button>
        </div>

        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
            Tên quy tắc cảnh báo *
            <input
              required
              className="atlas-input"
              style={{ fontSize: 14, padding: '8px 10px' }}
              placeholder="Ví dụ: Cảnh báo USD/VND vượt 25,600 VND"
              value={form.ruleName}
              onChange={(e) => setForm({ ...form, ruleName: e.target.value })}
            />
          </label>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))', gap: 8 }}>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Chỉ báo theo dõi
              <select
                className="atlas-select"
                style={{ fontSize: 14, padding: '7px 8px' }}
                value={form.assetOrMetricCode}
                onChange={(e) => {
                  const found = METRIC_OPTIONS.find((m) => m.code === e.target.value);
                  setForm({
                    ...form,
                    assetOrMetricCode: e.target.value,
                    unit: found?.unit || form.unit,
                    category: found?.category || form.category
                  });
                }}
              >
                {METRIC_OPTIONS.map((m) => (
                  <option key={m.code} value={m.code}>{m.code} — {m.label}</option>
                ))}
              </select>
            </label>

            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Điều kiện so sánh
              <select
                className="atlas-select"
                style={{ fontSize: 14, padding: '7px 8px' }}
                value={form.comparator}
                onChange={(e) => setForm({ ...form, comparator: e.target.value })}
              >
                <option value="GT">Lớn hơn (&gt;)</option>
                <option value="GTE">Lớn hơn/bằng (&gt;=)</option>
                <option value="LT">Nhỏ hơn (&lt;)</option>
                <option value="LTE">Nhỏ hơn/bằng (&lt;=)</option>
              </select>
            </label>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))', gap: 8 }}>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Giá trị ngưỡng ({form.unit})
              <input
                type="number"
                step="any"
                required
                className="atlas-input"
                style={{ fontSize: 14, padding: '7px 10px' }}
                value={form.thresholdValue}
                onChange={(e) => setForm({ ...form, thresholdValue: Number(e.target.value) })}
              />
            </label>

            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Mức độ nghiêm trọng
              <select
                className="atlas-select"
                style={{ fontSize: 14, padding: '7px 8px' }}
                value={form.severity}
                onChange={(e) => setForm({ ...form, severity: e.target.value })}
              >
                <option value="Info">Thông tin (Info)</option>
                <option value="Warning">Cảnh báo (Warning)</option>
                <option value="Critical">Khẩn cấp (Critical)</option>
              </select>
            </label>
          </div>

          <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
            Ghi chú điều hành
            <input
              className="atlas-input"
              style={{ fontSize: 13.5, padding: '7px 10px' }}
              placeholder="Hành động khuyến nghị khi vượt ngưỡng..."
              value={form.notes}
              onChange={(e) => setForm({ ...form, notes: e.target.value })}
            />
          </label>

          <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 12.5, color: '#e2e8f0', cursor: 'pointer' }}>
            <input
              type="checkbox"
              checked={form.isEnabled}
              onChange={(e) => setForm({ ...form, isEnabled: e.target.checked })}
            />
            Kích hoạt theo dõi tự động ngay khi lưu
          </label>

          {error && (
            <div style={{ fontSize: 12, color: '#fda4af', padding: '6px 10px', borderRadius: 8, background: 'rgba(244,63,94,0.12)' }}>
              {error}
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 4 }}>
            <button type="button" className="crumb-btn" onClick={() => onClose?.()}>Hủy bỏ</button>
            <button type="submit" className="pill-btn primary" disabled={busy}>
              {busy ? 'Đang lưu...' : '💾 Lưu Quy tắc'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
