import { useEffect, useState } from 'react';
import {
  createBiPulse,
  deleteBiPulse,
  downloadMacroTableExport,
  evaluateBiAlertRules,
  fetchBiAlertRules,
  fetchBiPulses,
  sendTestBiPulse,
  updateBiPulse
} from '../api';
import { useVinaPageExport } from '../vinacore-ui';
import AlertHistoryLog from './AlertHistoryLog';
import ScheduledDigestDrawer from './ScheduledDigestDrawer';
import ThresholdAlertModal from './ThresholdAlertModal';

const FREQUENCY_OPTIONS = [
  { id: 'HOURLY', label: 'Mỗi giờ (0 * * * *)' },
  { id: 'DAILY_0800', label: 'Hàng ngày · 08:00 (+07)' },
  { id: 'WEEKLY_MON_0800', label: 'Hàng tuần · Thứ Hai 08:00' },
  { id: 'MONTHLY_01', label: 'Hàng tháng · Ngày 01 08:00' }
];

const CHANNEL_OPTIONS = ['InApp', 'Email', 'Telegram', 'Webhook'];

/**
 * Trang Quản lý Bản tin Pulse Định kỳ & Quy tắc Cảnh báo Ngưỡng BI (PulseSubscriptionsPage).
 */
export default function PulseSubscriptionsPage({ selectedGeoCode = 'VN' }) {
  const [overview, setOverview] = useState({ subscriptions: [], recentDigests: [], liveDigest: null });
  const [alertRulesResp, setAlertRulesResp] = useState({ items: [], totalCount: 0 });
  const [editingPulse, setEditingPulse] = useState(null);
  const [thresholdModalOpen, setThresholdModalOpen] = useState(false);
  const [editingAlertRule, setEditingAlertRule] = useState(null);
  const [digestDrawerOpen, setDigestDrawerOpen] = useState(false);
  const [highlightedDigest, setHighlightedDigest] = useState(null);
  const [refreshSignal, setRefreshSignal] = useState(0);
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState('');
  const [error, setError] = useState('');

  const loadAll = async () => {
    setBusy(true);
    setError('');
    try {
      const [pulsesData, rulesData] = await Promise.all([
        fetchBiPulses(),
        fetchBiAlertRules({ page: 1, pageSize: 15 })
      ]);
      if (pulsesData) setOverview(pulsesData);
      if (rulesData) setAlertRulesResp(rulesData);
    } catch (err) {
      setError(err?.message || 'Không thể tải dữ liệu BI Pulse & Cảnh báo.');
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => {
    loadAll();
  }, []);

  const subs = overview.subscriptions || [];
  const digests = overview.recentDigests || [];
  const liveDigest = overview.liveDigest || null;
  const rules = alertRulesResp.items || [];

  useVinaPageExport({
    title: 'BI Pulse Định kỳ & Quy tắc Cảnh báo Ngưỡng',
    onExportExcel: () => downloadMacroTableExport('xlsx', {
      title: 'Danh sách Đăng ký BI Pulse & Cảnh báo Ngưỡng',
      subtitle: `${subs.length} lịch gửi Pulse · ${rules.length} quy tắc ngưỡng · ${digests.length} bản tin đã phát`,
      fileName: 'macroflow-bi-pulse-subscriptions.xlsx',
      columns: ['Mã Pulse', 'Tên bản tin', 'Kênh', 'Người nhận', 'Tần suất', 'Phạm vi', 'Trạng thái'],
      rows: subs.map((s) => [
        s.code,
        s.name,
        s.channel,
        s.recipient,
        `${s.frequency} (${s.cronExpression})`,
        s.geoScope,
        s.isEnabled ? 'Đang bật' : 'Tạm tắt'
      ])
    }),
    onExportPdf: () => downloadMacroTableExport('pdf', {
      title: 'Báo cáo Điều hành BI Pulse & Cảnh báo Ngưỡng',
      subtitle: `${subs.length} đăng ký · ${liveDigest?.unacknowledgedAlerts ?? 0} cảnh báo đang mở`,
      fileName: 'macroflow-bi-pulse-subscriptions.pdf',
      columns: ['Mã', 'Tên bản tin', 'Kênh', 'Tần suất', 'Trạng thái'],
      rows: subs.map((s) => [s.code, s.name, s.channel, s.frequency, s.isEnabled ? 'Bật' : 'Tắt'])
    })
  }, [subs, rules, digests.length, liveDigest]);

  const handleSavePulse = async (e) => {
    e.preventDefault();
    if (!editingPulse) return;
    setBusy(true);
    setError('');
    try {
      if (editingPulse.id) {
        await updateBiPulse(editingPulse.id, editingPulse);
        setMsg(`Đã cập nhật lịch Pulse "${editingPulse.name}".`);
      } else {
        await createBiPulse(editingPulse);
        setMsg(`Đã tạo mới lịch Pulse "${editingPulse.name}".`);
      }
      setEditingPulse(null);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lỗi lưu đăng ký BI Pulse.');
    } finally {
      setBusy(false);
    }
  };

  const handleSendTest = async (sub) => {
    setBusy(true);
    setError('');
    try {
      const res = await sendTestBiPulse(sub.id);
      setMsg(res?.message || `Đã gửi kiểm thử "${sub.name}".`);
      setHighlightedDigest(res?.digest || null);
      setDigestDrawerOpen(true);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lỗi khi gửi kiểm thử BI Pulse.');
    } finally {
      setBusy(false);
    }
  };

  const handleEvaluateWorker = async () => {
    setBusy(true);
    setError('');
    try {
      const run = await evaluateBiAlertRules();
      setMsg(
        `Worker đã đánh giá ${run?.evaluatedRulesCount ?? 0} quy tắc · ${run?.triggeredAlertsCount ?? 0} cảnh báo kích hoạt · ${run?.dispatchedDigestsCount ?? 0} bản tin Pulse.`
      );
      setRefreshSignal((x) => x + 1);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lỗi chạy đánh giá Worker.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div data-testid="pulse-subscriptions-page" className="mf-fp-stack">
      <div className="mf-fp-kpi-grid-4">
        <div className="card-box">
          <div className="kpi-mini-lbl">Lịch Pulse đang chạy</div>
          <div className="kpi-mini-val" style={{ fontSize: 22, color: '#38bdf8' }}>
            {subs.filter((s) => s.isEnabled).length} / {subs.length}
          </div>
        </div>
        <div className="card-box">
          <div className="kpi-mini-lbl">Quy tắc Ngưỡng BI</div>
          <div className="kpi-mini-val" style={{ fontSize: 22, color: '#4ade80' }}>
            {alertRulesResp.totalCount || rules.length}
          </div>
        </div>
        <div className="card-box">
          <div className="kpi-mini-lbl">Cảnh báo chưa xử lý</div>
          <div className="kpi-mini-val" style={{ fontSize: 22, color: '#fda4af' }}>
            {liveDigest?.unacknowledgedAlerts ?? 0}
          </div>
        </div>
        <div className="card-box">
          <div className="kpi-mini-lbl">Bản tin Digest đã phát</div>
          <div className="kpi-mini-val" style={{ fontSize: 22, color: '#fbbf24' }}>
            {digests.length}
          </div>
        </div>
      </div>

      <div className="card-box" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
        <div>
          <strong style={{ fontSize: 14, color: '#f8fafc' }}>
            Trung tâm Phát Bản tin BI Định kỳ &amp; Cảnh báo Ngưỡng Tự động
          </strong>
          <div style={{ fontSize: 12, color: '#94a3b8', marginTop: 2 }}>
            {liveDigest?.digestHeadline || 'Đồng bộ telemetry vĩ mô & lịch trình phát báo cáo tự động.'}
          </div>
        </div>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <button
            type="button"
            data-testid="bi-add-pulse-btn"
            className="pill-btn"
            style={{ color: '#4ade80', borderColor: 'rgba(74,222,128,0.45)' }}
            onClick={() =>
              setEditingPulse({
                code: '',
                name: '',
                channel: 'Email',
                recipient: 'ops@macroflowatlas.vn',
                frequency: 'DAILY_0800',
                geoScope: selectedGeoCode || 'VN',
                includedMetricsCsv: 'USD/VND,CNY/VND,BRENT_OIL,FREIGHT_TEU',
                isEnabled: true
              })
            }
          >
            + Đăng ký Pulse
          </button>
          <button
            type="button"
            data-testid="bi-add-threshold-rule-btn"
            className="pill-btn"
            onClick={() => {
              setEditingAlertRule(null);
              setThresholdModalOpen(true);
            }}
          >
            + Quy tắc Ngưỡng
          </button>
          <button
            type="button"
            data-testid="bi-evaluate-worker-btn"
            className="pill-btn primary"
            disabled={busy}
            onClick={handleEvaluateWorker}
          >
            {busy ? 'Đang chạy...' : '⚡ Chạy Worker Đánh giá'}
          </button>
          <button
            type="button"
            data-testid="bi-open-digest-drawer-btn"
            className="pill-btn"
            onClick={() => setDigestDrawerOpen(true)}
          >
            📬 Ngăn Bản tin ({digests.length})
          </button>
        </div>
      </div>

      {msg && (
        <div style={{ fontSize: 12.5, color: '#6ee7b7', padding: '8px 12px', borderRadius: 10, background: 'rgba(16,185,129,0.12)', border: '1px solid rgba(16,185,129,0.35)' }}>
          {msg}
        </div>
      )}
      {error && (
        <div style={{ fontSize: 12.5, color: '#fda4af', padding: '8px 12px', borderRadius: 10, background: 'rgba(244,63,94,0.12)', border: '1px solid rgba(244,63,94,0.35)' }}>
          {error}
        </div>
      )}

      {editingPulse && (
        <form onSubmit={handleSavePulse} className="card-box" style={{ borderColor: 'rgba(56,189,248,0.5)' }}>
          <div className="card-title">
            <span>{editingPulse.id ? '✏️ Sửa Lịch Pulse' : '➕ Tạo Đăng ký Bản tin Pulse Mới'}</span>
            <button type="button" className="crumb-btn" onClick={() => setEditingPulse(null)}>✕</button>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))', gap: 10 }}>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Tên bản tin Pulse *
              <input
                required
                className="atlas-input"
                style={{ fontSize: 14, padding: '7px 10px' }}
                placeholder="VD: Cảnh báo Tỷ giá & Cước sáng"
                value={editingPulse.name}
                onChange={(e) => setEditingPulse({ ...editingPulse, name: e.target.value })}
              />
            </label>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Kênh phát
              <select
                className="atlas-select"
                style={{ fontSize: 14, padding: '7px 8px' }}
                value={editingPulse.channel}
                onChange={(e) => setEditingPulse({ ...editingPulse, channel: e.target.value })}
              >
                {CHANNEL_OPTIONS.map((ch) => (
                  <option key={ch} value={ch}>{ch}</option>
                ))}
              </select>
            </label>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Người nhận / Webhook *
              <input
                required
                className="atlas-input"
                style={{ fontSize: 14, padding: '7px 10px' }}
                value={editingPulse.recipient}
                onChange={(e) => setEditingPulse({ ...editingPulse, recipient: e.target.value })}
              />
            </label>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Tần suất gửi (Pulse Schedule)
              <select
                className="atlas-select"
                style={{ fontSize: 14, padding: '7px 8px' }}
                value={editingPulse.frequency}
                onChange={(e) => setEditingPulse({ ...editingPulse, frequency: e.target.value })}
              >
                {FREQUENCY_OPTIONS.map((f) => (
                  <option key={f.id} value={f.id}>{f.label}</option>
                ))}
              </select>
            </label>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Phạm vi địa bàn
              <input
                className="atlas-input"
                style={{ fontSize: 14, padding: '7px 10px' }}
                value={editingPulse.geoScope}
                onChange={(e) => setEditingPulse({ ...editingPulse, geoScope: e.target.value.toUpperCase() })}
              />
            </label>
            <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
              Chỉ báo đính kèm
              <input
                className="atlas-input"
                style={{ fontSize: 14, padding: '7px 10px' }}
                value={editingPulse.includedMetricsCsv}
                onChange={(e) => setEditingPulse({ ...editingPulse, includedMetricsCsv: e.target.value })}
              />
            </label>
          </div>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: 10, flexWrap: 'wrap', gap: 8 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 12, color: '#e2e8f0' }}>
              <input
                type="checkbox"
                checked={editingPulse.isEnabled}
                onChange={(e) => setEditingPulse({ ...editingPulse, isEnabled: e.target.checked })}
              />
              Kích hoạt lịch gửi tự động
            </label>
            <div style={{ display: 'flex', gap: 8 }}>
              <button type="button" className="crumb-btn" onClick={() => setEditingPulse(null)}>Hủy</button>
              <button type="submit" className="pill-btn primary" disabled={busy}>💾 Lưu Lịch Pulse</button>
            </div>
          </div>
        </form>
      )}

      <div className="mf-fp-grid-2-wide">
        <div className="card-box">
          <div className="card-title">
            <span>📅 Danh sách Đăng ký Pulse Định kỳ ({subs.length})</span>
          </div>
          <div className="table-wrap">
            <table className="data-table mf-fp-table" data-testid="bi-pulses-table">
              <thead>
                <tr>
                  <th>Bản tin / Mã</th>
                  <th>Kênh &amp; Người nhận</th>
                  <th>Lịch Cron</th>
                  <th>Lần tới</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {subs.map((s) => (
                  <tr key={s.id}>
                    <td>
                      <div style={{ fontWeight: 700, color: '#f8fafc' }}>{s.name}</div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8' }}>{s.code} · {s.geoScope}</div>
                    </td>
                    <td>
                      <span className="badge-tag" style={{ color: '#38bdf8', marginRight: 5 }}>{s.channel}</span>
                      <span style={{ fontSize: 11.5, color: '#cbd5e1' }}>{s.recipient}</span>
                    </td>
                    <td style={{ fontSize: 11.5, color: '#fbbf24' }}>
                      {s.frequency}
                      <div style={{ fontSize: 10, color: '#94a3b8' }}>{s.cronExpression}</div>
                    </td>
                    <td style={{ fontSize: 11, color: '#cbd5e1', whiteSpace: 'nowrap' }}>
                      {s.nextRunAtUtc ? new Date(s.nextRunAtUtc).toLocaleString('vi-VN') : '—'}
                    </td>
                    <td style={{ whiteSpace: 'nowrap' }}>
                      <button
                        type="button"
                        data-testid={`pulse-send-test-${s.id}`}
                        className="pill-btn primary"
                        style={{ fontSize: 10.5, padding: '3px 8px', marginRight: 4 }}
                        disabled={busy}
                        onClick={() => handleSendTest(s)}
                      >
                        ▶ Gửi thử
                      </button>
                      <button
                        type="button"
                        className="crumb-btn"
                        style={{ fontSize: 10.5, marginRight: 4 }}
                        onClick={() => setEditingPulse(s)}
                      >
                        Sửa
                      </button>
                      <button
                        type="button"
                        className="crumb-btn"
                        style={{ fontSize: 10.5, color: '#fda4af' }}
                        onClick={async () => {
                          try {
                            await deleteBiPulse(s.id);
                            setMsg(`Đã xóa lịch Pulse "${s.name}".`);
                            await loadAll();
                          } catch (err) {
                            setError(err?.message || 'Lỗi xóa Pulse.');
                          }
                        }}
                      >
                        Xóa
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        <div className="card-box">
          <div className="card-title">
            <span>🎯 Quy tắc Cảnh báo Ngưỡng BI ({rules.length})</span>
            <button
              type="button"
              className="crumb-btn"
              onClick={() => {
                setEditingAlertRule(null);
                setThresholdModalOpen(true);
              }}
            >
              + Thêm quy tắc
            </button>
          </div>
          <div className="table-wrap">
            <table className="data-table mf-fp-table">
              <thead>
                <tr>
                  <th>Quy tắc</th>
                  <th>Điều kiện</th>
                  <th>Đo gần nhất</th>
                  <th>Mức độ</th>
                  <th>Sửa</th>
                </tr>
              </thead>
              <tbody>
                {rules.map((r) => (
                  <tr key={r.id}>
                    <td>
                      <div style={{ fontWeight: 700, color: '#f8fafc' }}>{r.ruleName}</div>
                      <div style={{ fontSize: 10, color: '#94a3b8' }}>{r.ruleCode}</div>
                    </td>
                    <td style={{ whiteSpace: 'nowrap', color: '#cbd5e1' }}>
                      {r.assetOrMetricCode} {r.comparator} <strong>{r.thresholdValue} {r.unit}</strong>
                    </td>
                    <td style={{ color: '#38bdf8', fontWeight: 700 }}>{r.lastEvaluatedValue ?? '—'}</td>
                    <td>
                      <span className="badge-tag" style={{ color: r.severity === 'Critical' ? '#fda4af' : '#fbbf24' }}>
                        {r.severity}
                      </span>
                    </td>
                    <td>
                      <button
                        type="button"
                        className="crumb-btn"
                        style={{ fontSize: 10.5 }}
                        onClick={() => {
                          setEditingAlertRule(r);
                          setThresholdModalOpen(true);
                        }}
                      >
                        Sửa
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      <AlertHistoryLog
        refreshSignal={refreshSignal}
        onAlertsChanged={() => loadAll()}
      />

      <ThresholdAlertModal
        isOpen={thresholdModalOpen}
        initialRule={editingAlertRule}
        onClose={() => setThresholdModalOpen(false)}
        onSaved={() => {
          setMsg('Đã lưu quy tắc cảnh báo ngưỡng BI.');
          loadAll();
        }}
      />

      <ScheduledDigestDrawer
        isOpen={digestDrawerOpen}
        onClose={() => setDigestDrawerOpen(false)}
        digests={digests}
        liveDigest={liveDigest}
        highlightedDigest={highlightedDigest}
        loading={busy}
        onRefresh={loadAll}
      />
    </div>
  );
}
