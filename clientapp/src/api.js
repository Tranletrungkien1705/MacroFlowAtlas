/**
 * Bộ giao tiếp REST API cho MacroFlow Atlas.
 * Hỗ trợ đầy đủ phân cấp địa lý 5 tầng, 2 tầng ngành (Nhóm ngành -> Ngành cụ thể),
 * Cố vấn đầu tư & lấn át chính sách, Chuyển đổi ngành kèm bằng chứng,
 * Radar từ khóa kinh tế & Quét World Bank.
 */

const BASE = '/api/v1';
const GET_CACHE_TTL_MS = 120_000;
const _getCache = new Map();
const _inflightGets = new Map();
let _cacheEpoch = 0;

/** Xóa toàn bộ bộ nhớ đệm GET và request đang bay để nạp lại dữ liệu mới nhất (vd: khi seedReady chuyển sang true). */
export function clearApiGetCache() {
  _cacheEpoch += 1;
  _getCache.clear();
  _inflightGets.clear();
}

function isCacheableGet(url, options) {
  const method = (options?.method || 'GET').toUpperCase();
  if (method !== 'GET') return false;
  if (url.startsWith('/realtime') || url.startsWith('/health') || url.startsWith('/scanner') || url.startsWith('/admin')) return false;
  return true;
}

const VIEW_ONLY_SIMULATION = 'Vai chỉ xem chưa chạy được mô phỏng';

