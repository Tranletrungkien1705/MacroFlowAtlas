import { useState } from 'react';
import { formatDisplayYear } from './TimelineScrubber';

const TRANSITION_REGIONS = [
  { code: 'WORLD', label: 'Toàn cầu (Lịch sử)' },
  { code: 'VN', label: 'Việt Nam' },
  { code: 'US', label: 'Hoa Kỳ' },
  { code: 'CN', label: 'Trung Quốc' },
  { code: 'DE', label: 'Đức / EU' },
  { code: 'JP', label: 'Nhật Bản' },
  { code: 'SG', label: 'Singapore' },
  { code: 'REG-SEA', label: 'ASEAN' }
];

const TIME_PRESETS = [
  { label: 'Cổ đại → Hiện tại', from: -3000, to: 2026 },
  { label: '1986–2026', from: 1986, to: 2026 },
  { label: '2015–2026', from: 2015, to: 2026 },
  { label: '2026–2036', from: 2026, to: 2036 }
];

/**
 * Biểu đồ SVG chuỗi thời gian lịch sử nối tiếp dự báo 10 năm (2027-2036) kèm dải tin cậy P10-P90.
 * @param {{ points: Array<object> }} props
 */
function ForecastSvgChart({ points }) {
  if (!points || points.length === 0) {
    return <div style={{ fontSize: 12, color: '#94a3b8' }}>Chưa có dữ liệu chuỗi thời gian.</div>;
  }

  const w = 410;
  const h = 165;
  const padL = 34;
  const padR = 12;
  const padT = 14;
  const padB = 24;

  const allVals = points.flatMap((p) => [p.p10 ?? p.indexValue, p.p90 ?? p.indexValue]);
  const minVal = Math.max(0, Math.min(...allVals) * 0.9);
  const maxVal = Math.max(...allVals) * 1.05 || 100;

  const xAt = (idx) => padL + (idx / Math.max(1, points.length - 1)) * (w - padL - padR);
  const yAt = (val) => padT + (1 - (val - minVal) / Math.max(1, maxVal - minVal)) * (h - padT - padB);

  const histPoints = points.map((p, idx) => ({ ...p, idx })).filter((p) => !p.isForecast);
  const fcPoints = points.map((p, idx) => ({ ...p, idx })).filter((p) => p.isForecast);

  const histPath = histPoints
    .map((p, i) => `${i === 0 ? 'M' : 'L'} ${xAt(p.idx).toFixed(1)} ${yAt(p.p50).toFixed(1)}`)
    .join(' ');

  const bridgeStart = histPoints.length > 0 ? [histPoints[histPoints.length - 1], ...fcPoints] : fcPoints;
  const fcPath = bridgeStart
    .map((p, i) => `${i === 0 ? 'M' : 'L'} ${xAt(p.idx).toFixed(1)} ${yAt(p.p50).toFixed(1)}`)
    .join(' ');

  const upperPath = bridgeStart.map((p, i) => `${i === 0 ? 'M' : 'L'} ${xAt(p.idx).toFixed(1)} ${yAt(p.p90).toFixed(1)}`).join(' ');
  const lowerPath = [...bridgeStart].reverse().map((p) => `L ${xAt(p.idx).toFixed(1)} ${yAt(p.p10).toFixed(1)}`).join(' ');
  const bandPolygon = bridgeStart.length > 1 ? `${upperPath} ${lowerPath} Z` : '';
  const splitIdx = histPoints.length > 0 ? histPoints[histPoints.length - 1].idx : 0;

  return (
    <svg viewBox={`0 0 ${w} ${h}`} style={{ width: '100%', height: 165, display: 'block' }}>
      {[0, 0.5, 1].map((r) => {
        const val = minVal + (maxVal - minVal) * r;
        const y = yAt(val);
        return (
          <g key={r}>
            <line x1={padL} y1={y} x2={w - padR} y2={y} stroke="rgba(148,163,184,0.16)" strokeDasharray="3 3" />
            <text x={2} y={y + 4} fill="#64748b" fontSize="9.5">{Math.round(val)}</text>
          </g>
        );
      })}
      {histPoints.length > 0 && fcPoints.length > 0 && (
        <line x1={xAt(splitIdx)} y1={padT} x2={xAt(splitIdx)} y2={h - padB} stroke="rgba(168,85,247,0.45)" strokeDasharray="4 3" />
      )}
      {bandPolygon && <path d={bandPolygon} fill="rgba(168,85,247,0.22)" />}
      {histPath && <path d={histPath} fill="none" stroke="#38bdf8" strokeWidth="2.4" />}
      {fcPath && <path d={fcPath} fill="none" stroke="#c084fc" strokeWidth="2.4" strokeDasharray="5 4" />}
      <text x={padL} y={h - 6} fill="#94a3b8" fontSize="9.5">{points[0]?.year}</text>
      {histPoints.length > 0 && (
        <text x={xAt(splitIdx) - 12} y={h - 6} fill="#38bdf8" fontSize="9.5" fontWeight="700">{histPoints[histPoints.length - 1]?.year}</text>
      )}
      <text x={w - padR - 26} y={h - 6} fill="#d8b4fe" fontSize="9.5" fontWeight="700">{points[points.length - 1]?.year}</text>
    </svg>
  );
}

/**
 * Sơ đồ SVG dòng chảy thay thế ngành kiểu Sankey minh họa quy luật bảo toàn chuyển dịch:
 * Ngành cũ suy giảm ===(% vốn & cơ chế)===> Ngành mới thay thế.
 * @param {{ transitions: Array<object> }} props
 */
