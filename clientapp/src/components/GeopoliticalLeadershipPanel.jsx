import { useEffect, useMemo, useState } from 'react';
import {
  downloadMacroTableExport,
  fetchGeopoliticsCompare,
  fetchGeopoliticsOverview
} from '../api';
import { useVinaPageExport } from '../vinacore-ui';

const RIVALRY_PRESETS = [
  { id: 'US-CN', a: 'US', b: 'CN', label: '🇺🇸 Mỹ vs 🇨🇳 Trung Quốc' },
  { id: 'VN-IN', a: 'VN', b: 'IN', label: '🇻🇳 Việt Nam vs 🇮🇳 Ấn Độ' },
  { id: 'VN-ID', a: 'VN', b: 'ID', label: '🇻🇳 Việt Nam vs 🇮🇩 Indonesia' },
  { id: 'DE-RU', a: 'DE', b: 'RU', label: '🇪🇺 EU/Đức vs 🇷🇺 Nga' }
];

const SHORT_PILL_LABELS = {
  VN: '🇻🇳 Việt Nam',
  US: '🇺🇸 Hoa Kỳ',
  CN: '🇨🇳 Trung Quốc',
  IN: '🇮🇳 Ấn Độ',
  DE: '🇪🇺 EU/Đức',
  RU: '🇷🇺 Nga',
  JP: '🇯🇵 Nhật',
  KR: '🇰🇷 Hàn',
  TW: '🇹🇼 Đài Loan',
  ID: '🇮🇩 Indonesia',
  MX: '🇲🇽 Mexico',
  SG: '🇸🇬 Singapore',
  SA: '🇸🇦 Saudi Arabia',
  GB: '🇬🇧 Anh'
};

const COUNTRY_ORDER = ['VN', 'US', 'CN', 'IN', 'DE', 'RU', 'JP', 'KR', 'TW', 'ID', 'MX', 'SG', 'SA', 'GB'];

function normalizeMajorCode(code) {
  if (!code) return null;
  const upper = String(code).trim().toUpperCase();
  const base = upper.includes('-') ? upper.split('-')[0] : upper;
  if (base === 'EU' || base === 'FR' || base === 'NL') return 'DE';
  if (base === 'UK') return 'GB';
  if (base === 'AE') return 'SA';
  return COUNTRY_ORDER.includes(base) ? base : null;
}

function fmtSigned(val, suffix = '') {
  const n = Number(val || 0);
  const sign = n > 0 ? '+' : '';
  return `${sign}${Number.isInteger(n) ? n : n.toFixed(1)}${suffix}`;
}

/**
 * Bảng Phân tích Địa chính trị, Nguyên thủ Quốc gia, Đối thủ Chiến lược,
 * Điểm yếu 2026 -> Bù đắp 2027-2036 & Chỉ số Niềm tin Tương lai cho 14 nền kinh tế lớn.
 */
