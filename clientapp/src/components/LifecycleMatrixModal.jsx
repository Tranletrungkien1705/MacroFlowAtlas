import { useEffect, useMemo, useRef, useState } from 'react';
import PaginationBar from './PaginationBar';
import SankeyConversionChart from './SankeyConversionChart';

/**
 * Cửa sổ Toàn màn hình (94vw x 88vh) hiển thị Biểu đồ Sankey Chuyển đổi Cỡ lớn
 * và Ma trận So sánh Chu kỳ 4 Giai đoạn cho Toàn cầu + 46 Quốc gia.
 */
export default function LifecycleMatrixModal({
  isOpen,
  onClose,
  summaries = [],
  activeLifecycle,
  selectedGeoCode,
  year,
  onInspectGeoInModal,
  onFlyToGeo
}) {
  const [searchQuery, setSearchQuery] = useState('');
  const [sortBy, setSortBy] = useState('conversionRatePct'); // conversionRatePct | capitalShiftedUsdBn | topRisingGrowthPct | geoName
  const [sortDir, setSortDir] = useState('desc');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const backdropRef = useRef(false);

  const filteredRows = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    const rows = (summaries || []).filter((r) => {
      if (!q) return true;
      return (
        (r.geoName || '').toLowerCase().includes(q) ||
        (r.geoCode || '').toLowerCase().includes(q) ||
        (r.topMaturedSector || '').toLowerCase().includes(q) ||
        (r.topRisingSector || '').toLowerCase().includes(q) ||
        (r.topEmergingSector || '').toLowerCase().includes(q)
      );
    });

    return [...rows].sort((a, b) => {
      if (sortBy === 'geoName') {
        const cmp = (a.geoName || '').localeCompare(b.geoName || '', 'vi');
        return sortDir === 'asc' ? cmp : -cmp;
      }
      const va = Number(a[sortBy] || 0);
      const vb = Number(b[sortBy] || 0);
      return sortDir === 'asc' ? va - vb : vb - va;
    });
  }, [summaries, searchQuery, sortBy, sortDir]);

  useEffect(() => {
    setPage(1);
  }, [searchQuery, sortBy, sortDir]);

  const totalPages = Math.max(1, Math.ceil(filteredRows.length / pageSize));
  const safePage = Math.min(page, totalPages);
  const pagedRows = filteredRows.slice((safePage - 1) * pageSize, safePage * pageSize);

  if (!isOpen) return null;

  const toggleSort = (field) => {
    if (sortBy === field) {
      setSortDir((d) => (d === 'desc' ? 'asc' : 'desc'));
    } else {
      setSortBy(field);
      setSortDir(field === 'geoName' ? 'asc' : 'desc');
    }
  };

  const conv = activeLifecycle?.conversionSummary;

  return (
    <div
      className="atlas-modal-backdrop"
      data-testid="lifecycle-matrix-modal"
      onMouseDown={(e) => { backdropRef.current = e.target === e.currentTarget; }}
      onClick={(e) => {
        if (backdropRef.current && e.target === e.currentTarget) onClose();
        backdropRef.current = false;
      }}
    >
      <div className="matrix-modal glass-panel" onClick={(e) => e.stopPropagation()}>
        <div className="dock-header matrix-modal-header" style={{ padding: '12px 18px', borderBottom: '1px solid rgba(148,163,184,0.2)', flexWrap: 'wrap', gap: 10 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 12, flexWrap: 'wrap' }}>
            <div>
              <div style={{ fontSize: 15.5, fontWeight: 800, color: '#f8fafc' }}>
                📊 Toàn cảnh Sankey Chuyển đổi &amp; Ma trận Chu kỳ 46+ Quốc gia ({year})
              </div>
              <div style={{ fontSize: 11.5, color: '#94a3b8', marginTop: 2 }}>
                Theo dõi Tỷ lệ chuyển đổi cơ cấu (%) · Đã lên ➔ Đang lên ➔ Có thể lên (2027–2036) · Nhấn vào hàng bất kỳ để bay tới quốc gia đó
              </div>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <select
              data-testid="matrix-country-select"
              className="atlas-select"
              style={{ width: 210, fontSize: 12, padding: '6px 10px' }}
              value={activeLifecycle?.geoCode || selectedGeoCode || 'WORLD'}
              onChange={(e) => onInspectGeoInModal && onInspectGeoInModal(e.target.value)}
            >
              {(!summaries || summaries.length === 0) && <option value="">-- Chưa có dữ liệu quốc gia --</option>}
              {(summaries || []).map((s) => (
                <option key={`mc-${s.geoCode}`} value={s.geoCode}>
                  {s.geoName} ({s.geoCode}) — {s.conversionRatePct}%
                </option>
              ))}
            </select>
            <button
              type="button"
              data-testid="matrix-modal-close-btn"
              className="icon-close-btn"
              onClick={onClose}
              style={{ width: 32, height: 32, fontSize: 14 }}
            >
              ✕
            </button>
          </div>
        </div>

        <div className="matrix-modal-body">
          {/* Khu vực 1: Sankey Cỡ lớn + Hero Conversion KPIs cho quốc gia đang chọn */}
          <div className="matrix-sankey-card">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 12, marginBottom: 10 }}>
              <div>
                <div style={{ fontSize: 14, fontWeight: 800, color: '#f8fafc', display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span>Luồng Chuyển đổi Chu kỳ Ngành: {activeLifecycle?.geoName || 'Toàn cầu'}</span>
                  <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.18)', color: '#38bdf8' }}>
                    {activeLifecycle?.geoCode || 'WORLD'}
                  </span>
                </div>
                <div style={{ fontSize: 11.5, color: '#cbd5e1', marginTop: 2 }}>
                  {conv?.dominantShiftHeadlineVi}
                </div>
              </div>

              <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
                <div className="matrix-kpi-chip">
                  <span className="matrix-kpi-lbl">Tỷ lệ Chuyển đổi</span>
                  <strong style={{ color: '#34d399', fontSize: 15 }}>
                    {Number(conv?.overallConversionRatePct || 0).toFixed(1)}%
                  </strong>
                </div>
                <div className="matrix-kpi-chip">
                  <span className="matrix-kpi-lbl">Vốn Dịch chuyển</span>
                  <strong style={{ color: '#fbbf24', fontSize: 15 }}>
                    ${Number(conv?.capitalShiftedUsdBn || 0).toLocaleString('en-US', { maximumFractionDigits: 1 })}B
                  </strong>
                </div>
                <div className="matrix-kpi-chip">
                  <span className="matrix-kpi-lbl">Nhân lực Dịch chuyển</span>
                  <strong style={{ color: '#38bdf8', fontSize: 15 }}>
                    {Number(conv?.laborShiftedPct || 0).toFixed(1)}%
                  </strong>
                </div>
              </div>
            </div>

            <SankeyConversionChart
              links={activeLifecycle?.sankeyLinks || []}
              geoName={activeLifecycle?.geoName || 'Toàn cầu'}
              large
            />
          </div>

          {/* Khu vực 2: Bảng Ma trận So sánh 46+ Quốc gia có tìm kiếm & sắp xếp */}
          <div className="matrix-table-card">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10, marginBottom: 10, flexWrap: 'wrap' }}>
              <div style={{ fontSize: 13.5, fontWeight: 800, color: '#f8fafc' }}>
                🌐 Ma trận So sánh Chu kỳ {filteredRows.length} Quốc gia &amp; Toàn cầu
              </div>
              <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                <input
                  data-testid="matrix-search-input"
                  className="atlas-input"
                  style={{ width: 280, fontSize: 12, padding: '6px 10px' }}
                  placeholder="Tìm quốc gia hoặc ngành (VN, RU, Bán dẫn, AI, EV...)"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                />
              </div>
            </div>

            <div className="matrix-table-scroll">
              <table className="matrix-table" data-testid="matrix-comparison-table">
                <thead>
                  <tr>
                    <th onClick={() => toggleSort('geoName')} style={{ cursor: 'pointer' }}>
                      Quốc gia {sortBy === 'geoName' ? (sortDir === 'asc' ? '▲' : '▼') : ''}
                    </th>
                    <th onClick={() => toggleSort('conversionRatePct')} style={{ cursor: 'pointer' }}>
                      Tỷ lệ chuyển đổi % {sortBy === 'conversionRatePct' ? (sortDir === 'asc' ? '▲' : '▼') : ''}
                    </th>
                    <th>🔵 Ngành Đã lên / Đỉnh chu kỳ</th>
                    <th onClick={() => toggleSort('topRisingGrowthPct')} style={{ cursor: 'pointer' }}>
                      🟢 Ngành Đang lên mạnh {sortBy === 'topRisingGrowthPct' ? (sortDir === 'asc' ? '▲' : '▼') : ''}
                    </th>
                    <th>🚀 Ngành Có thể lên (2036)</th>
                    <th onClick={() => toggleSort('capitalShiftedUsdBn')} style={{ cursor: 'pointer', textAlign: 'right' }}>
                      Vốn dịch chuyển $B {sortBy === 'capitalShiftedUsdBn' ? (sortDir === 'asc' ? '▲' : '▼') : ''}
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {pagedRows.map((row) => {
                    const isActive = (activeLifecycle?.geoCode || selectedGeoCode)?.toUpperCase() === row.geoCode?.toUpperCase();
                    return (
                      <tr
                        key={row.geoCode}
                        data-testid={`matrix-row-${row.geoCode}`}
                        className={isActive ? 'active-row' : ''}
                        onClick={() => {
                          if (onFlyToGeo) onFlyToGeo(row.geoCode);
                          onClose();
                        }}
                        title={`Nhấn để bay tới ${row.geoName} trên bản đồ`}
                      >
                        <td>
                          <div style={{ fontWeight: 700, color: '#f8fafc', display: 'flex', alignItems: 'center', gap: 6 }}>
                            <span>{row.geoName}</span>
                            <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.16)', color: '#38bdf8' }}>
                              {row.geoCode}
                            </span>
                          </div>
                        </td>
                        <td>
                          <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
                            <strong style={{ color: '#34d399', minWidth: 42 }}>{row.conversionRatePct.toFixed(1)}%</strong>
                            <div style={{ flex: 1, height: 6, background: 'rgba(148,163,184,0.16)', borderRadius: 99, minWidth: 54 }}>
                              <div
                                style={{
                                  width: `${Math.min(100, row.conversionRatePct)}%`,
                                  height: '100%',
                                  borderRadius: 99,
                                  background: 'linear-gradient(90deg, #0ea5e9, #10b981)'
                                }}
                              />
                            </div>
                          </div>
                        </td>
                        <td style={{ color: '#93c5fd', fontSize: 11.5 }}>{row.topMaturedSector}</td>
                        <td>
                          <div style={{ color: '#86efac', fontWeight: 600, fontSize: 11.5 }}>
                            {row.topRisingSector}
                          </div>
                          <span className="badge-tag" style={{ background: 'rgba(16,185,129,0.18)', color: '#34d399', marginTop: 2 }}>
                            +{row.topRisingGrowthPct.toFixed(1)}% YoY
                          </span>
                        </td>
                        <td>
                          <div style={{ color: '#e9d5ff', fontWeight: 600, fontSize: 11.5 }}>
                            {row.topEmergingSector}
                          </div>
                          <span className="badge-tag" style={{ background: 'rgba(168,85,247,0.2)', color: '#d8b4fe', marginTop: 2 }}>
                            {row.topEmergingProbPct.toFixed(0)}% xác suất bứt phá
                          </span>
                        </td>
                        <td style={{ textAlign: 'right', fontWeight: 800, color: '#fbbf24' }}>
                          ${Number(row.capitalShiftedUsdBn || 0).toLocaleString('en-US', { maximumFractionDigits: 1 })}B
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
            <PaginationBar
              page={safePage}
              pageSize={pageSize}
              totalCount={filteredRows.length}
              onPageChange={setPage}
              onPageSizeChange={setPageSize}
              unit="quốc gia"
            />
          </div>
        </div>
      </div>
    </div>
  );
}