async function requestJson(url, options = {}) {
  const method = (options?.method || 'GET').toUpperCase();
  if (method !== 'GET') {
    clearApiGetCache();
  }
  const canCache = isCacheableGet(url, options);
  const reqEpoch = _cacheEpoch;
  if (canCache) {
    const hit = _getCache.get(url);
    if (hit && hit.exp > Date.now()) return hit.data;
    if (_inflightGets.has(url)) return _inflightGets.get(url);
  }

  const run = (async () => {
    // Với GET dùng chung (cache + dedup), tách bỏ AbortSignal riêng lẻ để 1 caller hủy không làm hủy promise đang chia sẻ cho caller khác
    const { signal: _callerSignal, ...restOptions } = options || {};
    const fetchOpts = canCache
      ? { headers: { 'Content-Type': 'application/json', ...(restOptions.headers || {}) }, ...restOptions }
      : { headers: { 'Content-Type': 'application/json', ...(options.headers || {}) }, ...options };
    const resp = await fetch(`${BASE}${url}`, fetchOpts);
    if (!resp.ok) {
      const text = await resp.text();
      let detail = text || resp.statusText;
      try {
        const parsed = JSON.parse(text);
        if (parsed?.message) detail = parsed.message;
        // máy chủ chặn mọi lệnh POST của vai chỉ xem, kể cả mô phỏng chỉ tính toán
        if (parsed?.error === 'FORBIDDEN_BY_RBAC' && /Chỉ xem/.test(detail) && /\/(simulator|monetary)\//.test(url)) detail = VIEW_ONLY_SIMULATION;
      } catch (err) { console.warn('[VinaCore]', err?.message || err); }
      if (detail === VIEW_ONLY_SIMULATION) throw new Error(detail);
      throw new Error(`HTTP ${resp.status}: ${detail}`);
    }
    if (resp.status === 204) return null;
    const text = await resp.text();
    const data = text ? JSON.parse(text) : null;
    if (canCache && reqEpoch === _cacheEpoch) {
      if (_getCache.size > 300) _getCache.clear();
      _getCache.set(url, { data, exp: Date.now() + GET_CACHE_TTL_MS });
    }
    return data;
  })();

  if (canCache) {
    const tracked = run.finally(() => {
      if (_inflightGets.get(url) === tracked) _inflightGets.delete(url);
    });
    _inflightGets.set(url, tracked);
    return tracked;
  }
  return run;
}

/** Lấy danh sách nút địa lý theo cấp hành chính hoặc mã cha. */
export function fetchGeoNodes({ level = null, parentCode = null } = {}, options = {}) {
  const q = new URLSearchParams();
  if (level !== null && level !== undefined) q.set('level', String(level));
  if (parentCode) q.set('parentCode', parentCode);
  return requestJson(`/geo/nodes?${q.toString()}`, options);
}

/** Lấy chuỗi breadcrumb phân cấp từ Thế giới tới địa bàn hiện tại. */
export function fetchBreadcrumb(geoCode, options = {}) {
  return requestJson(`/geo/${encodeURIComponent(geoCode)}/breadcrumb`, options);
}

/** Lấy danh mục 8 nhóm ngành cấp 1. */
export function fetchSectors(options = {}) {
  return requestJson('/geo/sectors', options);
}

/** Lấy danh mục 28+ phân ngành cụ thể cấp 2. */
export function fetchSubIndustries(sectorCode = null, options = {}) {
  const q = new URLSearchParams();
  if (sectorCode && sectorCode !== 'ALL') q.set('sectorCode', sectorCode);
  return requestJson(`/geo/subindustries?${q.toString()}`, options);
}

/** Lấy danh sách cạnh luồng dòng chảy từ DB server để vẽ bản đồ Windy. */
export function fetchFlows({ year, sector = 'ALL', level = null, parentCode = null, subIndustry = null, flowType = 'ALL' }, options = {}) {
  const q = new URLSearchParams({ year: String(year), sector: sector || 'ALL' });
  if (level !== null && level !== undefined) q.set('level', String(level));
  if (parentCode) q.set('parentCode', parentCode);
  if (subIndustry && subIndustry !== 'ALL') q.set('subIndustry', subIndustry);
  if (flowType && flowType !== 'ALL') q.set('flowType', flowType);
  return requestJson(`/flows?${q.toString()}`, options);
}

/** Lưu mới hoặc cập nhật luồng dòng chảy trực tiếp xuống DB server. */
export function upsertFlowBatch(edges) {
  return requestJson('/flows/batch', {
    method: 'POST',
    body: JSON.stringify(edges)
  });
}

/** Lấy danh sách sự kiện lịch sử và cột mốc tương lai. */
export function fetchMacroEvents({ year, geoCode } = {}, options = {}) {
  const q = new URLSearchParams();
  if (year !== undefined) q.set('year', String(year));
  if (geoCode) q.set('geoCode', geoCode);
  return requestJson(`/flows/events?${q.toString()}`, options);
}

/** Lấy báo cáo phân tích tác động 7 ngành lên Ngành Dịch vụ. */
export function fetchServiceAnalysis(geoCode, year, options = {}) {
  return requestJson(`/analysis/services/${encodeURIComponent(geoCode)}?year=${year}`, options);
}

/** Lấy chuỗi lịch sử & dự báo 10 năm (2027-2036) với dải P10/P50/P90. */
export function fetchForecastSeries(geoCode, sector = 'SERVICES', scenario = 'baseline', options = {}) {
  const q = new URLSearchParams({ sector, scenario });
  return requestJson(`/forecast/${encodeURIComponent(geoCode)}?${q.toString()}`, options);
}

/** Kích hoạt tính toán lại và lưu dự báo 10 năm xuống DB server. */
export function recomputeForecast(geoCode, scenario = 'baseline') {
  return requestJson('/forecast/recompute', {
    method: 'POST',
    body: JSON.stringify({ geoCode, scenario })
  });
}

/** Lấy hồ sơ Địa chính trị, Nguyên thủ, Đối thủ, Điểm yếu 2026 -> Bù đắp 2036 & Niềm tin của 14 nền kinh tế lớn. */
export function fetchGeopoliticsOverview(year = 2036, options = {}) {
  const q = new URLSearchParams({ year: String(year) });
  return requestJson(`/forecast/geopolitics?${q.toString()}`, options);
}

/** So sánh đối đầu trực diện 2 nền kinh tế lớn (nguyên thủ, thuế quan, niềm tin & tác động tới Việt Nam). */
export function fetchGeopoliticsCompare(a = 'US', b = 'CN', year = 2036, options = {}) {
  const q = new URLSearchParams({ a, b, year: String(year) });
  return requestJson(`/forecast/geopolitics/compare?${q.toString()}`, options);
}

/** Lấy khuyến nghị đầu tư và đánh giá hiệu ứng lấn át chính sách cho phân ngành cụ thể. */
export function fetchInvestmentAdvice(geoCode, year, scenario = 'baseline', options = {}) {
  const q = new URLSearchParams({ geoCode, year: String(year), scenario });
  return requestJson(`/advisor/investment?${q.toString()}`, options);
}

/** Lấy danh sách chuyển đổi thay thế ngành theo nhiều địa bàn và khoảng thời gian. */
export function fetchTransitions({ geoCodes = [], fromYear = null, toYear = null } = {}, options = {}) {
  const q = new URLSearchParams();
  if (geoCodes.length > 0) q.set('geoCodes', geoCodes.join(','));
  if (fromYear !== null && fromYear !== undefined && fromYear !== '') q.set('fromYear', String(fromYear));
  if (toYear !== null && toYear !== undefined && toYear !== '') q.set('toYear', String(toYear));
  return requestJson(`/transitions?${q.toString()}`, options);
}

/** Lấy danh sách hồ sơ tri thức toàn văn theo trụ cột, địa bàn, thời kỳ và tìm kiếm ngữ nghĩa. */
export function fetchKnowledgeDossiers({ pillar = 'ALL', geoCode = 'ALL', era = 'ALL', q = '' } = {}, options = {}) {
  const params = new URLSearchParams();
  if (pillar && pillar !== 'ALL') params.set('pillar', pillar);
  if (geoCode && geoCode !== 'ALL') params.set('geoCode', geoCode);
  if (era && era !== 'ALL') params.set('era', era);
  if (q) params.set('q', q);
  return requestJson(`/knowledge/dossiers?${params.toString()}`, options);
}

/** Lấy danh sách tín hiệu ngành mới nổi. */
export function fetchEmergingSignals(geoCode = 'ALL') {
  return requestJson(`/knowledge/emerging?geoCode=${encodeURIComponent(geoCode)}`);
}

/** Nạp lại toàn bộ các gói tri thức JSON trong KnowledgeBase/. */
export function reloadKnowledgePacks() {
  return requestJson('/knowledge/reload-packs', { method: 'POST' });
}

/** Nạp và đọc hiểu toàn văn một báo cáo kinh tế mới xuống server DB. */
export function analyzeFullTextKnowledge(payload) {
  return requestJson('/knowledge/analyze-text', {
    method: 'POST',
    body: JSON.stringify(payload)
  });
}

/** Kích hoạt quét dữ liệu World Bank Open Data API v2. */
export function syncWorldBankScanner(payload = {}) {
  return requestJson('/scanner/sync', {
    method: 'POST',
    body: JSON.stringify(payload)
  });
}

/** Lấy nhật ký lịch sử các phiên quét tri thức. */
export function fetchScannerLogs(options = {}) {
  return requestJson('/scanner/logs?take=20', options);
}

/** Lấy trạng thái bộ quét dữ liệu World Bank Open Data API tự động. */
export function fetchScannerStatus(options = {}) {
  return requestJson('/scanner/status', options);
}

/** Lấy danh mục sản phẩm kinh tế chiến lược (64+ sản phẩm across 8 ngành & các thời kỳ). */
export function fetchProducts({ sectorCode = 'ALL', regionCode = '', era = 'ALL', q = '', verdict = 'ALL' } = {}, options = {}) {
  const params = new URLSearchParams();
  if (sectorCode && sectorCode !== 'ALL') params.set('sectorCode', sectorCode);
  if (regionCode && regionCode !== 'ALL') params.set('regionCode', regionCode);
  if (era && era !== 'ALL') params.set('era', era);
  if (q && q.trim()) params.set('q', q.trim());
  if (verdict && verdict !== 'ALL') params.set('verdict', verdict);
  return requestJson(`/products?${params.toString()}`, options);
}

/** Lấy chi tiết một sản phẩm theo mã định danh Code. */
export function fetchProductByCode(code) {
  return requestJson(`/products/${encodeURIComponent(code)}`);
}

/** Lấy hồ sơ chi tiết địa bàn gồm sản phẩm chủ lực (topProducts) và chỉ số ngành. */
export function fetchRegionDetail(geoCode, year = 2026, options = {}) {
  return requestJson(`/regions/${encodeURIComponent(geoCode)}/detail?year=${year}`, options);
}

/** Lấy hồ sơ 8 nhóm ngành, 28 phân ngành, chuyển đổi & dòng chảy xuất/nhập riêng của địa bàn. */
export function fetchRegionIndustries(geoCode, year = 2026, options = {}) {
  return requestJson(`/regions/${encodeURIComponent(geoCode)}/industries?year=${year}`, options);
}

/** Lấy snapshot dữ liệu thời gian thực (FX, Web3 Global Watch, Tin tức Kinh tế). */
export function fetchRealtimeSnapshot() {
  return requestJson('/realtime/snapshot');
}

/** Kích hoạt làm mới dữ liệu trực tiếp và phát qua SignalR Hub. */
export function refreshRealtimeSnapshot() {
  return requestJson('/realtime/refresh', { method: 'POST' });
}

/** Lấy thông số tổng quan hệ thống (/api/v1/health). */
export function fetchHealth(options = {}) {
  return requestJson('/health', options);
}

/** Lấy bộ chỉ số của 8 nhóm ngành tại một địa bàn và năm xác định. */
export function fetchSectorMetrics(geoCode, year = 2026) {
  return requestJson(`/flows/metrics?geoCode=${encodeURIComponent(geoCode)}&year=${year}`);
}

/** Lấy cấu hình MapTiler HD từ máy chủ (không lộ khóa API). */
export function fetchMapConfig(options = {}) {
  return requestJson('/map/config', options);
}

/** Lấy hồ sơ Chu kỳ Ngành 4 Giai đoạn, Tỷ lệ chuyển đổi (%) & Dữ liệu Sankey cho 1 địa bàn. */
export function fetchRegionLifecycle(geoCode, year = 2026, options = {}) {
  return requestJson(`/regions/${encodeURIComponent(geoCode)}/lifecycle?year=${year}`, options);
}

/** Lấy tóm tắt Chu kỳ & Tỷ lệ chuyển đổi của Toàn cầu và toàn bộ 46+ quốc gia. */
export function fetchLifecycleSummary(year = 2026, options = {}) {
  return requestJson(`/regions/lifecycle-summary?year=${year}`, options);
}

/** Lấy thống kê độ phủ 4 tầng hành chính (46 QG, 63 tỉnh VN, 10.051 xã/phường VN + OSM live). */
export function fetchAdminSummary(options = {}) {
  return requestJson('/admin/summary', options);
}

/** Lấy danh sách Tỉnh/Bang cấp 2 thuộc một quốc gia. */
export function fetchAdminProvinces(countryCode, options = {}) {
  return requestJson(`/admin/countries/${encodeURIComponent(countryCode)}/provinces`, options);
}

/** Lấy danh sách Quận/Huyện/TP cấp 3 thuộc một Tỉnh/Bang. */
export function fetchAdminDistricts(provinceCode, options = {}) {
  return requestJson(`/admin/provinces/${encodeURIComponent(provinceCode)}/districts`, options);
}

/** Lấy danh sách Xã/Phường/KCN cấp 4 thuộc một Quận/Huyện. */
export function fetchAdminWards(districtCode, options = {}) {
  return requestJson(`/admin/districts/${encodeURIComponent(districtCode)}/wards`, options);
}

/** Tìm kiếm địa bàn hành chính toàn cầu (hỗ trợ không dấu và OSM live 195 quốc gia khi live=true). */
export function searchAdminLocations({ q, country = '', live = false, limit = 25 } = {}, options = {}) {
  const params = new URLSearchParams();
  params.set('q', q || '');
  if (country) params.set('country', country);
  if (live) params.set('live', 'true');
  if (limit !== undefined && limit !== null) params.set('limit', String(limit));
  return requestJson(`/admin/search?${params.toString()}`, options);
}

/** Lấy hồ sơ vốn, luồng tiền và tái cấu trúc tổ chức tại một địa bàn hành chính cụ thể. */
export function fetchAdminLocationProfile(code, year = 2026, options = {}) {
  return requestJson(`/admin/location/${encodeURIComponent(code)}?year=${year}`, options);
}

/** Lấy dự báo chuyển dịch cơ cấu từng năm (2026–2036) cho Quốc gia, Tỉnh/Bang, Quận/Huyện hoặc Xã/Phường. */
export function fetchYearlyStructuralShift(
  code,
  { fromYear = 2026, toYear = 2036, scenario = 'baseline' } = {},
  options = {}
) {
  const params = new URLSearchParams({
    fromYear: String(fromYear),
    toYear: String(toYear),
    scenario: scenario || 'baseline'
  });
  return requestJson(`/regions/${encodeURIComponent(code)}/yearly-shift?${params.toString()}`, options);
}

/** Tải file báo cáo nhị phân (Excel .xlsx / PDF .pdf) từ /api/v1/export. */
export async function downloadMacroExport(endpoint, fallbackName) {
  const resp = await fetch(`${BASE}/export/${endpoint}`, { credentials: 'same-origin' });
  if (!resp.ok) {
    throw new Error(`HTTP ${resp.status}: Không thể xuất báo cáo`);
  }
  const blob = await resp.blob();
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fallbackName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/** Tải báo cáo bảng riêng của từng màn hình/tab (Excel .xlsx / PDF .pdf). */
export async function downloadMacroTableExport(kind, payload) {
  const ext = kind === 'pdf' ? 'table.pdf' : 'table.xlsx';
  const fallbackName = payload?.fileName || (kind === 'pdf' ? 'macroflow-screen.pdf' : 'macroflow-screen.xlsx');
  const resp = await fetch(`${BASE}/export/${ext}`, {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload || {})
  });
  if (!resp.ok) {
    throw new Error(`HTTP ${resp.status}: Không thể xuất báo cáo màn hình`);
  }
  const blob = await resp.blob();
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fallbackName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/** Kiểm tra phiên MiniSSO (/api/auth/session). */
export async function fetchSsoSession() {
  try {
    const resp = await fetch('/api/auth/session', { credentials: 'include' });
    if (!resp.ok) return { authenticated: false };
    return await resp.json();
  } catch {
    return { authenticated: false };
  }
}

/** Đăng xuất phiên MiniSSO (/api/auth/logout). */
export async function logoutSso() {
  const resp = await fetch('/api/auth/logout', { method: 'POST', credentials: 'include' });
  if (!resp.ok) return { ok: true, ssoLogoutUrl: null };
  return await resp.json().catch(() => ({ ok: true }));
}

/** Thêm mới sản phẩm kinh tế (Master CRUD). */
export function createProduct(payload) {
  return requestJson('/products', { method: 'POST', body: JSON.stringify(payload) });
}

/** Cập nhật sản phẩm kinh tế theo mã Code (Master CRUD). */
export function updateProduct(code, payload) {
  return requestJson(`/products/${encodeURIComponent(code)}`, { method: 'PUT', body: JSON.stringify(payload) });
}

/** Xóa sản phẩm kinh tế theo mã Code (Master CRUD). */
export function deleteProduct(code) {
  return requestJson(`/products/${encodeURIComponent(code)}`, { method: 'DELETE' });
}

/** Danh sách Hành lang dòng vốn phân trang chuẩn 15 / 25 / 50 (Master Corridors). */
export function fetchCorridorsPaged({ year = '', sector = 'ALL', q = '', page = 1, pageSize = 15 } = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (year !== '' && year !== null && year !== undefined) params.set('year', String(year));
  if (sector && sector !== 'ALL') params.set('sector', sector);
  if (q && q.trim()) params.set('q', q.trim());
  return requestJson(`/flows/corridors?${params.toString()}`);
}

export function createCorridor(payload) {
  return requestJson('/flows', { method: 'POST', body: JSON.stringify(payload) });
}

export function updateCorridor(id, payload) {
  return requestJson(`/flows/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export function deleteCorridor(id) {
  return requestJson(`/flows/${id}`, { method: 'DELETE' });
}

/** Simulator Cú sốc Vĩ mô Tương tác. */
export function fetchShockPresets() {
  return requestJson('/simulator/presets');
}

export function runShockSimulation(payload) {
  return requestJson('/simulator/shock', { method: 'POST', body: JSON.stringify(payload) });
}

/** Watchlist Tỷ giá / Hàng hóa / Cước & Cảnh báo ngưỡng. */
export function fetchWatchlistTelemetry() {
  return requestJson('/watchlist/telemetry');
}

export function fetchWatchlistRules({ q = '', category = 'ALL', page = 1, pageSize = 15 } = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (category && category !== 'ALL') params.set('category', category);
  if (q && q.trim()) params.set('q', q.trim());
  return requestJson(`/watchlist/rules?${params.toString()}`);
}

export function createWatchlistRule(payload) {
  return requestJson('/watchlist/rules', { method: 'POST', body: JSON.stringify(payload) });
}

export function updateWatchlistRule(id, payload) {
  return requestJson(`/watchlist/rules/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export function toggleWatchlistRule(id) {
  return requestJson(`/watchlist/rules/${id}/toggle`, { method: 'POST' });
}

export function deleteWatchlistRule(id) {
  return requestJson(`/watchlist/rules/${id}`, { method: 'DELETE' });
}

export function evaluateWatchlist() {
  return requestJson('/watchlist/evaluate', { method: 'POST' });
}

export function fetchWatchlistAlerts({ page = 1, pageSize = 15 } = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  return requestJson(`/watchlist/alerts?${params.toString()}`);
}

export function acknowledgeWatchlistAlert(id) {
  return requestJson(`/watchlist/alerts/${id}/ack`, { method: 'POST' });
}

export function bulkToggleWatchlistRules(ids, enabled) {
  return requestJson('/watchlist/rules/bulk-toggle', { method: 'POST', body: JSON.stringify({ ids, enabled }) });
}

export function bulkAcknowledgeWatchlistAlerts(ids) {
  return requestJson('/watchlist/alerts/bulk-ack', { method: 'POST', body: JSON.stringify({ ids }) });
}

/** Các tuyến dòng tiền lớn, tổng theo năm mốc và theo ngành cho trang tổng quan. */
export function fetchFlowOverview(year = 2026) {
  return requestJson(`/flows/overview?year=${year}`);
}

export function fetchWatchlistPulseDigest() {
  return requestJson('/watchlist/pulses/digest');
}

/** Tải Executive Macro Brief PDF hoặc Multi-Sheet Excel kèm tham số kịch bản Sốc. */
export function downloadScenarioExport(kind, shockParams) {
  const params = new URLSearchParams({
    geoCode: shockParams?.geoCode || 'VN',
    year: String(shockParams?.year ?? 2026),
    usdVndPct: String(shockParams?.usdVndChangePct ?? 5),
    cnyVndPct: String(shockParams?.cnyVndChangePct ?? 3),
    freightPct: String(shockParams?.freightSpikePct ?? 30),
    tariffPct: String(shockParams?.tariffShockPct ?? 15),
    oilPct: String(shockParams?.oilPriceChangePct ?? 8),
    rateBps: String(shockParams?.interestRateBps ?? 50)
  });
  const ext = kind === 'pdf' ? 'executive-brief.pdf' : 'scenario-brief.xlsx';
  const fallback = kind === 'pdf'
    ? `executive-macro-brief-${(shockParams?.geoCode || 'vn').toLowerCase()}.pdf`
    : `macro-scenario-brief-${(shockParams?.geoCode || 'vn').toLowerCase()}.xlsx`;
  return downloadMacroExport(`${ext}?${params.toString()}`, fallback);
}

/** Đường cong Lợi suất Trái phiếu & Chính sách Lãi suất NHTW Đa khu vực. */
export function fetchYieldCurves({ q = '', stance = 'ALL', page = 1, pageSize = 15 } = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (stance && stance !== 'ALL') params.set('stance', stance);
  if (q && q.trim()) params.set('q', q.trim());
  return requestJson(`/monetary/yield-curves?${params.toString()}`);
}

export function simulateYieldShift(payload) {
  return requestJson('/monetary/simulate-shift', {
    method: 'POST',
    body: JSON.stringify(payload)
  });
}

export async function downloadMonetaryExport(kind) {
  const ext = kind === 'pdf' ? 'export.pdf' : 'export.xlsx';
  const fallbackName = kind === 'pdf' ? 'macro-yield-curves.pdf' : 'macro-yield-curves.xlsx';
  const resp = await fetch(`${BASE}/monetary/${ext}`, { credentials: 'same-origin' });
  if (!resp.ok) {
    throw new Error(`HTTP ${resp.status}: Không thể xuất báo cáo Lãi suất NHTW`);
  }
  const blob = await resp.blob();
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = fallbackName;
  document.body.appendChild(a);
  a.click();
  a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/** Thao tác hàng loạt hợp nhất cho Watchlist Rules, Alerts & Corridors. */
export function executeWatchlistBulkAction(payload) {
  return requestJson('/watchlist/bulk-action', {
    method: 'POST',
    body: JSON.stringify(payload)
  });
}

/** BI Operations: Scheduled Pulses, Threshold Alert Rules, Drilldown, Views & Expiring Snapshots. */
export function fetchBiPulses() {
  return requestJson('/bi/pulses');
}

export function createBiPulse(payload) {
  return requestJson('/bi/pulses', { method: 'POST', body: JSON.stringify(payload) });
}

export function updateBiPulse(id, payload) {
  return requestJson(`/bi/pulses/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export function deleteBiPulse(id) {
  return requestJson(`/bi/pulses/${id}`, { method: 'DELETE' });
}

export function sendTestBiPulse(id) {
  return requestJson(`/bi/pulses/${id}/send-test`, { method: 'POST' });
}

export function fetchBiDigests(take = 30) {
  return requestJson(`/bi/digests?take=${encodeURIComponent(String(take))}`);
}

export function fetchBiAlertRules({ q = '', category = 'ALL', enabled = null, page = 1, pageSize = 15 } = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (category && category !== 'ALL') params.set('category', category);
  if (enabled !== null && enabled !== undefined) params.set('enabled', String(enabled));
  if (q && q.trim()) params.set('q', q.trim());
  return requestJson(`/bi/alert-rules?${params.toString()}`);
}

export function createBiAlertRule(payload) {
  return requestJson('/bi/alert-rules', { method: 'POST', body: JSON.stringify(payload) });
}

export function updateBiAlertRule(id, payload) {
  return requestJson(`/bi/alert-rules/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export function evaluateBiAlertRules() {
  return requestJson('/bi/alert-rules/evaluate', { method: 'POST' });
}

export function fetchBiAlertHistory({ page = 1, pageSize = 15 } = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  return requestJson(`/bi/alert-history?${params.toString()}`);
}

export function fetchBiDrilldown({ metric = 'flow_volume', dimension = 'sector', value = '', year = 2026, geoCode = '', scenario = 'baseline' } = {}) {
  const params = new URLSearchParams({
    metric: metric || 'flow_volume',
    dimension: dimension || 'sector',
    value: value || '',
    year: String(year ?? 2026),
    scenario: scenario || 'baseline'
  });
  if (geoCode) params.set('geoCode', geoCode);
  return requestJson(`/bi/drilldown?${params.toString()}`);
}

export function createBiSnapshot(payload) {
  return requestJson('/bi/snapshots', { method: 'POST', body: JSON.stringify(payload) });
}

export function fetchBiSnapshotByToken(token) {
  return requestJson(`/bi/snapshots/${encodeURIComponent(token)}`);
}

export function fetchBiViews({ appCode = 'macroflowatlas', screenKey = 'workspace' } = {}) {
  const params = new URLSearchParams({ appCode, screenKey });
  return requestJson(`/views?${params.toString()}`);
}

export function createBiView(payload) {
  return requestJson('/views', { method: 'POST', body: JSON.stringify(payload) });
}

export function pinBiView(id, isPinned) {
  return requestJson(`/views/${encodeURIComponent(id)}/pin`, {
    method: 'PATCH',
    body: JSON.stringify({ isPinned: Boolean(isPinned) })
  });
}

export function deleteBiView(id) {
  return requestJson(`/views/${encodeURIComponent(id)}`, { method: 'DELETE' });
}
