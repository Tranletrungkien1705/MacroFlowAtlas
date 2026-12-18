import { useEffect, useState } from 'react';
import {
  acknowledgeWatchlistAlert,
  bulkAcknowledgeWatchlistAlerts,
  createCorridor,
  createWatchlistRule,
  deleteCorridor,
  deleteWatchlistRule,
  downloadMacroTableExport,
  evaluateWatchlist,
  executeWatchlistBulkAction,
  fetchBiDigests,
  fetchCorridorsPaged,
  fetchWatchlistAlerts,
  fetchWatchlistPulseDigest,
  fetchWatchlistRules,
  fetchWatchlistTelemetry,
  toggleWatchlistRule,
  updateCorridor,
  updateWatchlistRule
} from '../api';
import PaginationBar from './PaginationBar';
import { VinaFloatingBulkBar, VinaSavedViewsBar, useVinaPageExport } from '../vinacore-ui';
import ThresholdAlertModal from './ThresholdAlertModal';
import ScheduledDigestDrawer from './ScheduledDigestDrawer';
import AlertHistoryLog from './AlertHistoryLog';
import SaveViewPopover from './SaveViewPopover';
import ShareSnapshotModal from './ShareSnapshotModal';
import DrilldownDrawer from './DrilldownDrawer';
import CrossFilterBreadcrumb from './CrossFilterBreadcrumb';

const METRIC_OPTIONS = [
  { code: 'CNY/VND', unit: 'VND', category: 'FX' },
  { code: 'USD/VND', unit: 'VND', category: 'FX' },
  { code: 'USD/CNY', unit: 'CNY', category: 'FX' },
  { code: 'BRENT_OIL', unit: 'USD/thùng', category: 'Commodity' },
  { code: 'GOLD_XAU', unit: 'USD/oz', category: 'Commodity' },
  { code: 'FREIGHT_TEU', unit: 'USD/FEU', category: 'Freight' },
  { code: 'VN_SERVICES_GROWTH', unit: '% YoY', category: 'Macro' },
  { code: 'BTC', unit: 'USD', category: 'FX' }
];

/**
 * Thanh hành động hàng loạt nội tuyến (BulkActionBar) đồng bộ cùng VinaFloatingBulkBar.
 */
export function BulkActionBar({
  selectedIds = [],
  totalCount = 0,
  unitLabel = 'dòng',
  onToggleSelectAll,
  onBulkUpdate,
  onClearSelection,
  allowEnableDisable = true,
  allowSeverity = false,
  allowAck = false,
  allowDelete = true,
  busy = false
}) {
  const [bulkSeverity, setBulkSeverity] = useState('Critical');
  const allSelected = totalCount > 0 && selectedIds.length >= totalCount;

  return (
    <div
      data-testid="bulk-action-bar"
      style={{
        display: 'flex',
        flexWrap: 'wrap',
        alignItems: 'center',
        gap: 6,
        padding: '6px 8px',
        borderRadius: 8,
        background: 'rgba(15, 23, 42, 0.78)',
        border: '1px solid rgba(56, 189, 248, 0.25)',
        marginBottom: 8,
        fontSize: 11
      }}
    >
      <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, cursor: 'pointer', color: '#e2e8f0', fontWeight: 600 }}>
        <input
          type="checkbox"
          data-testid="bulk-select-all-checkbox"
          checked={allSelected}
          onChange={() => onToggleSelectAll?.()}
        />
        <span>{allSelected ? 'Bỏ chọn trang' : `Chọn tất cả (${totalCount})`}</span>
      </label>

      {selectedIds.length > 0 && (
        <>
          <span className="badge-tag" style={{ color: '#38bdf8' }}>
            Đã chọn {selectedIds.length} {unitLabel}
          </span>

          {allowEnableDisable && (
            <>
              <button
                type="button"
                data-testid="bulk-enable-btn"
                className="crumb-btn"
                style={{ fontSize: 10.5, color: '#4ade80' }}
                disabled={busy}
                onClick={() => onBulkUpdate?.({ action: 'Enable', ids: selectedIds })}
              >
                Bật ({selectedIds.length})
              </button>
              <button
                type="button"
                data-testid="bulk-disable-btn"
                className="crumb-btn"
                style={{ fontSize: 10.5 }}
                disabled={busy}
                onClick={() => onBulkUpdate?.({ action: 'Disable', ids: selectedIds })}
              >
                Tắt ({selectedIds.length})
              </button>
            </>
          )}

          {allowSeverity && (
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
              <select
                className="atlas-select"
                style={{ fontSize: 10.5, padding: '2px 5px', width: 'auto' }}
                value={bulkSeverity}
                onChange={(e) => setBulkSeverity(e.target.value)}
              >
                <option value="Info">Info</option>
                <option value="Warning">Warning</option>
                <option value="Critical">Critical</option>
              </select>
              <button
                type="button"
                data-testid="bulk-severity-btn"
                className="crumb-btn"
                style={{ fontSize: 10.5, color: '#fbbf24' }}
                disabled={busy}
                onClick={() => onBulkUpdate?.({ action: 'SetSeverity', ids: selectedIds, severity: bulkSeverity })}
              >
                Đổi mức độ
              </button>
            </span>
          )}

          {allowAck && (
            <button
              type="button"
              className="crumb-btn"
              style={{ fontSize: 10.5, color: '#4ade80' }}
              disabled={busy}
              onClick={() => onBulkUpdate?.({ action: 'Acknowledge', ids: selectedIds })}
            >
              Xác nhận ({selectedIds.length})
            </button>
          )}

          {allowDelete && (
            <button
              type="button"
              data-testid="bulk-delete-btn"
              className="crumb-btn"
              style={{ fontSize: 10.5, color: '#fda4af' }}
              disabled={busy}
              onClick={() => onBulkUpdate?.({ action: 'Delete', ids: selectedIds })}
            >
              Xóa ({selectedIds.length})
            </button>
          )}

          <button
            type="button"
            className="crumb-btn"
            style={{ fontSize: 10, marginLeft: 'auto' }}
            onClick={() => onClearSelection?.()}
          >
            Bỏ chọn
          </button>
        </>
      )}
    </div>
  );
}