function TransitionSankeySvg({ transitions }) {
  const top = (transitions || []).slice(0, 4);
  if (top.length === 0) return null;

  const h = top.length * 46 + 16;
  return (
    <svg viewBox={`0 0 416 ${h}`} style={{ width: '100%', height: h, display: 'block' }}>
      {top.map((t, idx) => {
        const y = 26 + idx * 46;
        const ribbonW = Math.max(4, Math.min(14, (t.capitalShiftPct || 60) / 7));
        return (
          <g key={t.id}>
            <rect x="4" y={y - 14} width="142" height="28" rx="6" fill="rgba(244,63,94,0.16)" stroke="rgba(244,63,94,0.45)" />
            <text x="10" y={y + 4} fill="#fda4af" fontSize="9.5" fontWeight="600">
              {t.fromIndustryName.length > 22 ? `${t.fromIndustryName.slice(0, 22)}…` : t.fromIndustryName}
            </text>

            <path
              d={`M 146 ${y} C 185 ${y}, 215 ${y}, 256 ${y}`}
              fill="none"
              stroke="rgba(56,189,248,0.42)"
              strokeWidth={ribbonW}
            />
            <text x="201" y={y - 6} textAnchor="middle" fill="#38bdf8" fontSize="9" fontWeight="700">
              {t.capitalShiftPct}% vốn
            </text>

            <rect x="258" y={y - 14} width="154" height="28" rx="6" fill="rgba(34,197,94,0.16)" stroke="rgba(34,197,94,0.45)" />
            <text x="264" y={y + 4} fill="#86efac" fontSize="9.5" fontWeight="600">
              {t.toIndustryName.length > 24 ? `${t.toIndustryName.slice(0, 24)}…` : t.toIndustryName}
            </text>
          </g>
        );
      })}
    </svg>
  );
}

/**
 * Ngăn kéo thông minh kính mờ gồm 5 tab chuyên sâu:
 * 1. Dịch vụ & Ngành (Service Impact Analyzer + 2-tier Sub-Industry list)
 * 2. Đầu tư & 10 năm (2-Axis Investment Advisor theo kinh tế thế giới + Dự báo 2027-2036)
 * 3. Chuyển đổi Ngành (Multi-region checkboxes + Time-range presets + SVG Sankey + Evidence Links)
 * 4. Kho Tri thức (Đọc hiểu Toàn văn hồ sơ + 6 Trụ cột + Nạp báo cáo toàn văn mới)
 * 5. Luồng DB & WB (World Bank Sync + Server Flow Manager + ScanJobLogs)
 */
