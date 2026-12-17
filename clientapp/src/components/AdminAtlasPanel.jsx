import { useEffect, useMemo, useRef, useState } from 'react';
import {
  downloadMacroTableExport,
  fetchAdminDistricts,
  fetchAdminLocationProfile,
  fetchAdminProvinces,
  fetchAdminWards,
  searchAdminLocations
} from '../api';
import { useVinaPageExport } from '../vinacore-ui';

function SearchIcon() {
  return (
    <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <circle cx="11" cy="11" r="8" />
      <line x1="21" y1="21" x2="16.65" y2="16.65" />
    </svg>
  );
}

function GlobeIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <circle cx="12" cy="12" r="10" />
      <line x1="2" y1="12" x2="22" y2="12" />
      <path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z" />
    </svg>
  );
}

function PinIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z" />
      <circle cx="12" cy="10" r="3" />
    </svg>
  );
}

function ArrowRightIcon() {
  return (
    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <line x1="5" y1="12" x2="19" y2="12" />
      <polyline points="12 5 19 12 12 19" />
    </svg>
  );
}

function formatUsdBn(value) {
  const n = Number(value || 0);
  if (n >= 1000) return `$${n.toLocaleString('en-US', { maximumFractionDigits: 0 })}B`;
  if (n >= 100) return `$${n.toFixed(0)}B`;
  if (n >= 10) return `$${n.toFixed(1)}B`;
  return `$${n.toFixed(2)}B`;
}

function resolveCountryFromGeo(selectedGeo, allNodes) {
  const code = (selectedGeo?.code || '').toUpperCase();
  if (!code || code === 'WORLD' || code.startsWith('REG-')) return 'VN';
  if (code.includes('-')) {
    const prefix = code.split('-')[0];
    if (allNodes.some((n) => n.level === 1 && n.code.toUpperCase() === prefix)) {
      return prefix;
    }
  }
  if (allNodes.some((n) => n.level === 1 && n.code.toUpperCase() === code)) {
    return code;
  }
  return 'VN';
}

/**
 * Tab Xã/Phường & Đích vốn: Tra cứu 4 tầng hành chính (46 QG · 63 Tỉnh VN · 10.051 Xã/Phường + 195 QG OSM Live),
 * xem hồ sơ dòng vốn, luồng tiền & dịch chuyển cơ cấu tổ chức tại đúng địa bàn.
 */
