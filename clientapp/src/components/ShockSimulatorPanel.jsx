import { useEffect, useState } from 'react';
import {
  downloadScenarioExport,
  fetchShockPresets,
  runShockSimulation
} from '../api';
import PaginationBar from './PaginationBar';

function SectorShockDivergingChart({ sectors }) {
  if (!sectors || sectors.length === 0) return null;
  const maxAbs = Math.max(2, ...sectors.map((s) => Math.abs(s.growthDeltaPct || 0)));

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 5, marginTop: 6 }}>
      {sectors.map((s) => {
        const pct = Math.min(100, (Math.abs(s.growthDeltaPct) / maxAbs) * 100);
        const isPos = s.growthDeltaPct >= 0;
        return (
          <div key={s.sectorCode} style={{ fontSize: 10.5 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 2 }}>
              <span style={{ color: '#e2e8f0', fontWeight: 600 }}>{s.sectorName}</span>
              <span style={{ fontWeight: 700, color: isPos ? '#4ade80' : '#fda4af' }}>
                {s.baselineGrowthPct.toFixed(1)}% → {s.simulatedGrowthPct.toFixed(1)}% ({s.growthDeltaPct >= 0 ? '+' : ''}
                {s.growthDeltaPct.toFixed(2)}đ%)
              </span>
            </div>
            <div
              style={{
                display: 'grid',
                gridTemplateColumns: '1fr 2px 1fr',
                alignItems: 'center',
                height: 7,
                background: 'rgba(15,23,42,0.85)',
                borderRadius: 99,
                overflow: 'hidden'
              }}
            >
              <div style={{ display: 'flex', justifyContent: 'flex-end', height: '100%' }}>
                {!isPos && (
                  <div
                    style={{
                      width: `${pct}%`,
                      height: '100%',
                      background: 'linear-gradient(90deg, #ef4444, #fb7185)'
                    }}
                  />
                )}
              </div>
              <div style={{ width: 2, height: '100%', background: '#475569' }} />
              <div style={{ display: 'flex', justifyContent: 'flex-start', height: '100%' }}>
                {isPos && (
                  <div
                    style={{
                      width: `${pct}%`,
                      height: '100%',
                      background: 'linear-gradient(90deg, #10b981, #34d399)'
                    }}
                  />
                )}
              </div>
            </div>
          </div>
        );
      })}
    </div>
  );
}