export default function GeopoliticalLeadershipPanel({
  year = 2036,
  onYearChange,
  selectedGeoCode = 'VN',
  onSelectGeo
}) {
  const effectiveYear = Math.max(2026, Math.min(2036, Number(year) || 2036));
  const [overview, setOverview] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [activeCountryCode, setActiveCountryCode] = useState(() => normalizeMajorCode(selectedGeoCode) || 'VN');
  const [comparePair, setComparePair] = useState({ a: 'US', b: 'CN' });
  const [compareOpen, setCompareOpen] = useState(true);
  const [comparison, setComparison] = useState(null);
  const [compareLoading, setCompareLoading] = useState(false);

  // Đồng bộ quốc gia đang chọn khi người dùng bấm chọn 1 trong 14 nước trên bản đồ
  useEffect(() => {
    const mapped = normalizeMajorCode(selectedGeoCode);
    if (mapped) {
      setActiveCountryCode(mapped);
    }
  }, [selectedGeoCode]);

  // Nạp tổng quan 14 nền kinh tế theo năm đang xem
  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError('');
    fetchGeopoliticsOverview(effectiveYear)
      .then((res) => {
        if (!cancelled) {
          setOverview(res);
          setLoading(false);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err?.message || 'Không thể tải dữ liệu Địa chính trị & Lãnh đạo.');
          setLoading(false);
        }
      });
    return () => {
      cancelled = true;
    };
  }, [effectiveYear]);

  // Nạp so sánh đối thủ trực diện
  useEffect(() => {
    if (!compareOpen) return;
    let cancelled = false;
    setCompareLoading(true);
    fetchGeopoliticsCompare(comparePair.a, comparePair.b, effectiveYear)
      .then((res) => {
        if (!cancelled) {
          setComparison(res);
          setCompareLoading(false);
        }
      })
      .catch(() => {
        if (!cancelled) setCompareLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [comparePair.a, comparePair.b, effectiveYear, compareOpen]);

  const orderedCountries = useMemo(() => {
    const list = overview?.countries || [];
    const byCode = new Map(list.map((c) => [c.geoCode, c]));
    return COUNTRY_ORDER.map((code) => byCode.get(code)).filter(Boolean);
  }, [overview]);

  const activeCountry = useMemo(() => {
    return (
      orderedCountries.find((c) => c.geoCode === activeCountryCode) ||
      orderedCountries[0] ||
      null
    );
  }, [orderedCountries, activeCountryCode]);

  // Kết nối xuất Excel / PDF chuẩn VinaCore cho bảng 14 nền kinh tế
  const exportConfig = useMemo(() => {
    const rows = orderedCountries.map((c) => [
      c.geoCode,
      c.countryNameVi,
      c.leaderName,
      c.leadershipStyleTag,
      `${c.futureConfidenceIndex2026} -> ${c.futureConfidenceIndex2036} (${fmtSigned(c.confidenceDelta2026To2036)})`,
      (c.rivalsAndStrategicFriction || []).map((r) => r.rivalNameVi).join(', '),
      (c.catchUpDrivers2027To2036 || [])[0]?.title || ''
    ]);
    return {
      title: `Địa chính trị, Nguyên thủ & Niềm tin Tương lai (${effectiveYear})`,
      onExportExcel: () =>
        downloadMacroTableExport('xlsx', {
          title: `Địa chính trị, Nguyên thủ & Niềm tin 14 Nền kinh tế (${effectiveYear})`,
          subtitle: overview?.globalMacroRegimeTitleVi || `Dự báo cấu trúc 2026 -> ${effectiveYear}`,
          fileName: `dia-chinh-tri-lanh-dao-${effectiveYear}.xlsx`,
          columns: ['Mã', 'Quốc gia', 'Nguyên thủ', 'Phong cách điều hành', 'Niềm tin 26->36', 'Đối thủ chính', 'Đòn bẩy bù đắp chủ lực'],
          rows
        }),
      onExportPdf: () =>
        downloadMacroTableExport('pdf', {
          title: `Địa chính trị & Lãnh đạo 14 Nền kinh tế (${effectiveYear})`,
          subtitle: overview?.modelFormulaVi || '',
          fileName: `dia-chinh-tri-lanh-dao-${effectiveYear}.pdf`,
          columns: ['Mã', 'Quốc gia', 'Nguyên thủ', 'Niềm tin 26->36', 'Đối thủ', 'Đòn bẩy bù đắp'],
          rows: rows.map((r) => [r[0], r[1], r[2], r[4], r[5], r[6]])
        })
    };
  }, [orderedCountries, effectiveYear, overview]);

  useVinaPageExport(exportConfig, [exportConfig]);

  const handleLaunchRivalCompare = (a, b) => {
    setComparePair({ a, b });
    setCompareOpen(true);
  };

  if (loading && !overview) {
    return (
      <div className="card-box geo-pol-card" data-testid="geopolitical-leadership-panel">
        <div style={{ fontSize: 12, color: '#94a3b8', padding: '12px 4px' }}>
          Đang tải hồ sơ 14 nguyên thủ, đối thủ &amp; cơ chế bù đắp {effectiveYear}...
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="card-box geo-pol-card" data-testid="geopolitical-leadership-panel">
        <div style={{ fontSize: 12, color: '#fda4af' }}>Lỗi: {error}</div>
      </div>
    );
  }

  const confDelta = activeCountry ? activeCountry.confidenceDelta2026To2036 : 0;

  return (
    <div className="geo-pol-stack" data-testid="geopolitical-leadership-panel">
      {/* 1. HEADER & GLOBAL REGIME */}
      <div className="card-box geo-pol-hero">
        <div className="geo-pol-kicker">
          🏛️ ĐỘNG CƠ ĐỊA CHÍNH TRỊ · NGUYÊN THỦ · BÙ ĐẮP ĐIỂM YẾU ({effectiveYear})
        </div>
        <h3 className="geo-pol-title" data-testid="geopolitics-regime-title">
          {overview?.globalMacroRegimeTitleVi || `Dự báo Cấu trúc Thế giới ${effectiveYear}`}
        </h3>
        <p className="geo-pol-desc">{overview?.globalMacroRegimeThesisVi}</p>

        <div className="geo-pol-formula-pill" data-testid="geopolitics-formula-pill">
          <strong>Công thức thực:</strong> {overview?.modelFormulaVi}
        </div>

        <div className="geo-pol-year-row">
          {[2026, 2031, 2036].map((y) => (
            <button
              key={y}
              type="button"
              data-testid={`geopol-year-${y}`}
              className={`service-year-btn ${effectiveYear === y ? 'active forecast' : ''}`}
              onClick={() => onYearChange && onYearChange(y)}
            >
              {y === 2026 ? 'Mốc 2026' : `Dự báo ${y}`}
            </button>
          ))}
        </div>
      </div>

      {/* 2. 14 MAJOR ECONOMIES SELECTOR PILLS */}
      <div className="card-box">
        <div className="card-title" style={{ marginBottom: 6 }}>
          <span>🌍 Chọn 14 Nền kinh tế Lớn</span>
          {activeCountry && onSelectGeo && (
            <button
              type="button"
              className="forecast-mini-btn accent"
              onClick={() => onSelectGeo(activeCountry.geoCode)}
              title={`Bay bản đồ tới ${activeCountry.countryNameVi}`}
            >
              🗺️ Bay tới {activeCountry.geoCode}
            </button>
          )}
        </div>
        <div className="geo-pol-country-pills" data-testid="geopolitics-country-pills">
          {orderedCountries.map((c) => {
            const isSel = c.geoCode === activeCountry?.geoCode;
            const d = c.confidenceDelta2026To2036;
            return (
              <button
                key={c.geoCode}
                type="button"
                data-testid={`geopol-country-pill-${c.geoCode}`}
                className={`geo-pol-pill ${isSel ? 'active' : ''}`}
                onClick={() => setActiveCountryCode(c.geoCode)}
              >
                <span>{SHORT_PILL_LABELS[c.geoCode] || `${c.flagEmoji} ${c.countryNameVi}`}</span>
                <span className={`geo-pol-pill-delta ${d >= 0 ? 'up' : 'down'}`}>
                  {fmtSigned(d)}
                </span>
              </button>
            );
          })}
        </div>
      </div>

      {/* 3. FOUR STRUCTURED ANALYSIS CARDS FOR SELECTED COUNTRY */}
      {activeCountry && (
        <>
          {/* CARD 1: LEADER & PERSONALITY/DOCTRINE */}
          <div className="card-box geo-pol-leader-card" data-testid="geopolitics-leader-card">
            <div className="geo-pol-card-head">
              <span className="geo-pol-card-icon">🏛️</span>
              <div style={{ minWidth: 0, flex: 1 }}>
                <div className="geo-pol-card-kicker">NGUYÊN THỦ &amp; TÍNH CÁCH ĐIỀU HÀNH</div>
                <div className="geo-pol-leader-name" data-testid="geopolitics-leader-name">
                  {activeCountry.flagEmoji} {activeCountry.leaderName}
                </div>
                <div className="geo-pol-leader-role">
                  {activeCountry.leaderRole} · {activeCountry.countryNameVi}
                </div>
              </div>
            </div>
            <div className="geo-pol-style-tag">{activeCountry.leadershipStyleTag}</div>
            <div className="geo-pol-term-box">
              <strong>Chu kỳ nhiệm kỳ:</strong> {activeCountry.termContext}
            </div>
            <p className="geo-pol-body-text">{activeCountry.personalityAndDoctrine}</p>
          </div>

          {/* CARD 2: FUTURE CONFIDENCE INDEX 2026 -> 2036 */}
          <div className="card-box geo-pol-confidence-card" data-testid="geopolitics-confidence-card">
            <div className="card-title" style={{ marginBottom: 6 }}>
              <span>📈 Niềm tin Tương lai (2026 ➔ 2036)</span>
              <span
                data-testid="geopolitics-confidence-delta"
                className={`service-delta-pill ${confDelta >= 0 ? 'up' : 'down'}`}
              >
                {confDelta >= 0 ? `▲ ${fmtSigned(confDelta)} điểm` : `▼ ${fmtSigned(confDelta)} điểm`}
              </span>
            </div>

            <div className="geo-pol-conf-bars">
              <div className="geo-pol-conf-row">
                <span className="geo-pol-conf-yr">2026</span>
                <div className="geo-pol-bar-track">
                  <div
                    className="geo-pol-bar-fill base"
                    style={{ width: `${activeCountry.futureConfidenceIndex2026}%` }}
                  />
                </div>
                <span className="geo-pol-conf-num">{activeCountry.futureConfidenceIndex2026}/100</span>
              </div>
              <div className="geo-pol-conf-row">
                <span className="geo-pol-conf-yr target">{effectiveYear === 2026 ? 2036 : effectiveYear}</span>
                <div className="geo-pol-bar-track">
                  <div
                    className={`geo-pol-bar-fill ${confDelta >= 0 ? 'up' : 'down'}`}
                    style={{
                      width: `${effectiveYear === 2026 ? activeCountry.futureConfidenceIndex2036 : activeCountry.futureConfidenceIndexAtYear}%`
                    }}
                  />
                </div>
                <span className={`geo-pol-conf-num ${confDelta >= 0 ? 'up' : 'down'}`}>
                  {effectiveYear === 2026 ? activeCountry.futureConfidenceIndex2036 : activeCountry.futureConfidenceIndexAtYear}/100
                </span>
              </div>
              {effectiveYear !== 2036 && effectiveYear !== 2026 && (
                <div className="geo-pol-conf-row">
                  <span className="geo-pol-conf-yr">2036</span>
                  <div className="geo-pol-bar-track">
                    <div
                      className={`geo-pol-bar-fill ${confDelta >= 0 ? 'up' : 'down'}`}
                      style={{ width: `${activeCountry.futureConfidenceIndex2036}%`, opacity: 0.72 }}
                    />
                  </div>
                  <span className="geo-pol-conf-num">{activeCountry.futureConfidenceIndex2036}/100</span>
                </div>
              )}
            </div>

            <p className="geo-pol-body-text" style={{ marginTop: 7 }}>
              {activeCountry.confidenceRationaleVi}
            </p>
          </div>

          {/* CARD 3: STRATEGIC RIVALS & FRICTION */}
          <div className="card-box" data-testid="geopolitics-rivals-card">
            <div className="card-title" style={{ marginBottom: 6 }}>
              <span>⚔️ Đối thủ Chiến lược &amp; Ma sát Cạnh tranh</span>
              <span className="badge-tag" style={{ background: 'rgba(244,63,94,0.18)', color: '#fda4af' }}>
                {activeCountry.rivalsAndStrategicFriction?.length || 0} đối thủ chính
              </span>
            </div>
            <div className="geo-pol-rival-list">
              {(activeCountry.rivalsAndStrategicFriction || []).map((rival, idx) => (
                <div key={`${rival.rivalGeoCode}-${idx}`} className="geo-pol-rival-item">
                  <div className="geo-pol-rival-top">
                    <strong style={{ color: '#f8fafc', fontSize: 11.5 }}>
                      vs {rival.rivalNameVi}
                    </strong>
                    <span className="geo-pol-intensity-badge">
                      Ma sát {rival.intensityScore}/100
                    </span>
                  </div>
                  <div className="geo-pol-rival-type">{rival.frictionType}</div>
                  <div className="geo-pol-rival-detail">
                    <strong>Đối thủ đang làm gì:</strong> {rival.rivalStrategyVi}
                  </div>
                  <div className="geo-pol-rival-impact">
                    <strong>Hệ quả dòng vốn:</strong> {rival.impactSummaryVi}
                  </div>
                  {COUNTRY_ORDER.includes(rival.rivalGeoCode) && (
                    <button
                      type="button"
                      className="geo-pol-inline-cmp-btn"
                      onClick={() => handleLaunchRivalCompare(activeCountry.geoCode, rival.rivalGeoCode)}
                    >
                      ⚔️ So sánh trực diện {activeCountry.geoCode} vs {rival.rivalGeoCode} →
                    </button>
                  )}
                </div>
              ))}
            </div>
          </div>

          {/* CARD 4: 2026 WEAKNESSES vs 2027-2036 CATCH-UP DRIVERS (2-COLUMN COMPARISON) */}
          <div className="card-box" data-testid="geopolitics-catchup-card">
            <div className="card-title" style={{ marginBottom: 6 }}>
              <span>🔧 Điểm yếu 2026 ➔ Cơ chế Bù đắp 2027–2036</span>
              <span className="badge-tag" style={{ background: 'rgba(16,185,129,0.18)', color: '#6ee7b7' }}>
                Hoàn thành {Math.round(activeCountry.catchUpRealizationPctAtYear || 0)}% ({effectiveYear})
              </span>
            </div>
            <div className="geo-pol-two-col">
              <div className="geo-pol-col weakness">
                <div className="geo-pol-col-head">⚠️ Hiện tại 2026 còn yếu gì?</div>
                {(activeCountry.current2026Weaknesses || []).map((w, i) => (
                  <div key={i} className="geo-pol-wc-item">
                    <div className="geo-pol-wc-title">
                      <span>{w.title}</span>
                      <span className="geo-pol-sev-pill">{w.severity}</span>
                    </div>
                    <p className="geo-pol-wc-desc">{w.detailVi}</p>
                  </div>
                ))}
              </div>
              <div className="geo-pol-col catchup">
                <div className="geo-pol-col-head">🚀 5–10 năm tới bù đắp bằng gì?</div>
                {(activeCountry.catchUpDrivers2027To2036 || []).map((d, i) => (
                  <div key={i} className="geo-pol-wc-item">
                    <div className="geo-pol-wc-title">
                      <span>{d.title}</span>
                      <span className="geo-pol-horizon-pill">{d.realizationHorizon}</span>
                    </div>
                    <div className="geo-pol-offset-bar-row">
                      <div className="geo-pol-bar-track" style={{ height: 5 }}>
                        <div className="geo-pol-bar-fill up" style={{ width: `${d.offsetPowerScore}%` }} />
                      </div>
                      <span>Lực bù {d.offsetPowerScore}%</span>
                    </div>
                    <p className="geo-pol-wc-desc">{d.detailVi}</p>
                  </div>
                ))}
              </div>
            </div>
            <div className="geo-pol-outlook-box">
              <strong>Tổng luận {activeCountry.countryNameVi} ({effectiveYear}):</strong> {activeCountry.macroOutlookSummaryVi}
            </div>
          </div>
        </>
      )}

      {/* 4. HEAD-TO-HEAD RIVALRY PRESETS & COMPARISON */}
      <div className="card-box geo-pol-compare-card" data-testid="geopolitics-rivalry-compare">
        <div className="card-title" style={{ marginBottom: 6 }}>
          <span>⚔️ So sánh Đối thủ Trực diện ({effectiveYear})</span>
          <button
            type="button"
            className="forecast-mini-btn"
            onClick={() => setCompareOpen((v) => !v)}
          >
            {compareOpen ? 'Thu gọn' : 'Mở rộng'}
          </button>
        </div>

        <div className="geo-pol-preset-row" data-testid="geopolitics-rivalry-presets">
          {RIVALRY_PRESETS.map((p) => {
            const isAct = comparePair.a === p.a && comparePair.b === p.b;
            return (
              <button
                key={p.id}
                type="button"
                data-testid={`rivalry-preset-${p.id}`}
                className={`geo-pol-preset-btn ${isAct ? 'active' : ''}`}
                onClick={() => handleLaunchRivalCompare(p.a, p.b)}
              >
                {p.label}
              </button>
            );
          })}
        </div>

        {compareOpen && (
          <div className="geo-pol-compare-body" data-testid="geopolitics-compare-result">
            {compareLoading && !comparison ? (
              <div style={{ fontSize: 11, color: '#94a3b8' }}>Đang đối chiếu cặp đối thủ...</div>
            ) : comparison ? (
              <>
                <div className="geo-pol-cmp-header">
                  <strong>
                    {comparison.countryA.flagEmoji} {comparison.countryA.countryNameVi} vs {comparison.countryB.flagEmoji} {comparison.countryB.countryNameVi}
                  </strong>
                  <span
                    className={`service-delta-pill ${(comparison.bilateralRelation.leaderFrictionImpactPct + comparison.bilateralRelation.tariffDragPct) >= 0 ? 'up' : 'down'}`}
                  >
                    {comparison.bilateralRelation.relationshipLabelVi}
                  </span>
                </div>

                <div className="geo-pol-cmp-metrics">
                  <div className="geo-pol-cmp-kpi">
                    <span>Ma sát Lãnh đạo</span>
                    <strong className={comparison.bilateralRelation.leaderFrictionImpactPct >= 0 ? 'up' : 'down'}>
                      {fmtSigned(comparison.bilateralRelation.leaderFrictionImpactPct, '%')}
                    </strong>
                  </div>
                  <div className="geo-pol-cmp-kpi">
                    <span>Lực cản Thuế quan</span>
                    <strong className={comparison.bilateralRelation.tariffDragPct >= 0 ? 'up' : 'down'}>
                      {fmtSigned(comparison.bilateralRelation.tariffDragPct, '%')}
                    </strong>
                  </div>
                  <div className="geo-pol-cmp-kpi">
                    <span>Chuyển tuyến China+1</span>
                    <strong className={comparison.bilateralRelation.chinaPlusOneReroutingBonusPct >= 0 ? 'up' : 'down'}>
                      {fmtSigned(comparison.bilateralRelation.chinaPlusOneReroutingBonusPct, '%')}
                    </strong>
                  </div>
                </div>

                <p className="geo-pol-body-text" style={{ marginTop: 6 }}>
                  {comparison.leaderClashAnalysisVi}
                </p>

                <div className="geo-pol-verdict-box">
                  <strong>🏁 Phán quyết {effectiveYear}:</strong> {comparison.winnerBy2036VerdictVi}
                </div>

                {(comparison.supplyChainShiftCorridorsVi || []).length > 0 && (
                  <ul className="geo-pol-shift-list">
                    {comparison.supplyChainShiftCorridorsVi.map((line, i) => (
                      <li key={i}>{line}</li>
                    ))}
                  </ul>
                )}

                {comparison.vietnamSpilloverVi && (
                  <div className="geo-pol-vn-spillover">
                    <strong>🇻🇳 Lan tỏa tới Việt Nam:</strong> {comparison.vietnamSpilloverVi}
                  </div>
                )}
              </>
            ) : null}
          </div>
        )}
      </div>
    </div>
  );
}