export function WatchlistPanel() {
  const [telemetry, setTelemetry] = useState([]);
  const [rulesResp, setRulesResp] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15 });
  const [alertsResp, setAlertsResp] = useState({ items: [], totalCount: 0 });
  const [q, setQ] = useState('');
  const [category, setCategory] = useState('ALL');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState('');
  const [editingRule, setEditingRule] = useState(null);
  const [selectedIds, setSelectedIds] = useState([]);
  const [pulseDigest, setPulseDigest] = useState(null);
  const [digests, setDigests] = useState([]);
  const [digestDrawerOpen, setDigestDrawerOpen] = useState(false);
  const [thresholdModalOpen, setThresholdModalOpen] = useState(false);
  const [showHistoryLog, setShowHistoryLog] = useState(false);
  const [historySignal, setHistorySignal] = useState(0);

  const loadAll = async (pg = page, ps = pageSize) => {
    try {
      const [tel, rules, alerts, digest] = await Promise.all([
        fetchWatchlistTelemetry(),
        fetchWatchlistRules({ q, category, page: pg, pageSize: ps }),
        fetchWatchlistAlerts({ page: 1, pageSize: 15 }),
        fetchWatchlistPulseDigest().catch((err) => {
          console.warn('[WatchlistPanel] Pulse digest unavailable:', err?.message || err);
          return null;
        })
      ]);
      setTelemetry(tel || []);
      setRulesResp(rules || { items: [], totalCount: 0, page: 1, pageSize: ps });
      setAlertsResp(alerts || { items: [], totalCount: 0 });
      if (digest) setPulseDigest(digest);
    } catch (err) {
      setMsg(`Lỗi tải Watchlist: ${err.message}`);
    }
  };

  useEffect(() => {
    loadAll(1, pageSize);
    setPage(1);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [q, category, pageSize]);

  const handleEvaluate = async () => {
    setBusy(true);
    try {
      const res = await evaluateWatchlist();
      setTelemetry(res.telemetry || []);
      setMsg(`Đã quét ${res.evaluations.length} quy tắc · ${res.triggeredCount} ngưỡng kích hoạt!`);
      setHistorySignal((s) => s + 1);
      await loadAll(page, pageSize);
    } catch (err) {
      setMsg(err.message);
    } finally {
      setBusy(false);
    }
  };

  const handleSaveRule = async (e) => {
    e.preventDefault();
    if (!editingRule) return;
    setBusy(true);
    try {
      if (editingRule.id) {
        await updateWatchlistRule(editingRule.id, editingRule);
        setMsg(`Đã cập nhật quy tắc ${editingRule.ruleName}`);
      } else {
        await createWatchlistRule(editingRule);
        setMsg(`Đã thêm quy tắc ${editingRule.ruleName}`);
      }
      setEditingRule(null);
      await loadAll(1, pageSize);
    } catch (err) {
      setMsg(err.message);
    } finally {
      setBusy(false);
    }
  };

  const rulesItems = rulesResp.items || [];

  const toggleSelectAll = () => {
    if (rulesItems.length === 0) return;
    const allSelected = rulesItems.every((r) => selectedIds.includes(r.id));
    setSelectedIds(allSelected ? [] : rulesItems.map((r) => r.id));
  };

  const onBulkUpdate = async ({ action, ids, severity }) => {
    if (!Array.isArray(ids) || ids.length === 0) return;
    setBusy(true);
    try {
      const res = await executeWatchlistBulkAction({
        target: 'rules',
        action,
        ids,
        severity
      });
      setMsg(res?.message || `Đã cập nhật ${res?.succeededCount ?? 0} quy tắc.`);
      setSelectedIds([]);
      await loadAll(page, pageSize);
    } catch (err) {
      setMsg(err?.message || 'Lỗi thao tác hàng loạt.');
    } finally {
      setBusy(false);
    }
  };

  const openDigests = async () => {
    setDigestDrawerOpen(true);
    try {
      const res = await fetchBiDigests(25);
      setDigests(res?.items || []);
    } catch (err) {
      setMsg(err?.message || 'Không tải được lịch sử bản tin Pulse.');
    }
  };

  const unacked = (alertsResp.items || []).filter((a) => !a.isAcknowledged);

  useVinaPageExport({
    title: 'Watchlist Ngưỡng Tỷ giá, Hàng hóa & Cảnh báo SLA',
    onExportExcel: () => {
      const ruleRows = rulesItems.map((r) => [
        r.ruleCode || `RULE-${r.id}`,
        r.ruleName,
        r.assetOrMetricCode,
        `${r.comparator} ${r.thresholdValue} ${r.unit || ''}`.trim(),
        r.severity,
        r.isEnabled ? 'Đang bật' : 'Tạm tắt'
      ]);
      return downloadMacroTableExport('xlsx', {
        title: 'Watchlist Cảnh báo Tỷ giá, Dầu, Vàng & Cước Biển',
        subtitle: `${telemetry.length} chỉ báo telemetry · ${rulesResp.totalCount ?? ruleRows.length} quy tắc · ${unacked.length} cảnh báo chưa xử lý`,
        fileName: 'macroflow-watchlist-canh-bao.xlsx',
        columns: ['Mã quy tắc', 'Tên quy tắc', 'Chỉ báo', 'Điều kiện ngưỡng', 'Mức độ', 'Trạng thái'],
        rows: ruleRows
      });
    },
    onExportPdf: () => {
      const ruleRows = rulesItems.map((r) => [
        r.assetOrMetricCode,
        r.ruleName,
        `${r.comparator} ${r.thresholdValue} ${r.unit || ''}`.trim(),
        r.severity,
        r.isEnabled ? 'Bật' : 'Tắt'
      ]);
      return downloadMacroTableExport('pdf', {
        title: 'Watchlist Ngưỡng Tỷ giá, Hàng hóa & Cước Biển',
        subtitle: `${rulesResp.totalCount ?? ruleRows.length} quy tắc · ${unacked.length} cảnh báo chưa xác nhận`,
        fileName: 'macroflow-watchlist-canh-bao.pdf',
        columns: ['Chỉ báo', 'Tên quy tắc', 'Ngưỡng', 'Mức độ', 'Trạng thái'],
        rows: ruleRows
      });
    }
  }, [rulesResp, telemetry, unacked.length, q, category]);

  return (
    <div data-testid="watchlist-panel" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div className="card-box">
        <div className="card-title">
          <span>🔔 Telemetry Tỷ giá, Dầu, Vàng &amp; Cước Biển</span>
          <div style={{ display: 'flex', gap: 5, flexWrap: 'wrap' }}>
            <button
              type="button"
              className="crumb-btn"
              style={{ fontSize: 10 }}
              onClick={openDigests}
            >
              📬 Bản tin Digest
            </button>
            <button
              type="button"
              className="crumb-btn"
              style={{ fontSize: 10 }}
              onClick={() => setShowHistoryLog((v) => !v)}
            >
              📜 {showHistoryLog ? 'Ẩn lịch sử' : 'Lịch sử'}
            </button>
            <button
              type="button"
              data-testid="watchlist-evaluate-btn"
              className="pill-btn primary"
              style={{ fontSize: 10.5, padding: '4px 9px' }}
              disabled={busy}
              onClick={handleEvaluate}
            >
              {busy ? 'Đang quét...' : '⚡ Đánh giá Ngưỡng'}
            </button>
          </div>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
          {telemetry.map((t) => (
            <div key={t.code} className="mini-stat-box" style={{ padding: '6px 8px' }}>
              <div style={{ fontSize: 9.5, color: '#94a3b8' }}>{t.label}</div>
              <div style={{ fontSize: 12.5, fontWeight: 800, color: '#38bdf8' }}>
                {Number(t.currentValue).toLocaleString('en-US', { maximumFractionDigits: 2 })} {t.unit}
              </div>
            </div>
          ))}
        </div>
        {msg && <div style={{ fontSize: 10.5, color: '#6ee7b7', marginTop: 6 }}>{msg}</div>}
        {pulseDigest?.digestHeadline && (
          <div style={{ fontSize: 10, color: '#93c5fd', marginTop: 6, paddingTop: 6, borderTop: '1px solid rgba(148,163,184,0.16)' }}>
            {pulseDigest.digestHeadline}
          </div>
        )}
      </div>

      {showHistoryLog && (
        <AlertHistoryLog
          compact
          refreshSignal={historySignal}
          onAlertsChanged={() => loadAll(page, pageSize)}
        />
      )}

      {unacked.length > 0 && (
        <div className="card-box" style={{ borderColor: 'rgba(244,63,94,0.5)' }}>
          <div className="card-title">
            <span style={{ color: '#fda4af' }}>🚨 Cảnh báo Kích hoạt ({unacked.length})</span>
            <button
              type="button"
              className="crumb-btn"
              style={{ fontSize: 9.5 }}
              disabled={busy}
              onClick={async () => {
                setBusy(true);
                try {
                  const res = await bulkAcknowledgeWatchlistAlerts(unacked.map((a) => a.id));
                  setMsg(`Đã xác nhận hàng loạt ${res.updatedCount} cảnh báo!`);
                  setHistorySignal((s) => s + 1);
                  await loadAll(page, pageSize);
                } catch (err) {
                  setMsg(err.message);
                } finally {
                  setBusy(false);
                }
              }}
            >
              Xác nhận tất cả
            </button>
          </div>
          {unacked.slice(0, 5).map((al) => (
            <div
              key={al.id}
              style={{
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                gap: 6,
                padding: '5px 7px',
                borderRadius: 6,
                background: 'rgba(244,63,94,0.1)',
                marginBottom: 4,
                fontSize: 10.5
              }}
            >
              <span style={{ color: '#fecdd3' }}>{al.message}</span>
              <button
                type="button"
                className="crumb-btn"
                style={{ fontSize: 9.5, flexShrink: 0 }}
                onClick={async () => {
                  try {
                    await acknowledgeWatchlistAlert(al.id);
                    setHistorySignal((s) => s + 1);
                    await loadAll(page, pageSize);
                  } catch (err) {
                    setMsg(err?.message || 'Lỗi xác nhận cảnh báo.');
                  }
                }}
              >
                Xác nhận ✓
              </button>
            </div>
          ))}
        </div>
      )}

      <div className="card-box">
        <div className="card-title">
          <span>Quy tắc Watchlist ({rulesResp.totalCount})</span>
          <div style={{ display: 'flex', gap: 5 }}>
            <button
              type="button"
              className="crumb-btn"
              style={{ fontSize: 10 }}
              onClick={() => setThresholdModalOpen(true)}
            >
              ⚙️ Modal Ngưỡng
            </button>
            <button
              type="button"
              data-testid="watchlist-add-btn"
              className="pill-btn"
              style={{ fontSize: 10, padding: '3px 8px', color: '#4ade80', borderColor: 'rgba(74,222,128,0.45)' }}
              onClick={() =>
                setEditingRule({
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
                })
              }
            >
              + Thêm Quy tắc
            </button>
          </div>
        </div>

        <VinaSavedViewsBar
          appCode="macroflowatlas"
          screenKey="watchlist-rules"
          apiBaseUrl="/api/v1/saved-views"
          currentFilters={{ q, category }}
          defaultViews={[
            { id: 'fx-guards', name: 'Ngưỡng Tỷ giá FX', isPinned: true, filters: { category: 'FX' } },
            { id: 'commodity-oil', name: 'Hàng hóa & Vàng', isPinned: true, filters: { category: 'Commodity' } },
            { id: 'freight-sea', name: 'Cước Vận tải Biển', isPinned: false, filters: { category: 'Freight' } },
          ]}
          onApplyView={(f) => {
            setQ(f.q || '');
            setCategory(f.category || 'ALL');
          }}
          onResetFilters={() => {
            setQ('');
            setCategory('ALL');
          }}
        />

        <div style={{ display: 'grid', gridTemplateColumns: '1fr 110px', gap: 6, marginBottom: 6 }}>
          <input
            className="atlas-input"
            style={{ fontSize: 11, padding: '4px 7px' }}
            placeholder="Tìm mã CNY/VND, USD, Oil..."
            value={q}
            onChange={(e) => setQ(e.target.value)}
          />
          <select className="atlas-select" style={{ fontSize: 11, padding: '4px 6px' }} value={category} onChange={(e) => setCategory(e.target.value)}>
            <option value="ALL">Tất cả</option>
            <option value="FX">Tỷ giá FX</option>
            <option value="Commodity">Hàng hóa</option>
            <option value="Freight">Cước Biển</option>
            <option value="Macro">Vĩ mô</option>
          </select>
        </div>

        <BulkActionBar
          selectedIds={selectedIds}
          totalCount={rulesItems.length}
          unitLabel="quy tắc"
          onToggleSelectAll={toggleSelectAll}
          onBulkUpdate={onBulkUpdate}
          onClearSelection={() => setSelectedIds([])}
          allowEnableDisable
          allowSeverity
          allowDelete
          busy={busy}
        />

        {editingRule && (
          <form
            onSubmit={handleSaveRule}
            style={{
              padding: 8,
              borderRadius: 8,
              background: 'rgba(15,23,42,0.9)',
              border: '1px solid rgba(56,189,248,0.4)',
              marginBottom: 8,
              display: 'flex',
              flexDirection: 'column',
              gap: 6
            }}
          >
            <input
              required
              className="atlas-input"
              style={{ fontSize: 11, padding: '5px 7px' }}
              placeholder="Tên quy tắc cảnh báo..."
              value={editingRule.ruleName}
              onChange={(e) => setEditingRule({ ...editingRule, ruleName: e.target.value })}
            />
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 70px 1fr', gap: 5 }}>
              <select
                className="atlas-select"
                style={{ fontSize: 10.5, padding: 4 }}
                value={editingRule.assetOrMetricCode}
                onChange={(e) => {
                  const found = METRIC_OPTIONS.find((m) => m.code === e.target.value);
                  setEditingRule({
                    ...editingRule,
                    assetOrMetricCode: e.target.value,
                    unit: found?.unit || editingRule.unit,
                    category: found?.category || editingRule.category
                  });
                }}
              >
                {METRIC_OPTIONS.map((m) => (
                  <option key={m.code} value={m.code}>{m.code}</option>
                ))}
              </select>
              <select
                className="atlas-select"
                style={{ fontSize: 10.5, padding: 4 }}
                value={editingRule.comparator}
                onChange={(e) => setEditingRule({ ...editingRule, comparator: e.target.value })}
              >
                <option value="GT">&gt;</option>
                <option value="GTE">&gt;=</option>
                <option value="LT">&lt;</option>
                <option value="LTE">&lt;=</option>
              </select>
              <input
                type="number"
                step="any"
                required
                className="atlas-input"
                style={{ fontSize: 10.5, padding: 4 }}
                value={editingRule.thresholdValue}
                onChange={(e) => setEditingRule({ ...editingRule, thresholdValue: Number(e.target.value) })}
              />
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 6 }}>
              <button type="button" className="crumb-btn" onClick={() => setEditingRule(null)}>Hủy</button>
              <button type="submit" className="pill-btn primary" style={{ fontSize: 10.5, padding: '4px 10px' }}>Lưu quy tắc</button>
            </div>
          </form>
        )}

        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          {rulesItems.map((r) => (
            <div
              key={r.id}
              data-testid={`watch-rule-${r.ruleCode}`}
              style={{
                padding: '7px 8px',
                borderRadius: 8,
                background: 'rgba(6,11,20,0.68)',
                border: `1px solid ${r.isEnabled ? 'rgba(56,189,248,0.28)' : 'rgba(148,163,184,0.14)'}`,
                fontSize: 10.5
              }}
            >
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
                  <input
                    type="checkbox"
                    checked={selectedIds.includes(r.id)}
                    onChange={(e) => {
                      const checked = e.target.checked;
                      setSelectedIds((prev) =>
                        checked ? Array.from(new Set([...prev, r.id])) : prev.filter((x) => x !== r.id)
                      );
                    }}
                  />
                  <strong style={{ color: '#f8fafc' }}>{r.ruleName}</strong>
                </label>
                <span className="badge-tag" style={{ color: r.severity === 'Critical' ? '#fda4af' : '#fbbf24' }}>
                  {r.severity}
                </span>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: 4, color: '#cbd5e1' }}>
                <span>{r.assetOrMetricCode} {r.comparator} <strong>{r.thresholdValue} {r.unit}</strong></span>
                <span>Đo: {r.lastEvaluatedValue ?? '—'}</span>
              </div>
              <div style={{ display: 'flex', gap: 5, marginTop: 5 }}>
                <button
                  type="button"
                  className="crumb-btn"
                  style={{ fontSize: 9.5 }}
                  onClick={async () => {
                    try {
                      await toggleWatchlistRule(r.id);
                      await loadAll(page, pageSize);
                    } catch (err) {
                      setMsg(err?.message || 'Lỗi bật/tắt quy tắc.');
                    }
                  }}
                >
                  {r.isEnabled ? 'Đang bật' : 'Đã tắt'}
                </button>
                <button type="button" className="crumb-btn" style={{ fontSize: 9.5 }} onClick={() => setEditingRule(r)}>Sửa</button>
                <button
                  type="button"
                  className="crumb-btn"
                  style={{ fontSize: 9.5, color: '#fda4af' }}
                  onClick={async () => {
                    try {
                      await deleteWatchlistRule(r.id);
                      await loadAll(page, pageSize);
                    } catch (err) {
                      setMsg(err?.message || 'Lỗi xóa quy tắc.');
                    }
                  }}
                >
                  Xóa
                </button>
              </div>
            </div>
          ))}
        </div>

        <PaginationBar
          compact
          page={rulesResp.page}
          pageSize={rulesResp.pageSize}
          totalCount={rulesResp.totalCount}
          onPageChange={(pg) => {
            setPage(pg);
            loadAll(pg, pageSize);
          }}
          onPageSizeChange={setPageSize}
          unit="quy tắc"
        />

        <VinaFloatingBulkBar
          selectedCount={selectedIds.length}
          totalCount={rulesItems.length}
          unitLabel="quy tắc"
          onSelectAll={toggleSelectAll}
          onClearSelection={() => setSelectedIds([])}
          actions={[
            {
              label: 'Bật hàng loạt',
              variant: 'primary',
              onClick: () => onBulkUpdate({ action: 'Enable', ids: selectedIds }),
            },
            {
              label: 'Tắt hàng loạt',
              variant: 'default',
              onClick: () => onBulkUpdate({ action: 'Disable', ids: selectedIds }),
            },
            {
              label: 'Đặt Critical',
              variant: 'danger',
              onClick: () => onBulkUpdate({ action: 'SetSeverity', ids: selectedIds, severity: 'Critical' }),
            },
          ]}
        />
      </div>

      <ThresholdAlertModal
        isOpen={thresholdModalOpen}
        onClose={() => setThresholdModalOpen(false)}
        onSaved={() => {
          setMsg('Đã lưu quy tắc ngưỡng mới.');
          loadAll(page, pageSize);
        }}
      />

      <ScheduledDigestDrawer
        isOpen={digestDrawerOpen}
        onClose={() => setDigestDrawerOpen(false)}
        digests={digests}
        liveDigest={pulseDigest}
        onRefresh={openDigests}
      />
    </div>
  );
}