export default function AdminAtlasPanel({
  adminSummary,
  allNodes = [],
  selectedGeo,
  year = 2026,
  activeAdminTarget,
  yearlyShiftData,
  yearlyShiftLoading = false,
  onSelectAdminLocation,
  onOpenYearlyShiftForTarget
}) {
  const countryOptions = useMemo(() => {
    const list = allNodes.filter((n) => n.level === 1);
    return [...list].sort((a, b) => {
      if (a.code === 'VN') return -1;
      if (b.code === 'VN') return 1;
      if (a.code === 'US') return -1;
      if (b.code === 'US') return 1;
      return (a.name || a.code).localeCompare(b.name || b.code, 'vi');
    });
  }, [allNodes]);

  const [countryCode, setCountryCode] = useState(() => resolveCountryFromGeo(selectedGeo, allNodes));
  const [provinces, setProvinces] = useState([]);
  const [districts, setDistricts] = useState([]);
  const [wards, setWards] = useState([]);

  const [selectedProvinceCode, setSelectedProvinceCode] = useState('');
  const [selectedDistrictCode, setSelectedDistrictCode] = useState('');
  const [selectedWardCode, setSelectedWardCode] = useState('');

  const [searchQuery, setSearchQuery] = useState('');
  const [searchResults, setSearchResults] = useState([]);
  const [searchLoading, setSearchLoading] = useState(false);
  const [liveUsed, setLiveUsed] = useState(false);
  const [liveError, setLiveError] = useState('');
  const liveAbortRef = useRef(null);
  const liveSeqRef = useRef(0);

  const [profile, setProfile] = useState(null);
  const [profileLoading, setProfileLoading] = useState(false);
  const [profileError, setProfileError] = useState('');
  const profileAbortRef = useRef(null);
  const lastProfileKeyRef = useRef('');

  // Sync default country when user picks a country on map and no specific target is active
  useEffect(() => {
    if (!activeAdminTarget) {
      const next = resolveCountryFromGeo(selectedGeo, allNodes);
      setCountryCode(next);
    }
  }, [selectedGeo, allNodes, activeAdminTarget]);

  // Load Provinces when countryCode changes
  useEffect(() => {
    if (!countryCode) return;
    let cancelled = false;
    const ctrl = new AbortController();
    fetchAdminProvinces(countryCode, { signal: ctrl.signal })
      .then((rows) => {
        if (cancelled) return;
        setProvinces(Array.isArray(rows) ? rows : []);
      })
      .catch((err) => {
        if (!cancelled && err?.name !== 'AbortError') setProvinces([]);
      });
    return () => {
      cancelled = true;
      ctrl.abort();
    };
  }, [countryCode]);

  // Load Districts when selectedProvinceCode changes
  useEffect(() => {
    if (!selectedProvinceCode) {
      setDistricts([]);
      return;
    }
    let cancelled = false;
    const ctrl = new AbortController();
    fetchAdminDistricts(selectedProvinceCode, { signal: ctrl.signal })
      .then((rows) => {
        if (!cancelled) setDistricts(Array.isArray(rows) ? rows : []);
      })
      .catch((err) => {
        if (!cancelled && err?.name !== 'AbortError') setDistricts([]);
      });
    return () => {
      cancelled = true;
      ctrl.abort();
    };
  }, [selectedProvinceCode]);

  // Load Wards when selectedDistrictCode changes
  useEffect(() => {
    if (!selectedDistrictCode) {
      setWards([]);
      return;
    }
    let cancelled = false;
    const ctrl = new AbortController();
    fetchAdminWards(selectedDistrictCode, { signal: ctrl.signal })
      .then((rows) => {
        if (!cancelled) setWards(Array.isArray(rows) ? rows : []);
      })
      .catch((err) => {
        if (!cancelled && err?.name !== 'AbortError') setWards([]);
      });
    return () => {
      cancelled = true;
      ctrl.abort();
    };
  }, [selectedDistrictCode]);

  // Debounced local search (240ms) across all 12,103 bundled units
  useEffect(() => {
    const trimmed = searchQuery.trim();
    liveAbortRef.current?.abort();
    setLiveError('');
    if (trimmed.length < 2) {
      setSearchResults([]);
      setLiveUsed(false);
      return;
    }
    let cancelled = false;
    const ctrl = new AbortController();
    const timer = setTimeout(() => {
      setSearchLoading(true);
      setLiveUsed(false);
      searchAdminLocations({ q: trimmed, country: '', live: false, limit: 25 }, { signal: ctrl.signal })
        .then((hits) => {
          if (!cancelled) setSearchResults(Array.isArray(hits) ? hits : []);
        })
        .catch((err) => {
          if (!cancelled && err?.name !== 'AbortError') setSearchResults([]);
        })
        .finally(() => {
          if (!cancelled) setSearchLoading(false);
        });
    }, 240);

    return () => {
      cancelled = true;
      clearTimeout(timer);
      ctrl.abort();
      liveAbortRef.current?.abort();
    };
  }, [searchQuery]);

  const loadLocationProfile = (code) => {
    if (!code) return;
    const reqKey = `${String(code).trim().toUpperCase()}|${year}`;
    if (lastProfileKeyRef.current === reqKey) {
      return;
    }
    lastProfileKeyRef.current = reqKey;
    profileAbortRef.current?.abort();
    const ctrl = new AbortController();
    profileAbortRef.current = ctrl;
    setProfileLoading(true);
    setProfileError('');
    fetchAdminLocationProfile(code, year, { signal: ctrl.signal })
      .then((res) => {
        if (!ctrl.signal.aborted) setProfile(res);
      })
      .catch((err) => {
        if (!ctrl.signal.aborted && err?.name !== 'AbortError') {
          lastProfileKeyRef.current = '';
          setProfileError(err.message || 'Không tải được hồ sơ địa bàn.');
        }
      })
      .finally(() => {
        if (!ctrl.signal.aborted) setProfileLoading(false);
      });
  };

  // Sync profile when activeAdminTarget or year changes (single request, no duplicate call)
  useEffect(() => {
    if (activeAdminTarget?.code) {
      loadLocationProfile(activeAdminTarget.code);
    }
    return () => {
      profileAbortRef.current?.abort();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeAdminTarget?.code, year]);

  const handleLiveOsmSearch = async () => {
    const trimmed = searchQuery.trim();
    if (trimmed.length < 2) return;
    liveAbortRef.current?.abort();
    const ctrl = new AbortController();
    liveAbortRef.current = ctrl;
    const seq = ++liveSeqRef.current;

    setSearchLoading(true);
    setLiveUsed(true);
    setLiveError('');
    try {
      const hits = await searchAdminLocations({ q: trimmed, country: '', live: true, limit: 25 }, { signal: ctrl.signal });
      if (ctrl.signal.aborted || seq !== liveSeqRef.current) return;
      setSearchResults(Array.isArray(hits) ? hits : []);
    } catch (err) {
      if (ctrl.signal.aborted || err?.name === 'AbortError' || seq !== liveSeqRef.current) return;
      setLiveError(err?.message || 'Tra cứu OSM Live gặp lỗi. Vui lòng thử lại sau.');
    } finally {
      if (seq === liveSeqRef.current) {
        setSearchLoading(false);
      }
    }
  };

  const handleActivateLocation = (unit) => {
    if (!unit?.code) return;
    if (unit.countryCode) setCountryCode(unit.countryCode);
    if (unit.provinceCode) {
      setSelectedProvinceCode(unit.provinceCode);
    } else if (unit.level === 2) {
      setSelectedProvinceCode(unit.code);
    }
    if (unit.districtCode) {
      setSelectedDistrictCode(unit.districtCode);
    } else if (unit.level === 3) {
      setSelectedDistrictCode(unit.code);
    } else if (unit.level === 2) {
      setSelectedDistrictCode('');
      setSelectedWardCode('');
    }
    if (unit.level === 4) {
      setSelectedWardCode(unit.code);
    } else if (unit.level === 3) {
      setSelectedWardCode('');
    }

    const target = {
      code: unit.code,
      name: unit.name,
      adminPath: unit.adminPath,
      lat: unit.lat,
      lng: unit.lng,
      level: unit.level,
      zoneTag: unit.tagOrZone || unit.zoneTag || unit.dominantSector || '',
      countryCode: unit.countryCode || countryCode
    };
    if (onSelectAdminLocation) {
      onSelectAdminLocation(target);
    } else {
      loadLocationProfile(unit.code);
    }
  };

  const previewYears = useMemo(() => {
    const targetCode = profile?.unit?.code?.toUpperCase();
    const shiftCode = yearlyShiftData?.geoCode?.toUpperCase();
    if (!targetCode || !shiftCode || targetCode !== shiftCode) return [];
    const yrs = yearlyShiftData?.years || [];
    return [2026, 2030, 2036].map((y) => yrs.find((item) => item.year === y)).filter(Boolean);
  }, [profile, yearlyShiftData]);

  const unit = profile?.unit || null;

  useVinaPageExport({
    title: unit ? `Hồ sơ Vốn Địa bàn · ${unit.name}` : `Tra cứu 4 Tầng Hành chính (${countryCode})`,
    onExportExcel: () => {
      const list = searchResults.length > 0
        ? searchResults
        : wards.length > 0
          ? wards
          : districts.length > 0
            ? districts
            : provinces;
      const rows = list.length > 0
        ? list.map((item) => [
            item.code,
            item.name,
            `Cấp ${item.level ?? '—'}`,
            item.countryCode || countryCode,
            item.adminPath || item.name,
            item.tagOrZone || item.dominantSector || '—'
          ])
        : unit
          ? [[unit.code, unit.name, `Cấp ${unit.level}`, unit.countryCode, unit.adminPath, unit.dominantSector || '—']]
          : [];
      return downloadMacroTableExport('xlsx', {
        title: `Địa bàn Hành chính & Đích Vốn (${countryCode})`,
        subtitle: unit ? `Đang xem: ${unit.adminPath} · Vốn: ${formatUsdBn(profile?.estimatedLocalCapitalUsdBn)}` : `${rows.length} đơn vị hành chính`,
        fileName: `dia-ban-hanh-chinh-${countryCode.toLowerCase()}.xlsx`,
        columns: ['Mã địa bàn', 'Tên đơn vị', 'Cấp', 'Quốc gia', 'Đường dẫn hành chính', 'Khu công nghiệp / Ngành chủ lực'],
        rows
      });
    },
    onExportPdf: () => {
      const list = searchResults.length > 0
        ? searchResults
        : wards.length > 0
          ? wards
          : districts.length > 0
            ? districts
            : provinces;
      const rows = (list.length > 0 ? list.slice(0, 45) : (unit ? [unit] : [])).map((item) => [
        item.code,
        item.name,
        `Cấp ${item.level ?? '—'}`,
        item.adminPath || item.name,
        item.tagOrZone || item.dominantSector || '—'
      ]);
      return downloadMacroTableExport('pdf', {
        title: `Tra cứu 4 Tầng Hành chính & Đích Vốn (${countryCode})`,
        subtitle: unit ? `Đang chọn: ${unit.adminPath}` : `${rows.length} đơn vị hành chính`,
        fileName: `dia-ban-hanh-chinh-${countryCode.toLowerCase()}.pdf`,
        columns: ['Mã', 'Đơn vị', 'Cấp', 'Đường dẫn', 'Ngành / KCN'],
        rows
      });
    }
  }, [countryCode, provinces, districts, wards, searchResults, profile, unit]);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }} data-testid="admin-atlas-panel">
      {/* COVERAGE SUMMARY STRIP */}
      <div className="admin-coverage-strip" data-testid="admin-coverage-strip">
        <GlobeIcon />
        <span>
          <strong>{adminSummary?.countriesCount || 46}</strong> QG ·{' '}
          <strong>{adminSummary?.vietnamProvinces || 63}</strong> Tỉnh VN ·{' '}
          <strong>{(adminSummary?.vietnamWards || 10051).toLocaleString('vi-VN')}</strong> Xã/Phường VN ·{' '}
          <strong>{(adminSummary?.totalBundledUnits || 12103).toLocaleString('vi-VN')}</strong> đơn vị +{' '}
          <span style={{ color: '#34d399', fontWeight: 700 }}>195 QG OSM Live</span>
        </span>
      </div>

      {/* INSTANT SEARCH + LIVE GLOBAL 195-COUNTRY OSM */}
      <div className="card-box">
        <div className="card-title">
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            <SearchIcon />
            <span>Tìm nhanh Xã / Phường / KCN / Tỉnh / Bang</span>
          </span>
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <input
            type="text"
            data-testid="admin-search-input"
            className="atlas-input"
            placeholder="Nhập không dấu hoặc có dấu: yen trung, binh son, cupertino, taylor..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
          />
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
            <span style={{ fontSize: 10, color: '#94a3b8' }}>
              {searchLoading
                ? 'Đang tra cứu...'
                : searchResults.length > 0
                  ? `${searchResults.length} kết quả${liveUsed ? ' (gồm OSM Live 195 QG)' : ''}`
                  : 'Gõ từ 2 ký tự để tìm tức thì trên 12.103 địa bàn'}
            </span>
            <button
              type="button"
              data-testid="admin-live-osm-btn"
              className="pill-btn"
              style={{ padding: '4px 8px', fontSize: 10, borderColor: 'rgba(16,185,129,0.45)', color: '#6ee7b7' }}
              disabled={searchQuery.trim().length < 2 || searchLoading}
              onClick={handleLiveOsmSearch}
            >
              <GlobeIcon />
              <span>Tra cứu Toàn cầu (195 QG Live)</span>
            </button>
          </div>
          {liveError && (
            <div
              role="alert"
              data-testid="admin-live-error"
              style={{
                fontSize: 10.5,
                color: '#fda4af',
                background: 'rgba(244, 63, 94, 0.14)',
                border: '1px solid rgba(244, 63, 94, 0.35)',
                borderRadius: 8,
                padding: '6px 8px'
              }}
            >
              {liveError}
            </div>
          )}
        </div>

        {searchResults.length > 0 && (
          <div className="admin-search-results" data-testid="admin-search-results">
            {searchResults.map((hit, idx) => (
              <button
                key={`${hit.code}-${idx}`}
                type="button"
                data-testid={`admin-search-hit-${idx}`}
                className={`admin-search-hit ${unit?.code === hit.code ? 'active' : ''}`}
                onClick={() => handleActivateLocation(hit)}
              >
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                  <span style={{ fontSize: 11, fontWeight: 700, color: '#f8fafc', textAlign: 'left' }}>
                    {hit.name}
                  </span>
                  <span
                    className="badge-tag"
                    style={{
                      background: hit.isLiveOsm ? 'rgba(16,185,129,0.2)' : 'rgba(56,189,248,0.16)',
                      color: hit.isLiveOsm ? '#34d399' : '#7dd3fc'
                    }}
                  >
                    {hit.isLiveOsm ? 'OSM Live' : `Cấp ${hit.level}`}
                  </span>
                </div>
                <div style={{ fontSize: 10, color: '#94a3b8', textAlign: 'left', marginTop: 2 }}>
                  {hit.adminPath}
                </div>
                {(hit.zoneTag || hit.dominantSector) && (
                  <div style={{ display: 'flex', gap: 5, marginTop: 3, flexWrap: 'wrap' }}>
                    {hit.zoneTag && (
                      <span className="badge-tag" style={{ background: 'rgba(245,158,11,0.16)', color: '#fbbf24' }}>
                        {hit.zoneTag}
                      </span>
                    )}
                    {hit.dominantSector && (
                      <span className="badge-tag" style={{ background: 'rgba(148,163,184,0.15)', color: '#cbd5e1' }}>
                        {hit.dominantSector}
                      </span>
                    )}
                  </div>
                )}
              </button>
            ))}
          </div>
        )}
      </div>

      {/* CASCADING 4-TIER DRILLDOWN SELECTORS */}
      <div className="card-box" data-testid="admin-drilldown-card">
        <div className="card-title">
          <span>Chọn Địa bàn 4 Tầng (QG ➔ Tỉnh/Bang ➔ Quận/Huyện ➔ Xã/Phường)</span>
        </div>

        <div className="admin-drilldown-grid">
          <div>
            <label htmlFor="admin-country-select" className="admin-select-lbl">
              1. Quốc gia (46 QG)
            </label>
            <select
              id="admin-country-select"
              data-testid="admin-country-select"
              className="atlas-select"
              value={countryCode}
              onChange={(e) => {
                const next = e.target.value;
                setCountryCode(next);
                setSelectedProvinceCode('');
                setSelectedDistrictCode('');
                setSelectedWardCode('');
              }}
            >
              {countryOptions.length === 0 && <option value="">-- Đang tải danh sách quốc gia --</option>}
              {countryOptions.map((c) => (
                <option key={c.code} value={c.code}>
                  {c.name} ({c.code})
                </option>
              ))}
            </select>
          </div>

          <div>
            <label htmlFor="admin-province-select" className="admin-select-lbl">
              2. Tỉnh / Bang ({provinces.length})
            </label>
            <select
              id="admin-province-select"
              data-testid="admin-province-select"
              className="atlas-select"
              value={selectedProvinceCode}
              onChange={(e) => {
                const code = e.target.value;
                setSelectedProvinceCode(code);
                setSelectedDistrictCode('');
                setSelectedWardCode('');
                const prov = provinces.find((p) => p.code === code);
                if (prov) handleActivateLocation(prov);
              }}
            >
              <option value="">-- Chọn Tỉnh / Bang --</option>
              {provinces.map((p) => (
                <option key={p.code} value={p.code}>
                  {p.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label htmlFor="admin-district-select" className="admin-select-lbl">
              3. Quận / Huyện / TP ({districts.length})
            </label>
            <select
              id="admin-district-select"
              data-testid="admin-district-select"
              className="atlas-select"
              disabled={!selectedProvinceCode}
              value={selectedDistrictCode}
              onChange={(e) => {
                const code = e.target.value;
                setSelectedDistrictCode(code);
                setSelectedWardCode('');
                const dist = districts.find((d) => d.code === code);
                if (dist) handleActivateLocation(dist);
              }}
            >
              <option value="">-- Chọn Quận / Huyện --</option>
              {districts.map((d) => (
                <option key={d.code} value={d.code}>
                  {d.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label htmlFor="admin-ward-select" className="admin-select-lbl">
              4. Xã / Phường / KCN ({wards.length})
            </label>
            <select
              id="admin-ward-select"
              data-testid="admin-ward-select"
              className="atlas-select"
              disabled={!selectedDistrictCode}
              value={selectedWardCode}
              onChange={(e) => {
                const code = e.target.value;
                setSelectedWardCode(code);
                const w = wards.find((item) => item.code === code);
                if (w) handleActivateLocation(w);
              }}
            >
              <option value="">-- Chọn Xã / Phường / KCN --</option>
              {wards.map((w) => (
                <option key={w.code} value={w.code}>
                  {w.name}
                </option>
              ))}
            </select>
          </div>
        </div>
      </div>

      {/* ACTIVE LOCATION DOSSIER */}
      {profileLoading && (
        <div className="card-box" data-testid="admin-profile-loading">
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>Đang tải hồ sơ vốn &amp; dịch chuyển tổ chức...</div>
        </div>
      )}

      {profileError && (
        <div className="card-box" style={{ borderColor: 'rgba(244,63,94,0.45)' }}>
          <div style={{ fontSize: 11, color: '#fda4af' }}>{profileError}</div>
        </div>
      )}

      {unit && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }} data-testid="admin-location-dossier">
          <div className="card-box yearly-hero-card">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: 6, marginBottom: 4 }}>
              <span className="badge-tag yearly-level-badge">Cấp {unit.level} · {unit.countryCode}</span>
              {unit.tagOrZone && (
                <span className="badge-tag" style={{ background: 'rgba(245,158,11,0.18)', color: '#fbbf24', border: '1px solid rgba(245,158,11,0.45)' }}>
                  {unit.tagOrZone}
                </span>
              )}
            </div>

            <div data-testid="admin-dossier-path" style={{ fontSize: 13, fontWeight: 800, color: '#f8fafc', lineHeight: 1.35 }}>
              {unit.adminPath}
            </div>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 10, color: '#94a3b8', marginTop: 4 }}>
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                <PinIcon />
                <span>
                  WGS84: {Number(unit.lat || 0).toFixed(4)}, {Number(unit.lng || 0).toFixed(4)}
                </span>
              </span>
              {unit.dominantSector && <span>· Ngành chủ lực: <strong style={{ color: '#38bdf8' }}>{unit.dominantSector}</strong></span>}
            </div>

            <button
              type="button"
              data-testid="admin-open-yearly-shift-btn"
              className="pill-btn primary"
              style={{ width: '100%', marginTop: 9, padding: '7px 10px', fontSize: 11 }}
              onClick={() =>
                onOpenYearlyShiftForTarget &&
                onOpenYearlyShiftForTarget({
                  code: unit.code,
                  name: unit.name,
                  adminPath: unit.adminPath,
                  lat: unit.lat,
                  lng: unit.lng,
                  level: unit.level,
                  zoneTag: unit.tagOrZone || unit.dominantSector || '',
                  countryCode: unit.countryCode
                })
              }
            >
              <span>Xem Dự báo Dịch chuyển Cơ cấu Từng năm (2026–2036) của đúng địa bàn này</span>
              <ArrowRightIcon />
            </button>
          </div>

          {/* CAPITAL & MONEY FLOW CHANNELS */}
          <div className="card-box" data-testid="admin-capital-card">
            <div className="card-title">
              <span>Vốn đầu tư &amp; Luồng tiền chảy vào địa bàn</span>
              <span style={{ color: '#fbbf24', fontSize: 12.5, fontWeight: 800 }}>
                {formatUsdBn(profile.estimatedLocalCapitalUsdBn)}
              </span>
            </div>

            {(profile.primaryMoneyChannels || []).length > 0 && (
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 5, marginBottom: 8 }}>
                {profile.primaryMoneyChannels.map((ch, idx) => (
                  <span
                    key={`mc-${idx}`}
                    className="badge-tag"
                    style={{ background: 'rgba(56,189,248,0.14)', color: '#7dd3fc', border: '1px solid rgba(56,189,248,0.32)' }}
                  >
                    {ch}
                  </span>
                ))}
              </div>
            )}

            {(profile.inboundFlows || []).length > 0 && (
              <div style={{ marginBottom: 7 }}>
                <div style={{ fontSize: 10.5, fontWeight: 700, color: '#10b981', marginBottom: 4 }}>
                  Dòng vốn &amp; Nguồn hàng đi vào ({profile.inboundFlows.length})
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                  {profile.inboundFlows.slice(0, 5).map((f) => (
                    <div key={`ain-${f.id}`} className="admin-corridor-item">
                      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 6 }}>
                        <span style={{ fontSize: 10.5, fontWeight: 700, color: '#f1f5f9' }}>
                          {f.sourceAdminPath || f.sourceGeoCode} ➔ {f.targetAdminPath || f.targetGeoCode}
                        </span>
                        <span style={{ fontSize: 11, fontWeight: 800, color: '#10b981', flexShrink: 0 }}>
                          {formatUsdBn(f.volumeBillionUsd)}
                        </span>
                      </div>
                      {f.moneyFlowChannel && (
                        <div style={{ fontSize: 10, color: '#7dd3fc', marginTop: 2 }}>Luồng tiền: {f.moneyFlowChannel}</div>
                      )}
                      {f.orgRestructuringShift && (
                        <div style={{ fontSize: 10, color: '#cbd5e1', marginTop: 2 }}>Tổ chức: {f.orgRestructuringShift}</div>
                      )}
                    </div>
                  ))}
                </div>
              </div>
            )}

            {(profile.outboundFlows || []).length > 0 && (
              <div>
                <div style={{ fontSize: 10.5, fontWeight: 700, color: '#f59e0b', marginBottom: 4 }}>
                  Dòng xuất khẩu / Đầu tư đi ra ({profile.outboundFlows.length})
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 5 }}>
                  {profile.outboundFlows.slice(0, 4).map((f) => (
                    <div key={`aout-${f.id}`} className="admin-corridor-item">
                      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 6 }}>
                        <span style={{ fontSize: 10.5, fontWeight: 700, color: '#f1f5f9' }}>
                          {f.sourceAdminPath || f.sourceGeoCode} ➔ {f.targetAdminPath || f.targetGeoCode}
                        </span>
                        <span style={{ fontSize: 11, fontWeight: 800, color: '#f59e0b', flexShrink: 0 }}>
                          {formatUsdBn(f.volumeBillionUsd)}
                        </span>
                      </div>
                      {f.moneyFlowChannel && (
                        <div style={{ fontSize: 10, color: '#7dd3fc', marginTop: 2 }}>Luồng tiền: {f.moneyFlowChannel}</div>
                      )}
                      {f.orgRestructuringShift && (
                        <div style={{ fontSize: 10, color: '#cbd5e1', marginTop: 2 }}>Tổ chức: {f.orgRestructuringShift}</div>
                      )}
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>

          {/* ORG RESTRUCTURING BREAKDOWN */}
          <div className="card-box" data-testid="admin-org-shift-card">
            <div className="card-title">
              <span>Dịch chuyển Cơ cấu Tổ chức tại Địa bàn</span>
            </div>
            {profile.orgRestructuringSummary && (
              <div style={{ fontSize: 11, color: '#e2e8f0', lineHeight: 1.45, marginBottom: 8 }}>
                {profile.orgRestructuringSummary}
              </div>
            )}
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              {(profile.orgBreakdown || []).map((item, idx) => (
                <div key={`org-${idx}`} className="admin-org-row">
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 3 }}>
                    <span style={{ fontSize: 10.5, fontWeight: 700, color: '#38bdf8' }}>{item.dimension}</span>
                    <span className="badge-tag" style={{ background: 'rgba(16,185,129,0.2)', color: '#34d399' }}>
                      {Number(item.shiftPct || 0).toFixed(0)}% chuyển dịch
                    </span>
                  </div>
                  <div style={{ fontSize: 10.5, color: '#cbd5e1', lineHeight: 1.35 }}>
                    <span style={{ color: '#fda4af' }}>{item.fromModel}</span>
                    <span style={{ color: '#64748b' }}> ➔ </span>
                    <span style={{ color: '#86efac', fontWeight: 600 }}>{item.toModel}</span>
                  </div>
                </div>
              ))}
            </div>
          </div>

          {/* INLINE QUICK PREVIEW 2026 -> 2036 */}
          <div className="card-box" data-testid="admin-quick-preview-card">
            <div className="card-title">
              <span>Xem nhanh Quỹ đạo 2026 ➔ 2030 ➔ 2036</span>
            </div>
            {yearlyShiftLoading && previewYears.length === 0 ? (
              <div style={{ fontSize: 10.5, color: '#94a3b8' }}>Đang tính quỹ đạo 2026–2036 cho {unit.name}...</div>
            ) : previewYears.length > 0 ? (
              <div className="kpi-grid-3">
                {previewYears.map((py) => (
                  <div key={`pv-${py.year}`} className="kpi-mini-box">
                    <div className="kpi-mini-lbl">Năm {py.year}</div>
                    <div className="kpi-mini-val" style={{ color: '#fbbf24', fontSize: 12 }}>
                      {formatUsdBn(py.capitalInflowUsdBn)}
                    </div>
                    <div style={{ fontSize: 9.5, color: '#34d399', marginTop: 2 }}>{py.topRisingSectorName}</div>
                    <div style={{ fontSize: 9.5, color: '#c084fc' }}>AI {Number(py.aiAutomationPct || 0).toFixed(0)}%</div>
                  </div>
                ))}
              </div>
            ) : (
              <div style={{ fontSize: 10.5, color: '#94a3b8' }}>
                Nhấn nút phía trên để mở biểu đồ 11 năm đầy đủ cho {unit.name}.
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
