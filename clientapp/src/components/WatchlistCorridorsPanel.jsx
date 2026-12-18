import { useEffect, useState } from 'react';
import {
  acknowledgeWatchlistAlert,
  bulkAcknowledgeWatchlistAlerts,
  bulkToggleWatchlistRules,
  createCorridor,
  createWatchlistRule,
  deleteCorridor,
  deleteWatchlistRule,
  downloadMacroTableExport,
  evaluateWatchlist,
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
  const [selectedRuleIds, setSelectedRuleIds] = useState([]);
  const [pulseDigest, setPulseDigest] = useState(null);

  const loadAll = async (pg = page, ps = pageSize) => {
    try {
      const [tel, rules, alerts, digest] = await Promise.all([
        fetchWatchlistTelemetry(),
        fetchWatchlistRules({ q, category, page: pg, pageSize: ps }),
        fetchWatchlistAlerts({ page: 1, pageSize: 15 }),
        fetchWatchlistPulseDigest().catch(() => null)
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
  }, [q, category, pageSize]);

  const handleEvaluate = async () => {
    setBusy(true);
    try {
      const res = await evaluateWatchlist();
      setTelemetry(res.telemetry || []);
      setMsg(`Đã quét ${res.evaluations.length} quy tắc · ${res.triggeredCount} ngưỡng kích hoạt!`);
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

  const unacked = (alertsResp.items || []).filter((a) => !a.isAcknowledged);

  useVinaPageExport({
    title: 'Watchlist Ngưỡng Tỷ giá, Hàng hóa & Cảnh báo SLA',
    onExportExcel: () => {
      const ruleRows = (rulesResp.items || []).map((r) => [
        r.ruleCode || `RULE-${r.id}`,
        r.ruleName,
        r.assetOrMetricCode,
        `${r.comparator} ${r.thresholdValue} ${r.unit || ''}`.trim(),
        r.severity,
        r.isActive ? 'Đang bật' : 'Tạm tắt'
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
      const ruleRows = (rulesResp.items || []).map((r) => [
        r.assetOrMetricCode,
        r.ruleName,
        `${r.comparator} ${r.thresholdValue} ${r.unit || ''}`.trim(),
        r.severity,
        r.isActive ? 'Bật' : 'Tắt'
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
                  await acknowledgeWatchlistAlert(al.id);
                  await loadAll(page, pageSize);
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
          {(rulesResp.items || []).map((r) => (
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
                    checked={selectedRuleIds.includes(r.id)}
                    onChange={(e) => {
                      const checked = e.target.checked;
                      setSelectedRuleIds((prev) =>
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
                    await toggleWatchlistRule(r.id);
                    await loadAll(page, pageSize);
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
                    await deleteWatchlistRule(r.id);
                    await loadAll(page, pageSize);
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
          selectedCount={selectedRuleIds.length}
          totalCount={(rulesResp.items || []).length}
          unitLabel="quy tắc"
          onSelectAll={() => setSelectedRuleIds((rulesResp.items || []).map((r) => r.id))}
          onClearSelection={() => setSelectedRuleIds([])}
          actions={[
            {
              label: 'Bật hàng loạt',
              variant: 'primary',
              onClick: async () => {
                const res = await bulkToggleWatchlistRules(selectedRuleIds, true);
                setMsg(`Đã bật ${res.updatedCount} quy tắc!`);
                setSelectedRuleIds([]);
                await loadAll(page, pageSize);
              },
            },
            {
              label: 'Tắt hàng loạt',
              variant: 'default',
              onClick: async () => {
                const res = await bulkToggleWatchlistRules(selectedRuleIds, false);
                setMsg(`Đã tạm tắt ${res.updatedCount} quy tắc!`);
                setSelectedRuleIds([]);
                await loadAll(page, pageSize);
              },
            },
          ]}
        />
      </div>
    </div>
  );
}

export function CorridorsPanel({ sectors = [], year = 2026, onCorridorsChanged }) {
  const [paged, setPaged] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15 });
  const [q, setQ] = useState('');
  const [sector, setSector] = useState('ALL');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [editing, setEditing] = useState(null);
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
  }, [year, sector, q, pageSize]);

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

  return (
    <div data-testid="corridors-master-panel" className="card-box">
      <div className="card-title">
        <span>🌐 Master Hành lang Vốn ({paged.totalCount})</span>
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
              <th>Tuyến</th>
              <th>Ngành</th>
              <th>$B</th>
              <th>TT</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {(paged.items || []).map((c) => (
              <tr key={c.id}>
                <td style={{ fontSize: 10, color: '#f1f5f9', fontWeight: 600 }}>
                  {c.sourceGeoCode} → {c.targetGeoCode}
                </td>
                <td style={{ fontSize: 9.5, color: '#38bdf8' }}>{c.sectorCode}</td>
                <td style={{ fontSize: 10, color: '#fbbf24' }}>{c.volumeBillionUsd}</td>
                <td style={{ fontSize: 10, color: '#4ade80' }}>+{c.growthRatePct}%</td>
                <td style={{ whiteSpace: 'nowrap' }}>
                  <button type="button" className="crumb-btn" style={{ fontSize: 9, padding: '1px 5px', marginRight: 3 }} onClick={() => setEditing(c)}>Sửa</button>
                  <button
                    type="button"
                    className="crumb-btn"
                    style={{ fontSize: 9, padding: '1px 5px', color: '#fda4af' }}
                    onClick={async () => {
                      await deleteCorridor(c.id);
                      await loadCorridors(page, pageSize);
                      if (onCorridorsChanged) onCorridorsChanged();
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
    </div>
  );
}