export function CorridorsPanel({ sectors = [], year = 2026, onCorridorsChanged, onDrilldown }) {
  const [paged, setPaged] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15 });
  const [q, setQ] = useState('');
  const [sector, setSector] = useState('ALL');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [editing, setEditing] = useState(null);
  const [selectedIds, setSelectedIds] = useState([]);
  const [crossFilters, setCrossFilters] = useState([]);
  const [localDrillQuery, setLocalDrillQuery] = useState(null);
  const [shareOpen, setShareOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState('');

  const loadCorridors = async (pg = page, ps = pageSize) => {
    try {
      const res = await fetchCorridorsPaged({ year, sector, q, page: pg, pageSize: ps });
      setPaged(res || { items: [], totalCount: 0, page: 1, pageSize: ps });
    } catch (err) {
      setMsg(err.message);
    }
  };

  useVinaPageExport({
    title: `Hành lang Dòng vốn Toàn cầu (${year})`,
    onExportExcel: () => downloadMacroTableExport('xlsx', {
      title: `Hành lang Thương mại & Dòng vốn Toàn cầu (${year})`,
      subtitle: `Ngành: ${sector} · ${paged.totalCount} hành lang dòng vốn`,
      fileName: `macroflow-hanh-lang-${year}.xlsx`,
      columns: ['Nguồn', 'Đích', 'Ngành', 'Quy mô ($B)', 'Tăng trưởng (%)', 'Cường độ', 'Hướng luồng'],
      rows: (paged.items || []).map((c) => [
        c.sourceGeoCode,
        c.targetGeoCode,
        c.sectorCode,
        Number(c.volumeBillionUsd || 0),
        Number(c.growthRatePct || 0),
        Number(c.flowIntensity || 0),
        c.directionLabel || `${c.sourceGeoCode} -> ${c.targetGeoCode}`
      ])
    }),
    onExportPdf: () => downloadMacroTableExport('pdf', {
      title: `Hành lang Dòng vốn Vĩ mô (${year})`,
      subtitle: `Ngành: ${sector} · ${paged.totalCount} hành lang`,
      fileName: `macroflow-hanh-lang-${year}.pdf`,
      columns: ['Tuyến', 'Ngành', 'Quy mô ($B)', 'Tăng trưởng', 'Nhãn hướng luồng'],
      rows: (paged.items || []).map((c) => [
        `${c.sourceGeoCode} -> ${c.targetGeoCode}`,
        c.sectorCode,
        `$${Number(c.volumeBillionUsd || 0).toFixed(1)}B`,
        `+${Number(c.growthRatePct || 0).toFixed(1)}%`,
        c.directionLabel || '—'
      ])
    })
  }, [paged, year, sector, q]);

  useEffect(() => {
    loadCorridors(1, pageSize);
    setPage(1);
    setSelectedIds([]);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [year, sector, q, pageSize]);

  const items = paged.items || [];

  const toggleSelectAll = () => {
    if (items.length === 0) return;
    const allSelected = items.every((c) => selectedIds.includes(c.id));
    setSelectedIds(allSelected ? [] : items.map((c) => c.id));
  };

  const onBulkUpdate = async ({ action, ids, sectorCode }) => {
    if (!Array.isArray(ids) || ids.length === 0) return;
    setBusy(true);
    try {
      const res = await executeWatchlistBulkAction({
        target: 'corridors',
        action,
        ids,
        sectorCode
      });
      setMsg(res?.message || `Đã cập nhật ${res?.succeededCount ?? 0} hành lang.`);
      setSelectedIds([]);
      await loadCorridors(page, pageSize);
      if (onCorridorsChanged) onCorridorsChanged();
    } catch (err) {
      setMsg(err?.message || 'Lỗi thao tác hàng loạt trên hành lang.');
    } finally {
      setBusy(false);
    }
  };

  const triggerCorridorDrill = (c) => {
    const cf = {
      dimension: 'corridor',
      value: `${c.sourceGeoCode}->${c.targetGeoCode}`,
      label: `Tuyến ${c.sourceGeoCode} → ${c.targetGeoCode} (${c.sectorCode})`,
      sourceChart: 'corridors-grid'
    };
    setCrossFilters((prev) => {
      const withoutDup = prev.filter((x) => !(x.dimension === cf.dimension && x.value === cf.value));
      return [...withoutDup, cf];
    });
    const nextQuery = {
      metric: 'flow_volume',
      dimension: 'corridor',
      value: `${c.sourceGeoCode}->${c.targetGeoCode}`,
      year
    };
    if (onDrilldown) {
      onDrilldown(nextQuery, cf);
    } else {
      setLocalDrillQuery(nextQuery);
    }
  };

  const handleSave = async (e) => {
    e.preventDefault();
    if (!editing) return;
    try {
      if (editing.id) {
        await updateCorridor(editing.id, editing);
        setMsg(`Đã cập nhật hành lang ${editing.directionLabel}`);
      } else {
        await createCorridor(editing);
        setMsg(`Đã thêm hành lang ${editing.sourceGeoCode} → ${editing.targetGeoCode}`);
      }
      setEditing(null);
      await loadCorridors(1, pageSize);
      if (onCorridorsChanged) onCorridorsChanged();
    } catch (err) {
      setMsg(err.message);
    }
  };

  return (
    <div data-testid="corridors-master-panel" className="card-box">
      <div className="card-title">
        <span>🌐 Master Hành lang Vốn ({paged.totalCount})</span>
        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', alignItems: 'center' }}>
          <SaveViewPopover
            appCode="macroflowatlas"
            screenKey="corridors"
            currentState={{ q, sector, year }}
            onApplyView={(f) => {
              if (typeof f.q === 'string') setQ(f.q);
              if (typeof f.sector === 'string') setSector(f.sector);
            }}
          />
          <button
            type="button"
            className="crumb-btn"
            style={{ fontSize: 10.5 }}
            onClick={() => setShareOpen(true)}
          >
            🔗 Chia sẻ
          </button>
          <button
            type="button"
            data-testid="corridor-add-btn"
            className="pill-btn"
            style={{ fontSize: 10, padding: '3px 8px', color: '#4ade80', borderColor: 'rgba(74,222,128,0.45)' }}
            onClick={() =>
              setEditing({
                year,
                sectorCode: 'SERVICES',
                sourceGeoCode: 'SG',
                targetGeoCode: 'VN',
                flowIntensity: 85,
                volumeBillionUsd: 12.5,
                growthRatePct: 11.4,
                directionLabel: 'Singapore -> Việt Nam',
                narrative: 'Hành lang vốn FDI & Dịch vụ số mới.'
              })
            }
          >
            + Thêm Hành lang
          </button>
        </div>
      </div>

      {crossFilters.length > 0 && (
        <div style={{ marginBottom: 8 }}>
          <CrossFilterBreadcrumb
            crossFilters={crossFilters}
            onRemoveFilter={(cf) => setCrossFilters((prev) => prev.filter((x) => x.value !== cf.value))}
            onClearAll={() => setCrossFilters([])}
            onDrillFilter={(cf) => setLocalDrillQuery({ metric: 'flow_volume', dimension: cf.dimension, value: cf.value, year })}
          />
        </div>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: '1fr 120px', gap: 6, marginBottom: 8 }}>
        <input
          className="atlas-input"
          style={{ fontSize: 11, padding: '4px 7px' }}
          placeholder="Tìm mã VN, US, SG..."
          value={q}
          onChange={(e) => setQ(e.target.value)}
        />
        <select className="atlas-select" style={{ fontSize: 11, padding: '4px 6px' }} value={sector} onChange={(e) => setSector(e.target.value)}>
          <option value="ALL">Tất cả ngành</option>
          {sectors.map((s) => (
            <option key={s.code} value={s.code}>{s.name}</option>
          ))}
        </select>
      </div>

      <BulkActionBar
        selectedIds={selectedIds}
        totalCount={items.length}
        unitLabel="hành lang"
        onToggleSelectAll={toggleSelectAll}
        onBulkUpdate={onBulkUpdate}
        onClearSelection={() => setSelectedIds([])}
        allowEnableDisable={false}
        allowSeverity={false}
        allowDelete
        busy={busy}
      />

      {editing && (
        <form
          onSubmit={handleSave}
          style={{
            padding: 8,
            borderRadius: 8,
            background: 'rgba(15,23,42,0.9)',
            border: '1px solid rgba(56,189,248,0.4)',
            marginBottom: 8,
            display: 'flex',
            flexDirection: 'column',
            gap: 5
          }}
        >
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 5 }}>
            <input
              required
              className="atlas-input"
              style={{ fontSize: 10.5, padding: 4 }}
              placeholder="Nguồn (SG)"
              value={editing.sourceGeoCode}
              onChange={(e) => setEditing({ ...editing, sourceGeoCode: e.target.value.toUpperCase() })}
            />
            <input
              required
              className="atlas-input"
              style={{ fontSize: 10.5, padding: 4 }}
              placeholder="Đích (VN)"
              value={editing.targetGeoCode}
              onChange={(e) => setEditing({ ...editing, targetGeoCode: e.target.value.toUpperCase() })}
            />
            <input
              type="number"
              step="0.1"
              className="atlas-input"
              style={{ fontSize: 10.5, padding: 4 }}
              placeholder="Quy mô $B"
              value={editing.volumeBillionUsd}
              onChange={(e) => setEditing({ ...editing, volumeBillionUsd: Number(e.target.value) })}
            />
          </div>
          <input
            className="atlas-input"
            style={{ fontSize: 10.5, padding: 4 }}
            placeholder="Nhãn hướng luồng..."
            value={editing.directionLabel}
            onChange={(e) => setEditing({ ...editing, directionLabel: e.target.value })}
          />
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 6 }}>
            <button type="button" className="crumb-btn" onClick={() => setEditing(null)}>Hủy</button>
            <button type="submit" className="pill-btn primary" style={{ fontSize: 10.5, padding: '4px 10px' }}>Lưu DB</button>
          </div>
        </form>
      )}

      {msg && <div style={{ fontSize: 10.5, color: '#6ee7b7', marginBottom: 6 }}>{msg}</div>}

      <div className="table-wrap">
        <table className="data-table" data-testid="corridors-master-table">
          <thead>
            <tr>
              <th style={{ width: 26 }}>
                <input
                  type="checkbox"
                  aria-label="Chọn tất cả hành lang"
                  checked={items.length > 0 && items.every((c) => selectedIds.includes(c.id))}
                  onChange={toggleSelectAll}
                />
              </th>
              <th>Tuyến</th>
              <th>Ngành</th>
              <th>$B</th>
              <th>TT</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {items.map((c) => (
              <tr key={c.id}>
                <td>
                  <input
                    type="checkbox"
                    aria-label={`Chọn hành lang ${c.sourceGeoCode} -> ${c.targetGeoCode}`}
                    checked={selectedIds.includes(c.id)}
                    onChange={(e) => {
                      const checked = e.target.checked;
                      setSelectedIds((prev) =>
                        checked ? Array.from(new Set([...prev, c.id])) : prev.filter((x) => x !== c.id)
                      );
                    }}
                  />
                </td>
                <td style={{ fontSize: 10, color: '#f1f5f9', fontWeight: 600 }}>
                  <button
                    type="button"
                    style={{ background: 'none', border: 'none', padding: 0, color: '#e2e8f0', fontWeight: 700, cursor: 'pointer', textAlign: 'left' }}
                    onClick={() => triggerCorridorDrill(c)}
                    title="Nhấn để phân rã Drilldown hành lang"
                  >
                    {c.sourceGeoCode} → {c.targetGeoCode}
                  </button>
                </td>
                <td style={{ fontSize: 9.5, color: '#38bdf8' }}>
                  <button
                    type="button"
                    style={{ background: 'none', border: 'none', padding: 0, color: '#38bdf8', cursor: 'pointer', fontSize: 9.5 }}
                    onClick={() => {
                      setSector(c.sectorCode);
                      setLocalDrillQuery({ metric: 'flow_volume', dimension: 'sector', value: c.sectorCode, year });
                    }}
                  >
                    {c.sectorCode}
                  </button>
                </td>
                <td style={{ fontSize: 10, color: '#fbbf24' }}>{c.volumeBillionUsd}</td>
                <td style={{ fontSize: 10, color: '#4ade80' }}>+{c.growthRatePct}%</td>
                <td style={{ whiteSpace: 'nowrap' }}>
                  <button
                    type="button"
                    className="crumb-btn"
                    style={{ fontSize: 9, padding: '1px 5px', marginRight: 3 }}
                    onClick={() => triggerCorridorDrill(c)}
                  >
                    Phân rã
                  </button>
                  <button type="button" className="crumb-btn" style={{ fontSize: 9, padding: '1px 5px', marginRight: 3 }} onClick={() => setEditing(c)}>Sửa</button>
                  <button
                    type="button"
                    className="crumb-btn"
                    style={{ fontSize: 9, padding: '1px 5px', color: '#fda4af' }}
                    onClick={async () => {
                      try {
                        await deleteCorridor(c.id);
                        await loadCorridors(page, pageSize);
                        if (onCorridorsChanged) onCorridorsChanged();
                      } catch (err) {
                        setMsg(err?.message || 'Lỗi xóa hành lang.');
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

      <PaginationBar
        compact
        page={paged.page}
        pageSize={paged.pageSize}
        totalCount={paged.totalCount}
        onPageChange={(pg) => {
          setPage(pg);
          loadCorridors(pg, pageSize);
        }}
        onPageSizeChange={setPageSize}
        unit="hành lang"
      />

      <VinaFloatingBulkBar
        selectedCount={selectedIds.length}
        totalCount={items.length}
        unitLabel="hành lang"
        onSelectAll={toggleSelectAll}
        onClearSelection={() => setSelectedIds([])}
        actions={[
          {
            label: 'Chuyển -> SERVICES',
            variant: 'primary',
            onClick: () => onBulkUpdate({ action: 'UpdateSector', ids: selectedIds, sectorCode: 'SERVICES' }),
          },
          {
            label: 'Xóa đã chọn',
            variant: 'danger',
            onClick: () => onBulkUpdate({ action: 'Delete', ids: selectedIds }),
          },
        ]}
      />

      <DrilldownDrawer
        isOpen={Boolean(localDrillQuery)}
        query={localDrillQuery}
        onClose={() => setLocalDrillQuery(null)}
        onDrillToDimension={(nextQ) => setLocalDrillQuery(nextQ)}
        onApplyCrossFilter={(cf) => setCrossFilters((prev) => [...prev.filter((x) => x.value !== cf.value), cf])}
      />

      <ShareSnapshotModal
        isOpen={shareOpen}
        onClose={() => setShareOpen(false)}
        defaultTitle={`Hành lang Dòng vốn Toàn cầu (${year})`}
        screenKey="corridors"
        filters={{ year, sector, q }}
        payload={{ totalCount: paged.totalCount, topCorridors: items.slice(0, 8) }}
      />
    </div>
  );
}
