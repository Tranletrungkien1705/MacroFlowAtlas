import { useEffect, useState } from 'react';
import { fetchBiDrilldown } from '../api';

/**
 * Ngăn kéo Phân rã Dữ liệu Đa chiều (DrilldownDrawer) nối /api/v1/bi/drilldown.
 */
export default function DrilldownDrawer({
  isOpen,
  query,
  onClose,
  onDrillToDimension,
  onApplyCrossFilter
}) {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!isOpen || !query) return;
    let cancelled = false;
    setLoading(true);
    setError('');
    fetchBiDrilldown(query)
      .then((res) => {
        if (!cancelled) setData(res);
      })
      .catch((err) => {
        if (!cancelled) setError(err?.message || 'Không thể phân rã dữ liệu drilldown.');
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [isOpen, query?.metric, query?.dimension, query?.value, query?.year, query?.geoCode, query?.scenario]);

  useEffect(() => {
    if (!isOpen) return undefined;
    const onKey = (e) => {
      if (e.key === 'Escape') onClose?.();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [isOpen, onClose]);

  if (!isOpen) return null;

  return (
    <div
      data-testid="bi-drilldown-drawer"
      style={{
        position: 'fixed',
        inset: 0,
        zIndex: 1455,
        background: 'rgba(2, 6, 23, 0.68)',
        display: 'flex',
        justifyContent: 'flex-end'
      }}
      onClick={() => onClose?.()}
    >
      <aside
        role="dialog"
        aria-modal="true"
        aria-label="Phân rã Dữ liệu BI Drilldown"
        style={{
          width: 'min(620px, 100vw)',
          height: '100dvh',
          background: '#091121',
          borderLeft: '1px solid rgba(56,189,248,0.4)',
          padding: 16,
          overflowY: 'auto',
          display: 'flex',
          flexDirection: 'column',
          gap: 12
        }}
        onClick={(e) => e.stopPropagation()}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
          <div>
            <div style={{ fontSize: 15, fontWeight: 800, color: '#f8fafc' }}>
              🔍 {data?.titleVi || 'Phân rã Dữ liệu Đa chiều (Drilldown)'}
            </div>
            <div style={{ fontSize: 11.5, color: '#94a3b8' }}>
              Chỉ số: {query?.metric} · Chiều: {query?.dimension} = {query?.value || 'ALL'} · Năm {query?.year || 2026}
            </div>
          </div>
          <button type="button" className="crumb-btn" onClick={() => onClose?.()}>✕</button>
        </div>

        {loading && <div style={{ fontSize: 12.5, color: '#38bdf8' }}>Đang truy vấn dữ liệu phân rã...</div>}
        {error && <div style={{ fontSize: 12.5, color: '#fda4af' }}>{error}</div>}

        {data && !loading && (
          <>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, minmax(0, 1fr))', gap: 8 }}>
              <div className="card-box" style={{ padding: 10 }}>
                <div className="kpi-mini-lbl">Số bản ghi phân rã</div>
                <div className="kpi-mini-val" style={{ fontSize: 18, color: '#38bdf8' }}>{data.totalCount}</div>
              </div>
              <div className="card-box" style={{ padding: 10 }}>
                <div className="kpi-mini-lbl">Tổng / Trung bình ({data.aggregateUnit})</div>
                <div className="kpi-mini-val" style={{ fontSize: 18, color: '#4ade80' }}>
                  {Number(data.aggregateValue || 0).toLocaleString('en-US', { maximumFractionDigits: 2 })}
                </div>
              </div>
            </div>

            {Array.isArray(data.relatedDimensions) && data.relatedDimensions.length > 0 && (
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, alignItems: 'center' }}>
                <span style={{ fontSize: 11, color: '#94a3b8' }}>Chuyển chiều nhanh:</span>
                {data.relatedDimensions.map((dim, i) => (
                  <button
                    key={i}
                    type="button"
                    className="crumb-btn"
                    style={{ fontSize: 11 }}
                    onClick={() => {
                      onApplyCrossFilter?.(dim);
                      onDrillToDimension?.({
                        ...query,
                        dimension: dim.dimension,
                        value: dim.value
                      });
                    }}
                  >
                    → {dim.label}
                  </button>
                ))}
              </div>
            )}

            <div className="table-wrap">
              <table className="data-table" data-testid="drilldown-rows-table">
                <thead>
                  <tr>
                    <th>Đối tượng</th>
                    <th>Nhóm</th>
                    <th>Giá trị chính</th>
                    <th>Chỉ số phụ</th>
                    <th>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {(data.rows || []).map((row, idx) => (
                    <tr key={`${row.key}-${idx}`}>
                      <td>
                        <div style={{ fontWeight: 700, color: '#f8fafc', fontSize: 12 }}>{row.label}</div>
                        {row.detailNote && (
                          <div style={{ fontSize: 10.5, color: '#94a3b8', marginTop: 2 }}>{row.detailNote}</div>
                        )}
                      </td>
                      <td style={{ color: '#38bdf8', fontSize: 11.5 }}>{row.category}</td>
                      <td style={{ fontWeight: 700, color: '#fbbf24' }}>
                        {Number(row.primaryValue || 0).toLocaleString('en-US', { maximumFractionDigits: 2 })}
                      </td>
                      <td style={{ color: '#4ade80', fontWeight: 600 }}>
                        {Number(row.secondaryValue || 0).toLocaleString('en-US', { maximumFractionDigits: 2 })} {row.unit}
                      </td>
                      <td style={{ color: '#cbd5e1', fontSize: 11 }}>{row.status}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </aside>
    </div>
  );
}
