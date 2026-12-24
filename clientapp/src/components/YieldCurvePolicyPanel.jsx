import { useEffect, useState } from 'react';
import {
  downloadMonetaryExport,
  fetchYieldCurves,
  simulateYieldShift
} from '../api';
import PaginationBar from './PaginationBar';
import { useVinaPageExport } from '../vinacore-ui';

const CURVE_COLORS = {
  US: '#38bdf8',
  VN: '#10b981',
  EU: '#a855f7',
  CN: '#f59e0b',
  JP: '#f43f5e'
};

const TENORS = [
  { key: 'yield3M', label: '3M' },
  { key: 'yield1Y', label: '1Y' },
  { key: 'yield2Y', label: '2Y' },
  { key: 'yield5Y', label: '5Y' },
  { key: 'yield10Y', label: '10Y' },
  { key: 'yield30Y', label: '30Y' }
];

function YieldCurvesSvg({ curves }) {
  const picked = ['US', 'VN', 'EU', 'CN', 'JP']
    .map((code) => curves.find((c) => c.geoCode === code))
    .filter(Boolean);

  if (picked.length === 0) return null;

  const w = 340;
  const h = 158;
  const padL = 32;
  const padR = 14;
  const padT = 14;
  const padB = 24;

  const vals = picked.flatMap((c) => TENORS.map((t) => Number(c[t.key] ?? 0)));
  const minY = Math.max(0, Math.floor(Math.min(...vals) * 2) / 2 - 0.5);
  const maxY = Math.max(minY + 1, Math.ceil(Math.max(...vals) * 2) / 2 + 0.5);

  const xAt = (idx) => padL + (idx / (TENORS.length - 1)) * (w - padL - padR);
  const yAt = (val) => padT + (1 - (val - minY) / (maxY - minY)) * (h - padT - padB);

  return (
    <svg viewBox={`0 0 ${w} ${h}`} style={{ width: '100%', height: 'auto', display: 'block' }}>
      {[0, 0.5, 1].map((r) => {
        const val = minY + (maxY - minY) * r;
        const y = yAt(val);
        return (
          <g key={r}>
            <line x1={padL} y1={y} x2={w - padR} y2={y} stroke="rgba(148,163,184,0.16)" strokeDasharray="3 3" />
            <text x={2} y={y + 3} fill="#94a3b8" fontSize="8.5">{val.toFixed(1)}%</text>
          </g>
        );
      })}

      {TENORS.map((t, idx) => (
        <text key={t.key} x={xAt(idx)} y={h - 6} textAnchor="middle" fill="#94a3b8" fontSize="8.5">
          {t.label}
        </text>
      ))}

      {picked.map((curve) => {
        const color = CURVE_COLORS[curve.geoCode] || '#38bdf8';
        const d = TENORS.map((t, idx) => `${idx === 0 ? 'M' : 'L'} ${xAt(idx).toFixed(1)} ${yAt(Number(curve[t.key] ?? 0)).toFixed(1)}`).join(' ');
        const lastY = yAt(Number(curve.yield30Y ?? 0));
        return (
          <g key={curve.geoCode}>
            <path d={d} fill="none" stroke={color} strokeWidth="2.1" />
            {TENORS.map((t, idx) => (
              <circle key={t.key} cx={xAt(idx)} cy={yAt(Number(curve[t.key] ?? 0))} r="2.2" fill={color} />
            ))}
            <text x={w - padR + 2} y={lastY + 3} fill={color} fontSize="8" fontWeight="700">
              {curve.geoCode}
            </text>
          </g>
        );
      })}
    </svg>
  );
}

/**
 * Tab Theo dõi Đường cong Lợi suất & Chính sách Lãi suất NHTW Đa khu vực (Wave 2-3).
 */