export default function IntelligenceDrawer({
  isOpen,
  onToggleOpen,
  activeTab,
  onTabChange,
  selectedGeo,
  year,
  activeSector,
  activeSubIndustry,
  scenario,
  analysis,
  forecast,
  investmentAdvice,
  transitions,
  transitionFilters,
  onTransitionFiltersChange,
  dossierResponse,
  knowledgeFilters,
  onKnowledgeFiltersChange,
  events,
  flows,
  allNodes,
  sectors,
  subIndustries,
  scannerLogs,
  scannerStatus,
  busyAction,
  onSyncWorldBank,
  onRecomputeForecast,
  onAddFlowEdge,
  onReloadKnowledgePacks,
  onAnalyzeFullText
}) {
  const [flowForm, setFlowForm] = useState({
    sourceGeoCode: 'VN-HN',
    targetGeoCode: 'VN-HN-CG-DV',
    sectorCode: 'SERVICES',
    subIndustryCode: 'AI_AUTOMATION',
    flowIntensity: 92,
    volumeBillionUsd: 18.5,
    growthRatePct: 11.2,
    directionLabel: 'Hà Nội -> P. Dịch Vọng (Luồng Tùy chỉnh)',
    narrative: 'Luồng dịch chuyển vốn và dịch vụ số được lưu trực tiếp vào DB server.'
  });

  const [docForm, setDocForm] = useState({
    title: '',
    domainPillar: 'Công nghệ & AI',
    evidenceSource: 'Báo cáo Chuyên đề',
    evidenceUrl: 'https://www.worldbank.org/en/country/vietnam',
    geoCode: 'VN',
    year: 2026,
    content: ''
  });

  const handleCsvExport = () => {
    if (!forecast?.points?.length) return;
    const header = 'Year,IsForecast,IndexValue,P10,P50,P90,GrowthRatePct,GdpBillionUsd\n';
    const rows = forecast.points
      .map((p) => `${p.year},${p.isForecast},${p.indexValue},${p.p10},${p.p50},${p.p90},${p.growthRatePct},${p.gdpBillionUsd}`)
      .join('\n');
    const blob = new Blob([header + rows], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `macroflow_${forecast.geoCode}_${forecast.sectorCode}_${forecast.scenario}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  const handleSubmitFlow = async (e) => {
    e.preventDefault();
    await onAddFlowEdge({
      ...flowForm,
      year,
      flowIntensity: Number(flowForm.flowIntensity),
      volumeBillionUsd: Number(flowForm.volumeBillionUsd),
      growthRatePct: Number(flowForm.growthRatePct)
    });
  };

  const handleSubmitFullText = async (e) => {
    e.preventDefault();
    if (!docForm.content.trim()) return;
    await onAnalyzeFullText({
      ...docForm,
      year: Number(docForm.year)
    });
    setDocForm((prev) => ({ ...prev, title: '', content: '' }));
  };

  const toggleGeoCheckbox = (code) => {
    const current = transitionFilters.geoCodes || [];
    const next = current.includes(code)
      ? current.filter((c) => c !== code)
      : [...current, code];
    onTransitionFiltersChange({ ...transitionFilters, geoCodes: next });
  };

  const health = analysis?.serviceHealthScore ?? 0;
  const gaugeAngle = Math.min(100, Math.max(0, health));

  const visibleSubIndustries =
    activeSubIndustry !== 'ALL'
      ? subIndustries.filter((s) => s.code === activeSubIndustry)
      : activeSector !== 'ALL'
      ? subIndustries.filter((s) => s.sectorCode === activeSector)
      : subIndustries.slice(0, 8);

  return (
    <>
      {!isOpen && (
        <button
          type="button"
          data-testid="drawer-open-btn"
          className="pill-btn primary drawer-toggle-pill"
          onClick={onToggleOpen}
        >
          ☰ Mở Bảng Phân tích
        </button>
      )}

      <aside
        className={`intel-drawer glass-panel ${isOpen ? '' : 'collapsed'}`}
        data-testid="intel-drawer"
      >
        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            padding: '10px 12px 6px',
            borderBottom: '1px solid rgba(148,163,184,0.12)'
          }}
        >
          <div>
            <div style={{ fontSize: 13, fontWeight: 700, color: '#f8fafc' }} data-testid="selected-geo-name">
              {selectedGeo?.name || 'Việt Nam'}
            </div>
            <div style={{ fontSize: 11, color: '#94a3b8' }}>
              Mã: {selectedGeo?.code || 'VN'} · Mốc: {formatDisplayYear(year)}
            </div>
          </div>
          <button
            type="button"
            className="pill-btn"
            style={{ padding: '4px 9px', fontSize: 11 }}
            onClick={onToggleOpen}
          >
            Thu gọn ✕
          </button>
        </div>

        <div className="drawer-tabs">
          <button type="button" data-testid="tab-services" className={`drawer-tab ${activeTab === 'services' ? 'active' : ''}`} onClick={() => onTabChange('services')} title="Dịch vụ & Ngành">
            1. Dịch vụ
          </button>
          <button type="button" data-testid="tab-investment" className={`drawer-tab ${activeTab === 'investment' ? 'active' : ''}`} onClick={() => onTabChange('investment')} title="Đầu tư & Dự báo 10 năm">
            2. Đầu tư 10Y
          </button>
          <button type="button" data-testid="tab-transitions" className={`drawer-tab ${activeTab === 'transitions' ? 'active' : ''}`} onClick={() => onTabChange('transitions')} title="Chuyển đổi Ngành">
            3. Chuyển đổi
          </button>
          <button type="button" data-testid="tab-knowledge" className={`drawer-tab ${activeTab === 'knowledge' ? 'active' : ''}`} onClick={() => onTabChange('knowledge')} title="Kho Tri thức Đọc hiểu Toàn văn">
            4. Tri thức
          </button>
          <button type="button" data-testid="tab-scanner" className={`drawer-tab ${activeTab === 'scanner' ? 'active' : ''}`} onClick={() => onTabChange('scanner')} title="Luồng DB & World Bank">
            5. Luồng DB
          </button>
        </div>

        <div className="drawer-body">
          {/* TAB 1: DỊCH VỤ & PHÂN NGÀNH CỤ THỂ */}
          {activeTab === 'services' && (
            <>
              <div className="card-box" data-testid="service-health-card">
                <div className="card-title">
                  <span>Sức khỏe Ngành Dịch vụ</span>
                  <span style={{ color: '#38bdf8' }}>{health.toFixed(1)} / 100</span>
                </div>

                <div style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
                  <svg viewBox="0 0 120 70" style={{ width: 112, height: 66, flexShrink: 0 }}>
                    <path d="M 12 60 A 48 48 0 0 1 108 60" fill="none" stroke="rgba(148,163,184,0.2)" strokeWidth="10" strokeLinecap="round" />
                    <path d="M 12 60 A 48 48 0 0 1 108 60" fill="none" stroke="#38bdf8" strokeWidth="10" strokeLinecap="round" strokeDasharray={`${(gaugeAngle / 100) * 150.8} 150.8`} />
                    <text x="60" y="54" textAnchor="middle" fill="#f8fafc" fontSize="18" fontWeight="800">{health.toFixed(0)}</text>
                  </svg>

                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8, flex: 1 }}>
                    <div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8' }}>Tăng trưởng YoY</div>
                      <div style={{ fontSize: 14, fontWeight: 700, color: (analysis?.serviceYoYGrowthPct ?? 0) >= 0 ? '#4ade80' : '#f87171' }}>
                        {(analysis?.serviceYoYGrowthPct ?? 0) >= 0 ? '+' : ''}{(analysis?.serviceYoYGrowthPct ?? 0).toFixed(2)}%
                      </div>
                    </div>
                    <div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8' }}>Quy mô Dịch vụ</div>
                      <div style={{ fontSize: 14, fontWeight: 700, color: '#f8fafc' }}>${(analysis?.serviceGdpBillionUsd ?? 0).toFixed(1)}B</div>
                    </div>
                    <div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8' }}>Tỷ trọng LĐ</div>
                      <div style={{ fontSize: 13, fontWeight: 600, color: '#cbd5e1' }}>{(analysis?.serviceEmploymentSharePct ?? 0).toFixed(1)}%</div>
                    </div>
                    <div>
                      <div style={{ fontSize: 10.5, color: '#94a3b8' }}>Dân số vùng</div>
                      <div style={{ fontSize: 13, fontWeight: 600, color: '#cbd5e1' }}>
                        {selectedGeo?.population ? `${(selectedGeo.population / 1_000_000).toFixed(2)}M` : '—'}
                      </div>
                    </div>
                  </div>
                </div>

                <p style={{ fontSize: 12, lineHeight: 1.5, color: '#cbd5e1', margin: '10px 0 0' }} data-testid="service-narrative">
                  {analysis?.executiveNarrative || 'Đang tổng hợp phân tích liên ngành...'}
                </p>
              </div>

              <div className="card-box">
                <div className="card-title">
                  <span>Tác động từ 7 nhóm ngành lên Dịch vụ</span>
                  <span style={{ color: '#94a3b8', fontSize: 10 }}>Co giãn truyền dẫn</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                  {(analysis?.crossSectorElasticity || []).map((item) => (
                    <div key={item.sectorCode}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 11.5, marginBottom: 3 }}>
                        <span style={{ color: '#e2e8f0', fontWeight: 600 }}>{item.sectorName}</span>
                        <span style={{ color: item.growthRatePct >= 0 ? '#4ade80' : '#f87171' }}>
                          {item.contributionScore.toFixed(1)}đ ({item.growthRatePct >= 0 ? '+' : ''}{item.growthRatePct.toFixed(1)}%)
                        </span>
                      </div>
                      <div style={{ height: 6, background: 'rgba(148,163,184,0.14)', borderRadius: 99, overflow: 'hidden' }}>
                        <div style={{ width: `${Math.min(100, item.contributionScore * 4)}%`, height: '100%', background: item.colorHex, borderRadius: 99 }} />
                      </div>
                    </div>
                  ))}
                </div>
              </div>

              <div className="card-box">
                <div className="card-title">
                  <span>Phân ngành cụ thể đang lọc ({visibleSubIndustries.length})</span>
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  {visibleSubIndustries.map((sub) => (
                    <div key={sub.code} style={{ padding: '6px 8px', borderRadius: 8, background: 'rgba(6,11,20,0.55)', border: '1px solid rgba(148,163,184,0.12)', fontSize: 11 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, color: '#e2e8f0' }}>
                        <span>{sub.name}</span>
                        <span style={{ color: '#38bdf8' }}>{sub.maturityStage} · Biên {sub.avgMarginPct}%</span>
                      </div>
                      <div style={{ color: '#94a3b8', marginTop: 2 }}>{sub.description}</div>
                    </div>
                  ))}
                </div>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Cột mốc vĩ mô quanh năm {formatDisplayYear(year)}</span></div>
                <ul style={{ margin: 0, paddingLeft: 16, fontSize: 11.5, color: '#cbd5e1' }}>
                  {(events || []).slice(0, 4).map((ev) => (
                    <li key={ev.id} style={{ marginBottom: 4 }}>
                      <span style={{ color: '#fbbf24', fontWeight: 700 }}>{formatDisplayYear(ev.year)}:</span> {ev.title}
                    </li>
                  ))}
                </ul>
              </div>
            </>
          )}

          {/* TAB 2: CỐ VẤN ĐẦU TƯ & DỰ BÁO 10 NĂM (THEO KINH TẾ THẾ GIỚI) */}
          {activeTab === 'investment' && (
            <>
              <div className="card-box" data-testid="investment-advisor-card">
                <div className="card-title">
                  <span>Cố vấn Đầu tư & Quỹ đạo Thế giới</span>
                  <span style={{ color: '#4ade80' }}>{investmentAdvice?.topInvest?.length || 0} ưu tiên</span>
                </div>
                <p style={{ fontSize: 11.5, color: '#cbd5e1', margin: '0 0 8px' }}>
                  {investmentAdvice?.policyFocusSummary}
                </p>

                <div style={{ fontSize: 11, fontWeight: 700, color: '#86efac', marginBottom: 5 }}>
                  ▲ NÊN ĐẦU TƯ (Hưởng lợi cộng hưởng & xu thế dài hạn)
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 5, marginBottom: 10 }}>
                  {(investmentAdvice?.topInvest || []).slice(0, 6).map((item) => (
                    <div key={item.subIndustryCode} style={{ padding: '6px 8px', borderRadius: 8, background: 'rgba(34,197,94,0.1)', border: '1px solid rgba(34,197,94,0.28)', fontSize: 11 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, color: '#f8fafc' }}>
                        <span>{item.subIndustryName}</span>
                        <span style={{ color: '#4ade80' }}>{item.investmentScore}đ · Toàn cầu {item.globalTrajectoryScore}đ</span>
                      </div>
                      <div style={{ color: '#cbd5e1', marginTop: 2 }}>{item.rationale}</div>
                    </div>
                  ))}
                </div>

                <div style={{ fontSize: 11, fontWeight: 700, color: '#38bdf8', marginBottom: 5 }}>
                  ◎ THEO DÕI TOÀN CẦU / CHỌN LỌC (Không đóng khung theo độ trễ luật cục bộ)
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 5, marginBottom: 10 }} data-testid="investment-watchlist">
                  {(investmentAdvice?.watchList || []).slice(0, 5).map((item) => (
                    <div key={item.subIndustryCode} style={{ padding: '6px 8px', borderRadius: 8, background: 'rgba(56,189,248,0.1)', border: '1px solid rgba(56,189,248,0.3)', fontSize: 11 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, color: '#e0f2fe' }}>
                        <span>{item.subIndustryName}</span>
                        <span style={{ color: '#38bdf8' }}>{item.recommendation} · TG {item.globalTrajectoryScore}đ</span>
                      </div>
                      <div style={{ color: '#94a3b8', marginTop: 2 }}>{item.localMaturityNote}</div>
                      <div style={{ color: '#cbd5e1', marginTop: 2 }}>{item.rationale}</div>
                    </div>
                  ))}
                </div>

                {(investmentAdvice?.avoidList || []).length > 0 && (
                  <>
                    <div style={{ fontSize: 11, fontWeight: 700, color: '#fda4af', marginBottom: 5 }}>
                      ▼ CẦN CHUYỂN ĐỔI (Suy giảm biên lợi nhuận / Tự động hóa thay thế)
                    </div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 5, marginBottom: 10 }}>
                      {investmentAdvice.avoidList.map((item) => (
                        <div key={item.subIndustryCode} style={{ padding: '6px 8px', borderRadius: 8, background: 'rgba(244,63,94,0.1)', border: '1px solid rgba(244,63,94,0.3)', fontSize: 11 }}>
                          <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, color: '#fecdd3' }}>
                            <span>{item.subIndustryName}</span>
                            <span>{item.recommendation} ({item.investmentScore}đ)</span>
                          </div>
                          <div style={{ color: '#cbd5e1', marginTop: 2 }}>{item.rationale}</div>
                        </div>
                      ))}
                    </div>
                  </>
                )}

                <div style={{ padding: 8, borderRadius: 8, background: 'rgba(6,11,20,0.65)', fontSize: 11, color: '#cbd5e1' }}>
                  <div style={{ marginBottom: 4 }}><strong style={{ color: '#fbbf24' }}>Lộ trình 1–3 năm:</strong> {investmentAdvice?.roadmap1To3Years}</div>
                  <div><strong style={{ color: '#c084fc' }}>Lộ trình 3–10 năm:</strong> {investmentAdvice?.roadmap3To10Years}</div>
                </div>
              </div>

              <div className="card-box" data-testid="forecast-chart-card">
                <div className="card-title">
                  <span>Dự báo 10 năm (2027–2036)</span>
                  <span style={{ color: '#d8b4fe' }}>CAGR: {(forecast?.forecastCagrPct ?? 0).toFixed(2)}%/năm</span>
                </div>
                <div style={{ fontSize: 11.5, color: '#94a3b8', marginBottom: 6 }}>
                  Ngành: <strong style={{ color: '#f8fafc' }}>{forecast?.sectorName || activeSector}</strong> · Kịch bản: <strong style={{ color: '#d8b4fe' }}>{scenario.toUpperCase()}</strong>
                </div>
                <ForecastSvgChart points={forecast?.points || []} />
                <div style={{ display: 'flex', gap: 8, marginTop: 8 }}>
                  <button type="button" data-testid="recompute-forecast-btn" className="pill-btn primary" disabled={busyAction === 'recompute'} onClick={onRecomputeForecast}>
                    {busyAction === 'recompute' ? 'Đang tính...' : '↻ Tính lại & Lưu DB'}
                  </button>
                  <button type="button" className="pill-btn" onClick={handleCsvExport}>⬇ Xuất CSV</button>
                </div>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Bảng dự báo 2027 – 2036 (P10 / P50 / P90)</span></div>
                <table className="data-table" data-testid="forecast-table">
                  <thead>
                    <tr><th>Năm</th><th>P10</th><th>P50</th><th>P90</th><th>Tăng trưởng</th></tr>
                  </thead>
                  <tbody>
                    {(forecast?.points || []).filter((p) => p.isForecast).map((p) => (
                      <tr key={p.year}>
                        <td style={{ fontWeight: 700, color: '#d8b4fe' }}>{p.year}</td>
                        <td>{p.p10.toFixed(1)}</td>
                        <td style={{ fontWeight: 700, color: '#f8fafc' }}>{p.p50.toFixed(1)}</td>
                        <td>{p.p90.toFixed(1)}</td>
                        <td style={{ color: p.growthRatePct >= 0 ? '#4ade80' : '#f87171' }}>
                          {p.growthRatePct >= 0 ? '+' : ''}{p.growthRatePct.toFixed(2)}%
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          )}

          {/* TAB 3: CHUYỂN ĐỔI NGÀNH (MULTI-REGION CHECKBOX + TIME RANGE + BẰNG CHỨNG) */}
          {activeTab === 'transitions' && (
            <>
              <div className="card-box" data-testid="transition-filter-box">
                <div className="card-title">
                  <span>Bộ lọc Khu vực & Thời gian (Checkbox)</span>
                  <span style={{ color: '#38bdf8' }}>{transitions.length} dịch chuyển</span>
                </div>

                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, marginBottom: 8 }}>
                  {TRANSITION_REGIONS.map((r) => {
                    const checked = (transitionFilters.geoCodes || []).includes(r.code);
                    return (
                      <label
                        key={r.code}
                        data-testid={`geo-checkbox-${r.code}`}
                        style={{
                          display: 'inline-flex',
                          alignItems: 'center',
                          gap: 4,
                          padding: '4px 8px',
                          borderRadius: 8,
                          fontSize: 11,
                          cursor: 'pointer',
                          background: checked ? 'rgba(56,189,248,0.2)' : 'rgba(15,23,42,0.7)',
                          border: `1px solid ${checked ? '#38bdf8' : 'rgba(148,163,184,0.22)'}`,
                          color: checked ? '#fff' : '#cbd5e1'
                        }}
                      >
                        <input
                          type="checkbox"
                          checked={checked}
                          onChange={() => toggleGeoCheckbox(r.code)}
                          style={{ accentColor: '#38bdf8' }}
                        />
                        {r.label}
                      </label>
                    );
                  })}
                </div>

                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5, marginBottom: 8 }}>
                  {TIME_PRESETS.map((p) => {
                    const active = transitionFilters.fromYear === p.from && transitionFilters.toYear === p.to;
                    return (
                      <button
                        key={p.label}
                        type="button"
                        data-testid={`time-preset-${p.from}-${p.to}`}
                        className={`era-btn ${active ? 'active' : ''}`}
                        onClick={() => onTransitionFiltersChange({ ...transitionFilters, fromYear: p.from, toYear: p.to })}
                      >
                        {p.label}
                      </button>
                    );
                  })}
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                  <div>
                    <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Từ năm</label>
                    <input
                      type="number"
                      className="atlas-input"
                      data-testid="transition-from-year"
                      value={transitionFilters.fromYear}
                      onChange={(e) => onTransitionFiltersChange({ ...transitionFilters, fromYear: Number(e.target.value) })}
                    />
                  </div>
                  <div>
                    <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Đến năm</label>
                    <input
                      type="number"
                      className="atlas-input"
                      data-testid="transition-to-year"
                      value={transitionFilters.toYear}
                      onChange={(e) => onTransitionFiltersChange({ ...transitionFilters, toYear: Number(e.target.value) })}
                    />
                  </div>
                </div>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Sơ đồ Thay thế Ngành (Bảo toàn Dòng vốn)</span></div>
                <TransitionSankeySvg transitions={transitions} />
              </div>

              <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }} data-testid="transitions-list">
                {transitions.map((t) => (
                  <div key={t.id} className="card-box" style={{ padding: 10 }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 4 }}>
                      <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.16)', color: '#38bdf8' }}>
                        {t.geoCode} · {formatDisplayYear(t.fromYear)} → {formatDisplayYear(t.toYear)}
                      </span>
                      <span style={{ fontSize: 10.5, color: '#fbbf24', fontWeight: 700 }}>{t.substitutionType}</span>
                    </div>
                    <div style={{ fontSize: 12, fontWeight: 700, color: '#f8fafc', marginBottom: 4 }}>
                      <span style={{ color: '#fda4af' }}>{t.fromIndustryName}</span>
                      <span style={{ color: '#94a3b8' }}> ➔ </span>
                      <span style={{ color: '#86efac' }}>{t.toIndustryName}</span>
                    </div>
                    <p style={{ fontSize: 11.5, color: '#cbd5e1', margin: '0 0 5px', lineHeight: 1.45 }}>{t.mechanism}</p>
                    {t.modernAnalog && (
                      <div style={{ fontSize: 11, color: '#e9d5ff', background: 'rgba(168,85,247,0.12)', border: '1px solid rgba(168,85,247,0.28)', borderRadius: 7, padding: '4px 7px', marginBottom: 6 }}>
                        <strong>Nhịp lặp 2026–2036:</strong> {t.modernAnalog}
                      </div>
                    )}
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: 11 }}>
                      <span style={{ color: '#94a3b8' }}>Vốn dịch chuyển: <strong style={{ color: '#4ade80' }}>{t.capitalShiftPct}%</strong> · LĐ: {t.workforceShiftPct}%</span>
                      <a
                        href={t.evidenceUrl}
                        target="_blank"
                        rel="noopener noreferrer"
                        data-testid={`transition-evidence-${t.id}`}
                        style={{ color: '#38bdf8', fontWeight: 700, textDecoration: 'none' }}
                      >
                        Bằng chứng ({t.evidenceTitle.slice(0, 22)}) ↗
                      </a>
                    </div>
                  </div>
                ))}
              </div>
            </>
          )}

          {/* TAB 4: KHO TRI THỨC KINH TẾ (ĐỌC HIỂU TOÀN VĂN) */}
          {activeTab === 'knowledge' && (
            <>
              <div className="card-box" data-testid="knowledge-comprehension-box">
                <div className="card-title">
                  <span>Kho Tri thức Kinh tế (Đọc hiểu Toàn văn)</span>
                  <span style={{ color: '#38bdf8' }}>{dossierResponse?.totalDossiers || 0} hồ sơ</span>
                </div>

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6, marginBottom: 8 }}>
                  <select
                    data-testid="pillar-filter-select"
                    className="atlas-select"
                    value={knowledgeFilters.pillar}
                    onChange={(e) => onKnowledgeFiltersChange({ ...knowledgeFilters, pillar: e.target.value })}
                  >
                    <option value="ALL">— Tất cả 6 Trụ cột —</option>
                    {(dossierResponse?.availablePillars || []).map((p) => (
                      <option key={p} value={p}>{p}</option>
                    ))}
                  </select>
                  <input
                    data-testid="dossier-search-input"
                    className="atlas-input"
                    placeholder="Tìm ngữ nghĩa toàn văn..."
                    value={knowledgeFilters.query}
                    onChange={(e) => onKnowledgeFiltersChange({ ...knowledgeFilters, query: e.target.value })}
                  />
                </div>

                <button
                  type="button"
                  data-testid="reload-packs-btn"
                  className="pill-btn"
                  disabled={busyAction === 'reloadPacks'}
                  onClick={onReloadKnowledgePacks}
                >
                  {busyAction === 'reloadPacks' ? 'Đang nạp gói JSON...' : '↻ Nạp lại gói KnowledgeBase/*.json'}
                </button>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Hồ sơ Phân tích Toàn văn</span></div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }} data-testid="dossiers-list">
                  {(dossierResponse?.dossiers || []).map((doc) => (
                    <div key={doc.id} style={{ padding: 9, borderRadius: 10, background: 'rgba(6,11,20,0.65)', border: '1px solid rgba(148,163,184,0.16)', fontSize: 11.5 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 4 }}>
                        <span className="badge-tag" style={{ background: 'rgba(168,85,247,0.2)', color: '#e9d5ff' }}>{doc.domainPillar}</span>
                        <span style={{ color: '#94a3b8', fontSize: 10.5 }}>{doc.geoCode} · {doc.yearRange}</span>
                      </div>
                      <div style={{ fontWeight: 700, color: '#f8fafc', marginBottom: 4 }}>{doc.title}</div>
                      <p style={{ color: '#cbd5e1', margin: '0 0 6px', lineHeight: 1.45 }}>{doc.fullNarrative}</p>
                      <div style={{ fontSize: 11, color: '#94a3b8', marginBottom: 3 }}>
                        <strong style={{ color: '#38bdf8' }}>Động lực cầu:</strong> {doc.demandDrivers}
                      </div>
                      <div style={{ fontSize: 11, color: '#94a3b8', marginBottom: 3 }}>
                        <strong style={{ color: '#fbbf24' }}>Dòng vốn:</strong> {doc.capitalFlowMechanism}
                      </div>
                      <div style={{ fontSize: 11, color: '#86efac', marginBottom: 5 }}>
                        <strong>Cơ hội mới:</strong> {doc.emergingOpportunities}
                      </div>
                      <a href={doc.evidenceUrl} target="_blank" rel="noopener noreferrer" style={{ color: '#38bdf8', fontWeight: 700, fontSize: 11, textDecoration: 'none' }}>
                        Nguồn: {doc.evidenceSource} ↗
                      </a>
                    </div>
                  ))}
                </div>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Nạp & Đọc hiểu Toàn văn Báo cáo Mới</span></div>
                <form onSubmit={handleSubmitFullText} style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                  <input
                    className="atlas-input"
                    data-testid="fulltext-title-input"
                    placeholder="Tiêu đề báo cáo / bài phân tích..."
                    value={docForm.title}
                    onChange={(e) => setDocForm({ ...docForm, title: e.target.value })}
                  />
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                    <input
                      className="atlas-input"
                      placeholder="URL bằng chứng..."
                      value={docForm.evidenceUrl}
                      onChange={(e) => setDocForm({ ...docForm, evidenceUrl: e.target.value })}
                    />
                    <input
                      className="atlas-input"
                      type="number"
                      value={docForm.year}
                      onChange={(e) => setDocForm({ ...docForm, year: e.target.value })}
                    />
                  </div>
                  <textarea
                    className="atlas-input"
                    data-testid="fulltext-content-input"
                    rows={3}
                    placeholder="Dán toàn văn phân tích kinh tế (hệ thống đọc hiểu toàn văn không giới hạn từ khóa)..."
                    value={docForm.content}
                    onChange={(e) => setDocForm({ ...docForm, content: e.target.value })}
                    required
                  />
                  <button type="submit" data-testid="fulltext-submit-btn" className="pill-btn primary" disabled={busyAction === 'analyzeText'}>
                    {busyAction === 'analyzeText' ? 'Đang đọc hiểu & lưu...' : '+ Đọc hiểu Toàn văn & Lưu Hồ sơ'}
                  </button>
                </form>
              </div>
            </>
          )}

          {/* TAB 5: LUỒNG DB SERVER & WORLD BANK */}
          {activeTab === 'scanner' && (
            <>
              <div className="card-box">
                <div className="card-title">
                  <span>Bộ quét Tri thức Thế giới (World Bank API)</span>
                </div>
                <div
                  data-testid="scanner-autoscan-badge"
                  className={`autoscan-pill ${scannerStatus?.autoScanEnabled === false ? 'paused' : ''}`}
                  style={{ marginBottom: 8, cursor: 'default' }}
                >
                  <span
                    className="autoscan-dot"
                    style={scannerStatus?.autoScanEnabled === false ? { background: '#94a3b8', boxShadow: 'none' } : undefined}
                  />
                  <span>
                    Tự động quét World Bank API:{' '}
                    {scannerStatus?.autoScanEnabled === false
                      ? 'Tắt'
                      : `Bật · ${scannerStatus?.intervalHours || 6}h/lần`}
                  </span>
                </div>
                {scannerStatus && (
                  <div style={{ fontSize: 11, color: '#cbd5e1', marginBottom: 8, lineHeight: 1.5 }}>
                    <div>
                      Lần quét gần nhất:{' '}
                      <strong>
                        {scannerStatus.lastRunAt
                          ? new Date(scannerStatus.lastRunAt).toLocaleString('vi-VN')
                          : 'Chờ chu kỳ đầu (~20s)'}
                      </strong>
                      {' · '}Cập nhật: <strong>{scannerStatus.lastRecordsUpdated ?? 0}</strong> bản ghi
                    </div>
                    <div>
                      Tổng lượt quét: <strong>{scannerStatus.totalScans ?? 0}</strong>
                      {scannerStatus.nextRunAt && (
                        <>
                          {' · '}Kế tiếp:{' '}
                          <strong>{new Date(scannerStatus.nextRunAt).toLocaleString('vi-VN')}</strong>
                        </>
                      )}
                    </div>
                  </div>
                )}
                <p style={{ fontSize: 11.5, color: '#94a3b8', marginTop: 0 }}>
                  Quét chỉ số tăng trưởng GDP & cơ cấu dịch vụ từ World Bank Open Data API v2, tự động hiệu chuẩn và tính lại dự báo 2027–2036.
                </p>
                <button type="button" data-testid="sync-worldbank-btn" className="pill-btn primary" disabled={busyAction === 'sync'} onClick={onSyncWorldBank}>
                  {busyAction === 'sync' ? 'Đang quét dữ liệu...' : '⟳ Quét & Đồng bộ World Bank ngay'}
                </button>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Thêm Luồng Mới Vào DB Server</span></div>
                <form onSubmit={handleSubmitFlow} style={{ display: 'flex', flexDirection: 'column', gap: 7 }}>
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                    <div>
                      <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Nguồn</label>
                      <select className="atlas-select" data-testid="flow-src-select" value={flowForm.sourceGeoCode} onChange={(e) => setFlowForm({ ...flowForm, sourceGeoCode: e.target.value })}>
                        {allNodes.map((n) => (<option key={`src-${n.code}`} value={n.code}>{n.name} ({n.code})</option>))}
                      </select>
                    </div>
                    <div>
                      <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Đích</label>
                      <select className="atlas-select" data-testid="flow-tgt-select" value={flowForm.targetGeoCode} onChange={(e) => setFlowForm({ ...flowForm, targetGeoCode: e.target.value })}>
                        {allNodes.map((n) => (<option key={`tgt-${n.code}`} value={n.code}>{n.name} ({n.code})</option>))}
                      </select>
                    </div>
                  </div>
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 6 }}>
                    <div>
                      <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Ngành</label>
                      <select className="atlas-select" value={flowForm.sectorCode} onChange={(e) => setFlowForm({ ...flowForm, sectorCode: e.target.value })}>
                        {sectors.map((s) => (<option key={s.code} value={s.code}>{s.code}</option>))}
                      </select>
                    </div>
                    <div>
                      <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Cường độ</label>
                      <input className="atlas-input" type="number" min="1" max="100" value={flowForm.flowIntensity} onChange={(e) => setFlowForm({ ...flowForm, flowIntensity: e.target.value })} />
                    </div>
                    <div>
                      <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Quy mô ($B)</label>
                      <input className="atlas-input" type="number" step="0.1" value={flowForm.volumeBillionUsd} onChange={(e) => setFlowForm({ ...flowForm, volumeBillionUsd: e.target.value })} />
                    </div>
                  </div>
                  <div>
                    <label style={{ fontSize: 10.5, color: '#94a3b8' }}>Nhãn hướng dòng chảy</label>
                    <input className="atlas-input" data-testid="flow-label-input" value={flowForm.directionLabel} onChange={(e) => setFlowForm({ ...flowForm, directionLabel: e.target.value })} required />
                  </div>
                  <button type="submit" data-testid="flow-submit-btn" className="pill-btn primary" disabled={busyAction === 'addFlow'}>
                    {busyAction === 'addFlow' ? 'Đang lưu...' : '+ Lưu Luồng Lên Server DB'}
                  </button>
                </form>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Các luồng đang hiển thị ({flows.length})</span></div>
                <table className="data-table" data-testid="server-flows-table">
                  <thead><tr><th>Tuyến dòng chảy</th><th>Ngành</th><th>Cường độ</th></tr></thead>
                  <tbody>
                    {flows.slice(0, 12).map((f) => (
                      <tr key={f.id}>
                        <td title={f.narrative}>{f.directionLabel}</td>
                        <td style={{ color: '#38bdf8' }}>{f.sectorCode}</td>
                        <td>{f.flowIntensity}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="card-box">
                <div className="card-title"><span>Nhật ký Quét Tri thức</span></div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6, fontSize: 11 }}>
                  {(scannerLogs || []).slice(0, 5).map((log) => (
                    <div key={log.id} style={{ padding: '6px 8px', background: 'rgba(6,11,20,0.6)', borderRadius: 8, border: '1px solid rgba(148,163,184,0.12)' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700, gap: 6 }}>
                        <span style={{ color: '#e2e8f0' }}>{log.sourceName}</span>
                        <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                          {log.trigger && (
                            <span className="badge-tag" style={{ background: 'rgba(56,189,248,0.16)', color: '#7dd3fc' }}>
                              {log.trigger}
                            </span>
                          )}
                          <span style={{ color: log.status === 'Success' ? '#4ade80' : '#fbbf24' }}>{log.status}</span>
                        </span>
                      </div>
                      <div style={{ color: '#94a3b8', marginTop: 2 }}>{log.message}</div>
                    </div>
                  ))}
                </div>
              </div>
            </>
          )}
        </div>
      </aside>
    </>
  );
}