export default function ShockSimulatorPanel({ selectedGeoCode = 'VN', year = 2026 }) {
  const [presets, setPresets] = useState([]);
  const [params, setParams] = useState({
    geoCode: selectedGeoCode === 'WORLD' ? 'VN' : selectedGeoCode || 'VN',
    year: Math.max(2020, Math.min(2036, year || 2026)),
    usdVndChangePct: 5,
    cnyVndChangePct: 3,
    freightSpikePct: 30,
    tariffShockPct: 15,
    oilPriceChangePct: 8,
    interestRateBps: 50
  });
  const [result, setResult] = useState(null);
  const [loading, setLoading] = useState(false);
  const [exporting, setExporting] = useState('');
  const [error, setError] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);

  useEffect(() => {
    fetchShockPresets().then(setPresets).catch(() => {});
  }, []);

  useEffect(() => {
    setParams((p) => ({
      ...p,
      geoCode: selectedGeoCode || p.geoCode,
      year: year || p.year
    }));
  }, [selectedGeoCode, year]);

  useEffect(() => {
    let active = true;
    const timer = setTimeout(async () => {
      setLoading(true);
      setError('');
      try {
        const res = await runShockSimulation(params);
        if (active) {
          setResult(res);
          setPage(1);
        }
      } catch (err) {
        if (active) setError(err.message);
      } finally {
        if (active) setLoading(false);
      }
    }, 180);
    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [params]);

  const impactedProducts = result?.impactedProducts || [];
  const pagedProducts = impactedProducts.slice((page - 1) * pageSize, page * pageSize);

  const handleExport = async (kind) => {
    setExporting(kind);
    try {
      await downloadScenarioExport(kind, params);
    } catch (err) {
      setError(err.message);
    } finally {
      setExporting('');
    }
  };

  const sliders = [
    { key: 'usdVndChangePct', label: 'Tỷ giá USD/VND', unit: '%', min: -10, max: 20, step: 0.5, accent: '#f59e0b' },
    { key: 'cnyVndChangePct', label: 'Tỷ giá CNY/VND', unit: '%', min: -10, max: 20, step: 0.5, accent: '#fb923c' },
    { key: 'freightSpikePct', label: 'Cước Biển Container', unit: '%', min: -30, max: 100, step: 5, accent: '#38bdf8' },
    { key: 'tariffShockPct', label: 'Thuế quan Mỹ/EU', unit: '%', min: -10, max: 45, step: 1, accent: '#f43f5e' },
    { key: 'oilPriceChangePct', label: 'Giá dầu Brent', unit: '%', min: -30, max: 80, step: 5, accent: '#eab308' },
    { key: 'interestRateBps', label: 'Lãi suất điều hành', unit: ' bps', min: -200, max: 300, step: 25, accent: '#a855f7' }
  ];

  return (
    <div data-testid="shock-simulator-panel" style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
      <div className="card-box">
        <div className="card-title">
          <span>⚡ Mô phỏng Cú sốc Vĩ mô ({params.geoCode} · {params.year})</span>
          <span className="badge-tag" style={{ background: 'rgba(245,158,11,0.18)', color: '#fbbf24' }}>
            {loading ? 'Đang tính...' : `Shock ${result?.shockSeverityScore ?? 0}/100`}
          </span>
        </div>

        {/* Presets */}
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4, marginBottom: 8 }}>
          {presets.map((pr) => (
            <button
              key={pr.code}
              type="button"
              className="crumb-btn"
              style={{ maxWidth: '100%', fontSize: 10, padding: '3px 7px' }}
              title={pr.description}
              onClick={() => setParams({ ...pr.parameters, geoCode: params.geoCode, year: params.year })}
            >
              {pr.name.split('(')[0].trim()}
            </button>
          ))}
        </div>

        {/* Sliders */}
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
          {sliders.map((sl) => (
            <div key={sl.key}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 10, color: '#cbd5e1' }}>
                <span>{sl.label}</span>
                <strong style={{ color: sl.accent }}>
                  {Number(params[sl.key]) > 0 ? `+${params[sl.key]}` : params[sl.key]}
                  {sl.unit}
                </strong>
              </div>
              <input
                type="range"
                data-testid={`shock-slider-${sl.key}`}
                min={sl.min}
                max={sl.max}
                step={sl.step}
                value={params[sl.key]}
                onChange={(e) => setParams({ ...params, [sl.key]: Number(e.target.value) })}
                style={{ width: '100%', accentColor: sl.accent }}
              />
            </div>
          ))}
        </div>

        {/* Export Executive Brief actions */}
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6, marginTop: 8 }}>
          <button
            type="button"
            data-testid="shock-export-pdf-btn"
            className="pill-btn primary"
            style={{ fontSize: 11, padding: '6px 8px' }}
            disabled={!!exporting}
            onClick={() => handleExport('pdf')}
          >
            {exporting === 'pdf' ? 'Đang xuất...' : '📄 Executive PDF Brief'}
          </button>
          <button
            type="button"
            data-testid="shock-export-xlsx-btn"
            className="pill-btn"
            style={{
              fontSize: 11,
              padding: '6px 8px',
              background: 'rgba(15,118,110,0.75)',
              borderColor: 'rgba(45,212,191,0.55)',
              color: '#f0fdfa'
            }}
            disabled={!!exporting}
            onClick={() => handleExport('xlsx')}
          >
            {exporting === 'xlsx' ? 'Đang xuất...' : '📊 Excel Kịch bản (7 Sheet)'}
          </button>
        </div>
        {error && <div style={{ color: '#fda4af', fontSize: 11, marginTop: 6 }}>{error}</div>}
      </div>

      {result && (
        <>
          <div className="card-box">
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: 6, marginBottom: 8 }}>
              <div className="mini-stat-box">
                <div style={{ fontSize: 9.5, color: '#94a3b8' }}>Mức độ Rủi ro</div>
                <div style={{ fontSize: 12, fontWeight: 800, color: '#fbbf24' }}>{result.riskTier}</div>
              </div>
              <div className="mini-stat-box">
                <div style={{ fontSize: 9.5, color: '#94a3b8' }}>GDP Sau Sốc</div>
                <div style={{ fontSize: 12, fontWeight: 800, color: result.totalGdpDeltaUsdBn >= 0 ? '#4ade80' : '#fda4af' }}>
                  ${result.simulatedTotalGdpUsdBn}B ({result.totalGdpDeltaUsdBn >= 0 ? '+' : ''}
                  {result.totalGdpDeltaUsdBn}B)
                </div>
              </div>
              <div className="mini-stat-box">
                <div style={{ fontSize: 9.5, color: '#94a3b8' }}>Biên LN TB</div>
                <div style={{ fontSize: 12, fontWeight: 800, color: '#38bdf8' }}>
                  {result.avgBaselineMarginPct}% → {result.avgSimulatedMarginPct}%
                </div>
              </div>
            </div>
            <div style={{ fontSize: 11, color: '#cbd5e1', lineHeight: 1.45, marginBottom: 8 }}>
              {result.summaryNarrativeVi}
            </div>
            <div className="card-title"><span>Tác động Lên 9 Ngành (Baseline vs Sốc)</span></div>
            <SectorShockDivergingChart sectors={result.impactedSectors} />
          </div>

          {result.mitigationActions?.length > 0 && (
            <div className="card-box">
              <div className="card-title"><span>🛡 Khuyến nghị Phòng vệ Chuỗi cung ứng</span></div>
              <ul style={{ margin: 0, paddingLeft: 16, fontSize: 11, color: '#cbd5e1', lineHeight: 1.45 }}>
                {result.mitigationActions.map((act, idx) => (
                  <li key={idx} style={{ marginBottom: 4 }}>{act}</li>
                ))}
              </ul>
            </div>
          )}

          <div className="card-box">
            <div className="card-title">
              <span>Biên Lợi nhuận Hàng hóa Chịu Sốc ({impactedProducts.length})</span>
            </div>
            <div className="table-wrap">
              <table className="data-table" data-testid="shock-products-table">
                <thead>
                  <tr>
                    <th>Sản phẩm</th>
                    <th>Gốc</th>
                    <th>Sau sốc</th>
                    <th>Trạng thái</th>
                  </tr>
                </thead>
                <tbody>
                  {pagedProducts.map((p) => (
                    <tr key={p.productCode}>
                      <td>
                        <div style={{ fontWeight: 600, color: '#f1f5f9', fontSize: 10.5 }}>{p.nameVi}</div>
                        <div style={{ fontSize: 9.5, color: '#94a3b8' }}>{p.hsCode || p.sectorCode}</div>
                      </td>
                      <td style={{ color: '#94a3b8' }}>{p.baselineGrossMarginPct}%</td>
                      <td style={{ fontWeight: 700, color: p.marginDeltaPct >= 0 ? '#4ade80' : '#fda4af' }}>
                        {p.simulatedGrossMarginPct}% ({p.marginDeltaPct >= 0 ? '+' : ''}
                        {p.marginDeltaPct}%)
                      </td>
                      <td style={{ fontSize: 9.5, color: p.stressVerdict === 'Báo động biên' ? '#fda4af' : p.stressVerdict === 'Hưởng lợi' ? '#4ade80' : '#fbbf24' }}>
                        {p.stressVerdict}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <PaginationBar
              compact
              page={page}
              pageSize={pageSize}
              totalCount={impactedProducts.length}
              onPageChange={setPage}
              onPageSizeChange={setPageSize}
              unit="SP"
            />
          </div>
        </>
      )}
    </div>
  );
}