export default function YieldCurvePolicyPanel({ onSelectGeo, onChartDrilldown }) {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [query, setQuery] = useState('');
  const [stance, setStance] = useState('ALL');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);

  const [fedShiftBps, setFedShiftBps] = useState(50);
  const [sbvShiftBps, setSbvShiftBps] = useState(25);
  const [infSurprise, setInfSurprise] = useState(0.4);
  const [simResult, setSimResult] = useState(null);
  const [simBusy, setSimBusy] = useState(false);
  const [exportBusy, setExportBusy] = useState('');

  const loadCurves = async (targetPage = page, targetSize = pageSize) => {
    setLoading(true);
    setError('');
    try {
      const res = await fetchYieldCurves({ q: query, stance, page: targetPage, pageSize: targetSize });
      setData(res);
    } catch (err) {
      setError(err?.message || 'Không thể tải dữ liệu lợi suất NHTW.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    const timer = setTimeout(() => loadCurves(page, pageSize), 150);
    return () => clearTimeout(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [query, stance, page, pageSize]);

  const handleRunShift = async () => {
    setSimBusy(true);
    setError('');
    try {
      const res = await simulateYieldShift({
        fedShiftBps: Number(fedShiftBps),
        sbvShiftBps: Number(sbvShiftBps),
        inflationSurprisePct: Number(infSurprise),
        targetGeoCode: 'VN'
      });
      setSimResult(res);
    } catch (err) {
      setError(err?.message || 'Lỗi khi chạy stress test đường cong lợi suất.');
    } finally {
      setSimBusy(false);
    }
  };

  const handleExport = async (kind) => {
    setExportBusy(kind);
    try {
      await downloadMonetaryExport(kind);
    } catch (err) {
      setError(err?.message || 'Lỗi xuất báo cáo Lãi suất NHTW.');
    } finally {
      setExportBusy('');
    }
  };

  const items = data?.items || [];
  const chartCurves = simResult?.simulatedCurves || items;

  useVinaPageExport({
    title: 'Đường cong Lợi suất & Lãi suất NHTW Đa khu vực',
    onExportExcel: () => handleExport('xlsx'),
    onExportPdf: () => handleExport('pdf')
  }, [data, query, stance, page]);

  return (
    <div data-testid="yield-policy-panel" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div className="card-box">
        <div className="card-title">
          <span>📈 Đường cong Lợi suất NHTW</span>
          <span style={{ color: '#94a3b8', fontSize: 10 }}>{data?.totalRegions ?? 0} nền kinh tế</span>
        </div>

        <div className="kpi-grid-3" style={{ marginBottom: 8 }}>
          <div className="kpi-mini-box">
            <div className="kpi-mini-lbl">Số NHTW</div>
            <div className="kpi-mini-val">{data?.totalRegions ?? 'chưa có'}</div>
          </div>
          <div className="kpi-mini-box">
            <div className="kpi-mini-lbl">US 2s10s</div>
            <div className="kpi-mini-val" style={{ color: '#38bdf8' }}>
              {data?.us2s10sSpreadBps == null ? 'chưa có' : `${data.us2s10sSpreadBps >= 0 ? '+' : ''}${data.us2s10sSpreadBps} bps`}
            </div>
          </div>
          <div className="kpi-mini-box">
            <div className="kpi-mini-lbl">VN - Fed</div>
            <div className="kpi-mini-val" style={{ color: '#4ade80' }}>
              {data?.vnUsPolicySpreadBps == null ? 'chưa có' : `${data.vnUsPolicySpreadBps >= 0 ? '+' : ''}${data.vnUsPolicySpreadBps} bps`}
            </div>
          </div>
        </div>

        <YieldCurvesSvg curves={chartCurves} />

        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, marginTop: 6, fontSize: 10 }}>
          {Object.entries(CURVE_COLORS).map(([code, color]) => (
            <button
              key={code}
              type="button"
              style={{
                display: 'inline-flex',
                alignItems: 'center',
                gap: 4,
                color: '#cbd5e1',
                background: 'none',
                border: 'none',
                padding: 0,
                cursor: 'pointer',
                fontSize: 10
              }}
              onClick={() =>
                onChartDrilldown?.(
                  { metric: 'gdp', dimension: 'geo', value: code, year: 2026, geoCode: code },
                  { dimension: 'geo', value: code, label: `Kinh tế ${code}`, sourceChart: 'yield-curve' }
                )
              }
              title={`Phân rã Drilldown kinh tế ${code}`}
            >
              <span style={{ width: 8, height: 8, borderRadius: 999, background: color, display: 'inline-block' }} />
              {code}
            </button>
          ))}
        </div>
      </div>

      <div className="card-box">
        <div className="card-title">
          <span>⚖️ Mô phỏng Dịch chuyển Lãi suất Fed / SBV</span>
        </div>
        <div className="mobile-stack-grid-3" style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 6, marginBottom: 8 }}>
          <label style={{ fontSize: 10, color: '#94a3b8' }}>
            Fed ±bps
            <input
              type="number"
              className="atlas-input"
              step="25"
              value={fedShiftBps}
              onChange={(e) => setFedShiftBps(e.target.value)}
            />
          </label>
          <label style={{ fontSize: 10, color: '#94a3b8' }}>
            SBV ±bps
            <input
              type="number"
              className="atlas-input"
              step="25"
              value={sbvShiftBps}
              onChange={(e) => setSbvShiftBps(e.target.value)}
            />
          </label>
          <label style={{ fontSize: 10, color: '#94a3b8' }}>
            CPI ±%
            <input
              type="number"
              className="atlas-input"
              step="0.1"
              value={infSurprise}
              onChange={(e) => setInfSurprise(e.target.value)}
            />
          </label>
        </div>

        <button
          type="button"
          data-testid="yield-shift-run-btn"
          className="pill-btn primary"
          style={{ width: '100%' }}
          disabled={simBusy}
          onClick={handleRunShift}
        >
          {simBusy ? 'Đang tính lan truyền...' : '▶ Mô phỏng Tác động Lãi suất & Tỷ giá'}
        </button>

        {simResult && (
          <div className="chain-box" style={{ marginTop: 8, marginBottom: 0 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10.5, marginBottom: 4 }}>
              <span>Áp lực USD/VND: <strong style={{ color: '#fbbf24' }}>{simResult.estimatedUsdVndPressurePct}%</strong></span>
              <span>Vốn lưu động VN: <strong style={{ color: '#38bdf8' }}>{simResult.estimatedWorkingCapitalRatePct}%</strong></span>
            </div>
            <div>{simResult.narrativeVi}</div>
          </div>
        )}
      </div>

      <div className="card-box">
        <div className="card-title">
          <span>🏦 Bảng Lãi suất Điều hành & Trái phiếu</span>
          <span style={{ color: '#94a3b8', fontSize: 10 }}>{data?.totalCount ?? items.length} NHTW</span>
        </div>

        <div className="mobile-stack-grid-2" style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6, marginBottom: 8 }}>
          <input
            className="atlas-input"
            placeholder="Tìm NHTW, US, VN, Fed..."
            value={query}
            onChange={(e) => {
              setQuery(e.target.value);
              setPage(1);
            }}
          />
          <select
            className="atlas-select"
            value={stance}
            onChange={(e) => {
              setStance(e.target.value);
              setPage(1);
            }}
          >
            <option value="ALL">Tất cả lập trường</option>
            <option value="Easing">Easing / Nới lỏng</option>
            <option value="Hold">Hold / Thận trọng</option>
            <option value="Hike">Normalizing Hike</option>
            <option value="Accommodative">Accommodative</option>
          </select>
        </div>

        {error && (
          <div style={{ fontSize: 11, color: '#fda4af', marginBottom: 6 }}>{error}</div>
        )}

        <div className="table-wrap">
          <table className="data-table" data-testid="yield-curves-table">
            <thead>
              <tr>
                <th>QG</th>
                <th>NHTW</th>
                <th>ĐH</th>
                <th>2Y</th>
                <th>10Y</th>
                <th>2s10s</th>
                <th>Lập trường</th>
              </tr>
            </thead>
            <tbody>
              {loading && items.length === 0 ? (
                <tr><td colSpan={7}>Đang tải dữ liệu...</td></tr>
              ) : items.map((row) => (
                <tr
                  key={row.geoCode}
                  style={{ cursor: 'pointer' }}
                  onClick={() => onSelectGeo && onSelectGeo(row.geoCode)}
                  title={row.fxSensitivityNote}
                >
                  <td style={{ fontWeight: 700, color: '#38bdf8' }}>{row.geoCode}</td>
                  <td>{row.centralBank}</td>
                  <td>{row.policyRatePct.toFixed(2)}%</td>
                  <td>{row.yield2Y.toFixed(2)}%</td>
                  <td>{row.yield10Y.toFixed(2)}%</td>
                  <td style={{ color: row.isInverted ? '#f43f5e' : '#4ade80', fontWeight: 700 }}>
                    {row.spread2Y10YBps > 0 ? '+' : ''}{row.spread2Y10YBps}
                  </td>
                  <td>{row.policyStance}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <PaginationBar
          compact
          page={data?.page ?? page}
          pageSize={data?.pageSize ?? pageSize}
          totalCount={data?.totalCount ?? items.length}
          onPageChange={setPage}
          onPageSizeChange={setPageSize}
          unit="NHTW"
        />
      </div>
    </div>
  );
}
