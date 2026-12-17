import { useCallback, useEffect, useMemo, useRef, useState } from 'react';

/**
 * Bảng màu chuẩn theo từng ngành + 2 màu ngữ nghĩa khi Focus Quốc gia (Xuất = Cam, Nhập = Xanh ngọc).
 */
export const SECTOR_COLORS = {
  SERVICES: '#38bdf8',
  ECONOMY: '#f59e0b',
  HEALTHCARE: '#f43f5e',
  SCIENCE: '#a855f7',
  CONSTRUCTION: '#fb923c',
  INDUSTRY: '#6366f1',
  AGRICULTURE: '#22c55e',
  ENERGY: '#eab308',
  TRANSPORT: '#06b6d4'
};

export const OUTBOUND_COLOR = '#f59e0b'; // Cam: Xuất khẩu / Dòng đi
export const INBOUND_COLOR = '#10b981';  // Xanh ngọc: Nhập khẩu / Vốn FDI vào
export const DOMESTIC_COLOR = '#38bdf8'; // Xanh da trời: Kết nối nội địa
export const EMERGING_2036_COLOR = '#00f5d4'; // Ngọc sáng: Tuyến mới 2031–2036
export const SURGING_2036_COLOR = '#34d399';  // Xanh lục sáng: Bứt phá mạnh vs 2026
export const DECLINING_2036_COLOR = '#f43f5e'; // Đỏ san hô nét đứt: Thu hẹp / Thay thế vs 2026

const GLOBAL_HUB_ORDER = ['US', 'CN', 'DE', 'GB', 'JP', 'KR', 'SG', 'RU', 'AE', 'IN', 'VN', 'BR', 'AU'];

const FLOW_TYPE_OPTIONS = [
  { code: 'ALL', label: 'Tất cả' },
  { code: 'FDI_CAPITAL', label: 'Vốn FDI & Đầu tư' },
  { code: 'INFRASTRUCTURE', label: 'Hạ tầng & KCN' },
  { code: 'TECH_AI', label: 'Chip & AI' },
  { code: 'TRADE_GOODS', label: 'Thương mại' },
  { code: 'TRANSPORT_LOGISTICS', label: 'Vận tải & Logistics' }
];

function FlowTypeIcon({ code }) {
  switch (code) {
    case 'FDI_CAPITAL':
      return (
        <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <circle cx="12" cy="12" r="9" />
          <path d="M14.5 9a2.5 2.5 0 0 0-5 0c0 1.5 2.5 2 2.5 2s2.5.5 2.5 2a2.5 2.5 0 0 1-5 0" />
          <path d="M12 6v12" />
        </svg>
      );
    case 'INFRASTRUCTURE':
      return (
        <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <path d="M3 20h18" />
          <path d="M6 20V8l6-4 6 4v12" />
          <path d="M10 20v-5h4v5" />
        </svg>
      );
    case 'TECH_AI':
      return (
        <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <rect x="7" y="7" width="10" height="10" rx="2" />
          <path d="M9 1v3M15 1v3M9 20v3M15 20v3M1 9h3M1 15h3M20 9h3M20 15h3" />
        </svg>
      );
    case 'TRADE_GOODS':
      return (
        <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <path d="M3 7h13l5 5v5h-3" />
          <circle cx="7.5" cy="17.5" r="2.5" />
          <circle cx="16.5" cy="17.5" r="2.5" />
          <path d="M3 7v10h2" />
        </svg>
      );
    case 'TRANSPORT_LOGISTICS':
      return (
        <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <path d="M2 20c2 1 4 1 6 0s4-1 6 0 4 1 6 0" />
          <path d="M4 17l-1-5h18l-2 5" />
          <path d="M7 12V7h7v5" />
          <path d="M14 9h4v3" />
          <path d="M10 7V4h3v3" />
        </svg>
      );
    default:
      return (
        <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <circle cx="12" cy="12" r="9" />
          <path d="M3.6 9h16.8M3.6 15h16.8M12 3a14 14 0 0 0 0 18M12 3a14 14 0 0 1 0 18" />
        </svg>
      );
  }
}

function isGeoMatch(code, sel) {
  if (!code || !sel) return false;
  const c = code.toUpperCase();
  const s = sel.toUpperCase();
  return c === s || c.startsWith(`${s}-`);
}

function classifyEdgeDirection(edge, sel) {
  if (!sel || sel === 'WORLD' || sel.startsWith('REG-')) {
    return { matches: false, isOutbound: false, isInbound: false, isDomestic: false };
  }
  const srcMatch = isGeoMatch(edge.sourceGeoCode, sel);
  const tgtMatch = isGeoMatch(edge.targetGeoCode, sel);
  if (srcMatch && tgtMatch) {
    return { matches: true, isOutbound: false, isInbound: false, isDomestic: true };
  }
  if (srcMatch) {
    return { matches: true, isOutbound: true, isInbound: false, isDomestic: false };
  }
  if (tgtMatch) {
    return { matches: true, isOutbound: false, isInbound: true, isDomestic: false };
  }
  return { matches: false, isOutbound: false, isInbound: false, isDomestic: false };
}

const WIND_COUNT = 1400;
const FIELD_COLS = 48;
const FIELD_ROWS = 30;
const HEAT_COLS = 64;
const HEAT_ROWS = 38;

const THERMAL_STOPS = [
  { t: 0.0, c: [12, 30, 74] },   // #0c1e4a deep navy
  { t: 0.25, c: [2, 132, 199] }, // #0284c7 sapphire
  { t: 0.52, c: [16, 185, 129] },// #10b981 emerald
  { t: 0.78, c: [245, 158, 11] },// #f59e0b amber
  { t: 1.0, c: [244, 63, 94] }   // #f43f5e coral/magenta
];

function sampleThermalRgb(norm) {
  const t = Math.max(0, Math.min(1, norm));
  for (let i = 0; i < THERMAL_STOPS.length - 1; i++) {
    const a = THERMAL_STOPS[i];
    const b = THERMAL_STOPS[i + 1];
    if (t >= a.t && t <= b.t) {
      const f = (t - a.t) / Math.max(0.0001, b.t - a.t);
      return [
        Math.round(a.c[0] + (b.c[0] - a.c[0]) * f),
        Math.round(a.c[1] + (b.c[1] - a.c[1]) * f),
        Math.round(a.c[2] + (b.c[2] - a.c[2]) * f)
      ];
    }
  }
  return THERMAL_STOPS[THERMAL_STOPS.length - 1].c;
}

function hexToRgb(hex) {
  const clean = String(hex || '#38bdf8').replace('#', '');
  if (clean.length === 3) {
    return [
      parseInt(clean[0] + clean[0], 16) || 56,
      parseInt(clean[1] + clean[1], 16) || 189,
      parseInt(clean[2] + clean[2], 16) || 248
    ];
  }
  if (clean.length >= 6) {
    return [
      parseInt(clean.slice(0, 2), 16) || 56,
      parseInt(clean.slice(2, 4), 16) || 189,
      parseInt(clean.slice(4, 6), 16) || 248
    ];
  }
  return [56, 189, 248];
}

function evalQuad(p0, ctrl, p1, t) {
  const mt = 1 - t;
  return {
    x: mt * mt * p0.x + 2 * mt * t * ctrl.x + t * t * p1.x,
    y: mt * mt * p0.y + 2 * mt * t * ctrl.y + t * t * p1.y
  };
}

function evalQuadTangent(p0, ctrl, p1, t) {
  const mt = 1 - t;
  return {
    dx: 2 * mt * (ctrl.x - p0.x) + 2 * t * (p1.x - ctrl.x),
    dy: 2 * mt * (ctrl.y - p0.y) + 2 * t * (p1.y - ctrl.y)
  };
}

function pointToSegmentDistSq(px, py, ax, ay, bx, by) {
  const abx = bx - ax;
  const aby = by - ay;
  const apx = px - ax;
  const apy = py - ay;
  const abLenSq = abx * abx + aby * aby;
  if (abLenSq <= 1e-6) {
    return apx * apx + apy * apy;
  }
  const t = Math.max(0, Math.min(1, (apx * abx + apy * aby) / abLenSq));
  const cx = ax + t * abx;
  const cy = ay + t * aby;
  const dx = px - cx;
  const dy = py - cy;
  return dx * dx + dy * dy;
}

function safeHttpsUrl(url) {
  if (!url || typeof url !== 'string') return null;
  const trimmed = url.trim();
  if (!/^https:\/\//i.test(trimmed)) return null;
  try {
    const parsed = new URL(trimmed);
    return parsed.protocol === 'https:' ? parsed.href : null;
  } catch {
    return null;
  }
}

const POPUP_CLOSE_DELAY_MS = 300;
const CURVE_HIT_SEGMENTS = 24;
const MIN_CURVE_HIT_RADIUS_PX = 18;

function drawArrowHead(ctx, x, y, angle, size, color, alpha) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(angle);
  ctx.beginPath();
  ctx.moveTo(size, 0);
  ctx.lineTo(-size * 0.82, -size * 0.56);
  ctx.lineTo(-size * 0.42, 0);
  ctx.lineTo(-size * 0.82, size * 0.56);
  ctx.closePath();
  ctx.fillStyle = color;
  ctx.globalAlpha = alpha;
  ctx.fill();
  ctx.restore();
}

function computeControlPoint(pStart, pEnd, idxSeed) {
  const dx = pEnd.x - pStart.x;
  const dy = pEnd.y - pStart.y;
  const dist = Math.hypot(dx, dy) || 1;
  const curveSign = idxSeed % 2 === 0 ? 1 : -1;
  const arcOffset = Math.min(115, dist * 0.22) * curveSign;
  const nx = -dy / dist;
  const ny = dx / dist;
  return {
    dist,
    ctrl: {
      x: (pStart.x + pEnd.x) * 0.5 + nx * arcOffset,
      y: (pStart.y + pEnd.y) * 0.5 + ny * arcOffset
    }
  };
}

function rectsOverlap(a, b, pad = 8) {
  return !(
    a.x + a.w + pad < b.x ||
    b.x + b.w + pad < a.x ||
    a.y + a.h + pad < b.y ||
    b.y + b.h + pad < a.y
  );
}

function formatShortCountryName(node, fallbackCode) {
  const raw = node?.name || fallbackCode || '';
  if (raw === 'Liên bang Nga') return 'Nga';
  if (raw === 'Vương quốc Anh') return 'Anh';
  return raw;
}

function formatBillionUsd(val) {
  const n = Number(val || 0);
  if (n >= 100) return `$${Math.round(n)}B`;
  if (n >= 10) return `$${n.toFixed(0)}B`;
  return `$${n.toFixed(1)}B`;
}

/**
 * Động cơ Dòng chảy Windy.com v4:
 * 1. Heatmap Nhiệt Kinh tế Nội suy IDW liên tục (5 tầng màu Windy Thermal, blend 'screen' 0.34)
 * 2. Trường Vector 2D 48x30 + 1.400 hạt dòng chảy Jet-Stream chạy trên offscreen trail fade canvas (destination-in 0.91)
 * 3. Hành lang Bezier phát sáng + xung năng lượng + Hover Tooltip Card + Nhãn chống chồng lấn
 * 4. 4 nút bật/tắt lớp trực quan ngay trên HUD góc dưới trái.
 */
export default function WindyFlowCanvas({
  map,
  flows,
  year = 2026,
  onYearChange,
  onOpenServiceShiftPanel,
  onOpenGeopoliticsPanel,
  activeSector,
  flowTypeFilter = 'ALL',
  onFlowTypeChange,
  selectedGeoCode,
  selectedProduct,
  allNodes = [],
  visibleMarkers = [],
  lifecycleSummaryMap = null,
  isDarkBasemap = true,
  leftSafePx = 336,
  rightSafePx = 548,
  leftDockOpen = true,
  showCountryBadges = true,
  onToggleCountryBadges,
  onSelectFlowBadge,
  activeAdminTarget = null
}) {
  const heatCanvasRef = useRef(null);
  const canvasRef = useRef(null);
  const trailCanvasRef = useRef(null);
  const offHeatCanvasRef = useRef(null);
  const drawHeatmapRef = useRef(null);
  const rebuildFieldRef = useRef(null);
  const vectorFieldRef = useRef(null);
  const hitCurvesRef = useRef([]);

  const [showWindy, setShowWindy] = useState(true);
  const [showHeatmap, setShowHeatmap] = useState(true);
  const [showCorridors, setShowCorridors] = useState(true);

  const showWindyRef = useRef(showWindy);
  showWindyRef.current = showWindy;
  const showHeatmapRef = useRef(showHeatmap);
  showHeatmapRef.current = showHeatmap;
  const showCorridorsRef = useRef(showCorridors);
  showCorridorsRef.current = showCorridors;

  const flowsRef = useRef(flows);
  flowsRef.current = flows;
  const yearRef = useRef(year);
  yearRef.current = year;
  const isForecastYear = year >= 2027;
  const selectedGeoRef = useRef(selectedGeoCode);
  selectedGeoRef.current = selectedGeoCode;
  const selectedProdRef = useRef(selectedProduct);
  selectedProdRef.current = selectedProduct;
  const markersRef = useRef(visibleMarkers);
  markersRef.current = visibleMarkers;
  const summaryMapRef = useRef(lifecycleSummaryMap);
  summaryMapRef.current = lifecycleSummaryMap;
  const darkRef = useRef(isDarkBasemap);
  darkRef.current = isDarkBasemap;
  const safeInsetsRef = useRef({ left: leftSafePx, right: rightSafePx });
  safeInsetsRef.current = { left: leftSafePx, right: rightSafePx };

  const nodeMap = useMemo(() => {
    const m = new Map();
    (allNodes || []).forEach((n) => {
      if (n?.code) m.set(n.code.toUpperCase(), n);
    });
    return m;
  }, [allNodes]);

  const nodeMapRef = useRef(nodeMap);
  nodeMapRef.current = nodeMap;

  const [corridorBadges, setCorridorBadges] = useState([]);
  const [hoveredEdgeInfo, setHoveredEdgeInfo] = useState(null);
  const [isPopupPinned, setIsPopupPinned] = useState(false);
  const [targetPinPos, setTargetPinPos] = useState(null);
  const hoveredEdgeIdRef = useRef(null);
  const isPopupPinnedRef = useRef(false);
  isPopupPinnedRef.current = isPopupPinned;
  const isMouseInPopupRef = useRef(false);
  const closeTimerRef = useRef(null);

  const clearCloseTimer = useCallback(() => {
    if (closeTimerRef.current) {
      clearTimeout(closeTimerRef.current);
      closeTimerRef.current = null;
    }
  }, []);

  const closePopupImmediately = useCallback(() => {
    clearCloseTimer();
    isMouseInPopupRef.current = false;
    isPopupPinnedRef.current = false;
    setIsPopupPinned(false);
    hoveredEdgeIdRef.current = null;
    setHoveredEdgeInfo(null);
  }, [clearCloseTimer]);

  const scheduleClosePopup = useCallback(() => {
    if (isPopupPinnedRef.current || isMouseInPopupRef.current) return;
    if (closeTimerRef.current) return;
    closeTimerRef.current = setTimeout(() => {
      closeTimerRef.current = null;
      if (isPopupPinnedRef.current || isMouseInPopupRef.current) return;
      hoveredEdgeIdRef.current = null;
      setHoveredEdgeInfo(null);
    }, POPUP_CLOSE_DELAY_MS);
  }, []);

  const computePopupAnchor = useCallback((ptX, ptY) => {
    const mapSize = map?.getSize?.();
    const viewW = mapSize?.x || (typeof window !== 'undefined' ? window.innerWidth : 1280);
    const viewH = mapSize?.y || (typeof window !== 'undefined' ? window.innerHeight : 820);
    const popupW = Math.min(392, Math.max(300, viewW - 24));
    const maxPopupH = Math.min(500, Math.max(280, viewH - 196));

    // Đặt sát con trỏ (+10px) để di chuột thẳng vào popup mượt mà trong 300ms; tránh đè lên thanh trên (90px) và timeline dưới (104px)
    let left = ptX + 10;
    if (left + popupW > viewW - 14) {
      left = Math.max(12, ptX - popupW - 10);
    }
    const maxTop = Math.max(90, viewH - maxPopupH - 104);
    const top = Math.max(90, Math.min(ptY - 80, maxTop));
    return { left, top };
  }, [map]);

  useEffect(() => {
    if (!map || !activeAdminTarget || !Number.isFinite(Number(activeAdminTarget.lat)) || !Number.isFinite(Number(activeAdminTarget.lng))) {
      setTargetPinPos(null);
      return;
    }
    const updatePin = () => {
      const pt = map.latLngToContainerPoint([Number(activeAdminTarget.lat), Number(activeAdminTarget.lng)]);
      const size = map.getSize();
      const visible = pt.x >= -40 && pt.x <= size.x + 40 && pt.y >= 40 && pt.y <= size.y + 40;
      setTargetPinPos({ x: pt.x, y: pt.y, visible });
    };
    updatePin();
    map.on('move zoom moveend zoomend resize', updatePin);
    return () => {
      map.off('move zoom moveend zoomend resize', updatePin);
    };
  }, [map, activeAdminTarget]);

  const forecastSummary = useMemo(() => {
    const list = flows || [];
    if (year < 2027 || list.length === 0) return null;
    let emerging = 0;
    let surging = 0;
    let declining = 0;
    let totalNow = 0;
    let total2026 = 0;
    for (const e of list) {
      const st = (e.shiftStatus || 'STABLE').toUpperCase();
      if (st === 'EMERGING_2036') emerging += 1;
      else if (st === 'SURGING') surging += 1;
      else if (st === 'DECLINING') declining += 1;
      totalNow += Number(e.volumeBillionUsd || 0);
      total2026 += Number(e.baseline2026VolumeUsdBn || e.volumeBillionUsd || 0);
    }
    const deltaPct = total2026 > 0 ? ((totalNow - total2026) / total2026) * 100 : 0;
    return {
      emerging,
      surging,
      declining,
      totalNow,
      total2026,
      deltaPct,
      totalCount: list.length
    };
  }, [flows, year]);

  const displayFlows = useMemo(() => {
    const list = [...(flows || [])].sort(
      (a, b) => (b.volumeBillionUsd || 0) - (a.volumeBillionUsd || 0) || (b.flowIntensity || 0) - (a.flowIntensity || 0)
    );
    const sel = (selectedGeoCode || 'WORLD').toUpperCase();
    if (sel === 'WORLD' || sel.startsWith('REG-')) {
      const picked = [];
      const seenIds = new Set();

      // Ở giai đoạn dự báo 2027–2036: luôn hiển thị nổi bật các tuyến mới EMERGING_2036 và các tuyến thu hẹp DECLINING để khác biệt rõ so với 2026
      if (year >= 2027) {
        const emergingList = list.filter((e) => e.shiftStatus === 'EMERGING_2036');
        for (const edge of emergingList) {
          if (picked.length >= 14) break;
          if (!seenIds.has(edge.id)) {
            picked.push(edge);
            seenIds.add(edge.id);
          }
        }
        const decliningList = list.filter((e) => e.shiftStatus === 'DECLINING');
        let decAdded = 0;
        for (const edge of decliningList) {
          if (decAdded >= 10 || picked.length >= 24) break;
          if (!seenIds.has(edge.id)) {
            picked.push(edge);
            seenIds.add(edge.id);
            decAdded += 1;
          }
        }
      }

      // Đảm bảo đa cực cân bằng trên góc nhìn Toàn cầu: tối đa 4 luồng xuất mạnh nhất mỗi đầu mối lớn (Mỹ, Trung Quốc, Đức, VN...)
      for (const hub of GLOBAL_HUB_ORDER) {
        let countForHub = 0;
        for (const edge of list) {
          if (countForHub >= 4 || picked.length >= 52) break;
          if (seenIds.has(edge.id)) continue;
          if (edge.sourceGeoCode?.toUpperCase() === hub) {
            picked.push(edge);
            seenIds.add(edge.id);
            countForHub += 1;
          }
        }
      }

      for (const edge of list) {
        if (picked.length >= 52) break;
        if (!seenIds.has(edge.id)) {
          picked.push(edge);
          seenIds.add(edge.id);
        }
      }

      return picked;
    }

    const connectedAll = list.filter((e) => classifyEdgeDirection(e, sel).matches);
    const maxFocusEdges = 64;
    let connected = connectedAll;
    if (connectedAll.length > maxFocusEdges) {
      const outEdges = [];
      const inEdges = [];
      const domEdges = [];
      for (const edge of connectedAll) {
        const dir = classifyEdgeDirection(edge, sel);
        if (dir.isDomestic) domEdges.push(edge);
        else if (dir.isOutbound) outEdges.push(edge);
        else if (dir.isInbound) inEdges.push(edge);
      }

      // Ưu tiên phủ ít nhất 1 luồng FDI ngoại đầu bảng cho MỌI tỉnh/đích con khác nhau (tránh bỏ sót các tỉnh FDI như VN-VT, VN-LA, VN-DN, VN-CT, VN-KH)
      const balanced = [];
      const seen = new Set();
      const coveredTargets = new Set();
      for (const edge of inEdges) {
        const tgtKey = (edge.targetGeoCode || '').toUpperCase();
        if (tgtKey && !coveredTargets.has(tgtKey) && balanced.length < maxFocusEdges) {
          balanced.push(edge);
          seen.add(edge.id);
          coveredTargets.add(tgtKey);
        }
      }

      const maxLen = Math.max(outEdges.length, inEdges.length, domEdges.length);
      for (let i = 0; i < maxLen && balanced.length < maxFocusEdges; i++) {
        for (const bucket of [inEdges, outEdges, domEdges]) {
          if (i < bucket.length && balanced.length < maxFocusEdges && !seen.has(bucket[i].id)) {
            balanced.push(bucket[i]);
            seen.add(bucket[i].id);
          }
        }
      }
      connected = balanced;
    }

    const connectedIds = new Set(connected.map((e) => e.id));
    const background = list.filter((e) => !connectedIds.has(e.id)).slice(0, 18);
    return [...background, ...connected];
  }, [flows, selectedGeoCode, year]);

  const displayFlowsRef = useRef(displayFlows);
  displayFlowsRef.current = displayFlows;

  const computeBadges = useCallback(() => {
    if (!map || !showCorridorsRef.current) {
      setCorridorBadges([]);
      return;
    }
    const size = map.getSize();
    const width = size?.x || 0;
    const height = size?.y || 0;
    if (width <= 0 || height <= 0) {
      setCorridorBadges([]);
      return;
    }
    const currentFlows = displayFlowsRef.current || [];
    const sel = (selectedGeoRef.current || 'WORLD').toUpperCase();
    const isFocusCountry = sel !== 'WORLD' && !sel.startsWith('REG-');

    const { left: safeLeft, right: safeRight } = safeInsetsRef.current;
    const minX = Math.min(width * 0.42, safeLeft);
    const maxX = Math.max(minX + 160, width - safeRight);
    const minY = 98;
    const maxY = Math.max(180, height - 138);

    const candidates = isFocusCountry
      ? currentFlows.filter((e) => classifyEdgeDirection(e, sel).matches)
      : currentFlows;

    const sortedCandidates = [...candidates].sort(
      (a, b) => (b.volumeBillionUsd || 0) - (a.volumeBillionUsd || 0)
    );

    // Đan xen các nhóm hướng (Xuất đi / Vào FDI / Nội địa) và khử trùng theo cặp nguồn->đích để nhãn rõ ràng, cân bằng
    let ranked = sortedCandidates;
    if (isFocusCountry && sortedCandidates.length > 1) {
      const inboundBucket = [];
      const outboundBucket = [];
      const domesticBucket = [];
      for (const edge of sortedCandidates) {
        const dir = classifyEdgeDirection(edge, sel);
        if (dir.isInbound) inboundBucket.push(edge);
        else if (dir.isOutbound) outboundBucket.push(edge);
        else if (dir.isDomestic) domesticBucket.push(edge);
      }
      const interleaved = [];
      const isVietnamFocus = sel === 'VN' || sel.startsWith('VN-');
      const orderedBuckets = isVietnamFocus
        ? [inboundBucket, domesticBucket, outboundBucket]
        : [outboundBucket, inboundBucket, domesticBucket];
      const maxLen = Math.max(inboundBucket.length, outboundBucket.length, domesticBucket.length);
      for (let i = 0; i < maxLen; i++) {
        for (const bucket of orderedBuckets) {
          if (i < bucket.length) interleaved.push(bucket[i]);
        }
      }
      ranked = interleaved;
    } else if (!isFocusCountry && sortedCandidates.length > 1) {
      const hubBuckets = GLOBAL_HUB_ORDER.map((hub) =>
        sortedCandidates.filter((e) => e.sourceGeoCode?.toUpperCase() === hub)
      );
      const interleaved = [];
      const seen = new Set();
      const maxLen = Math.max(0, ...hubBuckets.map((b) => b.length));
      for (let i = 0; i < maxLen; i++) {
        for (const bucket of hubBuckets) {
          if (i < bucket.length && !seen.has(bucket[i].id)) {
            interleaved.push(bucket[i]);
            seen.add(bucket[i].id);
          }
        }
      }
      for (const edge of sortedCandidates) {
        if (!seen.has(edge.id)) interleaved.push(edge);
      }
      ranked = interleaved;
    }

    const curZoom = map.getZoom();
    const placed = (markersRef.current || [])
      .map((m) => {
        if (!Number.isFinite(m.lat) || !Number.isFinite(m.lng)) return null;
        const pt = map.latLngToContainerPoint([m.lat, m.lng]);
        const isBigLabel = curZoom >= 4.5 || m.code?.toUpperCase() === sel;
        return isBigLabel
          ? { x: pt.x - 24, y: pt.y - 12, w: 112, h: 24 }
          : { x: pt.x - 14, y: pt.y - 10, w: 32, h: 20 };
      })
      .filter(Boolean);

    // Vùng cấm đặt nhãn hành lang đè lên cụm thanh lọc HUD góc dưới trái (.windy-hud-stack cao ~134px từ bottom: 94px)
    const hudLeft = safeLeft >= 300 ? 320 : 8;
    placed.push({
      x: hudLeft,
      y: Math.max(minY, height - 232),
      w: Math.min(680, Math.max(360, maxX - hudLeft)),
      h: 146
    });

    const badges = [];
    const seenPairs = new Set();
    const maxBadges = isFocusCountry ? 9 : 6;
    const COLLISION_PAD = isFocusCountry ? 6 : 8;
    const nMap = nodeMapRef.current;

    for (let i = 0; i < ranked.length && badges.length < maxBadges; i++) {
      const edge = ranked[i];
      if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
          !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
        continue;
      }
      const pairKey = `${(edge.sourceGeoCode || '').toUpperCase()}->${(edge.targetGeoCode || '').toUpperCase()}`;
      if (seenPairs.has(pairKey)) continue;

      const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
      const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);
      const dist = Math.hypot(pEnd.x - pStart.x, pEnd.y - pStart.y);
      if (dist < 56) continue;

      const { ctrl } = computeControlPoint(pStart, pEnd, edge.id || i);
      const candidateTs = isFocusCountry
        ? [0.52, 0.38, 0.66, 0.28, 0.76, 0.22, 0.82]
        : [0.5, 0.36, 0.64, 0.25, 0.75];

      const srcNode = nMap.get(edge.sourceGeoCode?.toUpperCase());
      const tgtNode = nMap.get(edge.targetGeoCode?.toUpperCase());
      const srcName = formatShortCountryName(srcNode, edge.sourceGeoCode);
      const tgtName = formatShortCountryName(tgtNode, edge.targetGeoCode);
      const volText = formatBillionUsd(edge.volumeBillionUsd);
      const isFc = (yearRef.current || 2026) >= 2027;
      const shiftSt = (edge.shiftStatus || 'STABLE').toUpperCase();
      const deltaVs26 = Number(edge.volumeChangePctVs2026 || 0);
      const deltaSuffix = isFc && Math.abs(deltaVs26) >= 5
        ? (shiftSt === 'EMERGING_2036'
          ? ` · ✨+${Math.round(deltaVs26)}%`
          : deltaVs26 > 0
            ? ` · ▲+${Math.round(deltaVs26)}%`
            : ` · ▼${Math.round(deltaVs26)}%`)
        : '';
      const label = `${srcName} ➔ ${tgtName} · ${volText}${deltaSuffix}`;

      const dir = classifyEdgeDirection(edge, sel);
      const color = isFc && shiftSt === 'EMERGING_2036'
        ? EMERGING_2036_COLOR
        : isFc && shiftSt === 'DECLINING'
          ? DECLINING_2036_COLOR
          : isFocusCountry
            ? (dir.isOutbound ? OUTBOUND_COLOR : dir.isInbound ? INBOUND_COLOR : dir.isDomestic ? DOMESTIC_COLOR : '#38bdf8')
            : isFc && shiftSt === 'SURGING'
              ? SURGING_2036_COLOR
              : (SECTOR_COLORS[edge.sectorCode] || '#38bdf8');

      const estW = Math.min(268, Math.max(128, label.length * 6.4 + 28));
      const estH = 24;

      for (const tPos of candidateTs) {
        const mid = evalQuad(pStart, ctrl, pEnd, tPos);
        const rx = mid.x - estW / 2;
        const ry = mid.y - estH / 2;

        if (rx < minX || rx + estW > maxX || ry < minY || ry + estH > maxY) {
          continue;
        }
        const box = { x: rx, y: ry, w: estW, h: estH };
        if (placed.some((p) => rectsOverlap(p, box, COLLISION_PAD))) {
          continue;
        }

        placed.push(box);
        seenPairs.add(pairKey);
        badges.push({
          id: edge.id,
          x: mid.x,
          y: mid.y,
          color,
          directionType: dir.isOutbound ? 'outbound' : dir.isInbound ? 'inbound' : dir.isDomestic ? 'domestic' : 'global',
          label,
          volume: edge.volumeBillionUsd,
          edge,
          topProduct: edge.featuredProducts?.[0] || null
        });
        break;
      }
    }

    setCorridorBadges(badges);
  }, [map]);

  const computeBadgesRef = useRef(computeBadges);
  computeBadgesRef.current = computeBadges;

  useEffect(() => {
    computeBadges();
  }, [leftSafePx, rightSafePx, computeBadges]);

  useEffect(() => {
    clearCloseTimer();
    hoveredEdgeIdRef.current = null;
    isMouseInPopupRef.current = false;
    isPopupPinnedRef.current = false;
    setIsPopupPinned(false);
    setHoveredEdgeInfo(null);
    computeBadges();
    drawHeatmapRef.current?.();
    rebuildFieldRef.current?.();
  }, [displayFlows, activeSector, flowTypeFilter, selectedGeoCode, selectedProduct, visibleMarkers, showCorridors, showHeatmap, showWindy, lifecycleSummaryMap, computeBadges, clearCloseTimer]);

  useEffect(() => {
    if (!map || !canvasRef.current || !heatCanvasRef.current) return;

    const heatCanvas = heatCanvasRef.current;
    const hCtx = heatCanvas.getContext('2d');
    const canvas = canvasRef.current;
    const ctx = canvas.getContext('2d');
    if (!ctx || !hCtx) return;

    if (!trailCanvasRef.current) {
      trailCanvasRef.current = document.createElement('canvas');
    }
    const trailCanvas = trailCanvasRef.current;
    const tCtx = trailCanvas.getContext('2d');

    if (!offHeatCanvasRef.current) {
      offHeatCanvasRef.current = document.createElement('canvas');
      offHeatCanvasRef.current.width = HEAT_COLS;
      offHeatCanvasRef.current.height = HEAT_ROWS;
    }
    const offHeatCanvas = offHeatCanvasRef.current;
    const ohCtx = offHeatCanvas.getContext('2d');

    let animId = 0;
    let tick = 0;
    const pulseOffsets = Array.from({ length: 12 }, (_, i) => i / 12);

    // 1.400 hạt Jet-Stream liên tục chạy theo trường vector 2D 48x30
    const windParticles = Array.from({ length: WIND_COUNT }, (_, i) => ({
      x: ((i * 79) % 1600),
      y: ((i * 149) % 1000),
      age: (i * 13) % 90,
      maxAge: 55 + (i % 50),
      speedScale: 0.78 + (i % 7) * 0.14
    }));

    let lastCssW = 0;
    let lastCssH = 0;

    // Xây dựng trường vector 2D (48x30) nội suy từ tất cả hành lang đang hiển thị
    const rebuildVectorField = () => {
      const size = map.getSize();
      if (!size || size.x <= 0 || size.y <= 0) return;
      const width = Math.max(1, size.x);
      const height = Math.max(1, size.y);
      const currentFlows = displayFlowsRef.current || [];
      const selGeo = (selectedGeoRef.current || 'WORLD').toUpperCase();
      const isFocusCountry = selGeo !== 'WORLD' && !selGeo.startsWith('REG-');

      const hasAnyMatchingFlow =
        isFocusCountry && currentFlows.some((e) => classifyEdgeDirection(e, selGeo).matches);

      // Thu thập các điểm tiếp tuyến dọc theo đường cong Bezier của mỗi luồng
      const samples = [];
      for (let i = 0; i < currentFlows.length; i++) {
        const edge = currentFlows[i];
        if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
            !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
          continue;
        }
        const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
        const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);
        const dist = Math.hypot(pEnd.x - pStart.x, pEnd.y - pStart.y);
        if (dist < 10) continue;

        const dir = classifyEdgeDirection(edge, selGeo);
        const matchesGeo = dir.matches;

        // Khi Focus 1 quốc gia, ưu tiên cực mạnh luồng Xuất (cam), Nhập FDI (xanh ngọc) và Nội địa (xanh dương)
        if (hasAnyMatchingFlow && !matchesGeo) {
          continue;
        }

        const isFcMode = (yearRef.current || 2026) >= 2027;
        const shiftSt = (edge.shiftStatus || 'STABLE').toUpperCase();
        const colorHex = isFcMode && shiftSt === 'EMERGING_2036'
          ? EMERGING_2036_COLOR
          : isFcMode && shiftSt === 'DECLINING'
            ? DECLINING_2036_COLOR
            : isFocusCountry && matchesGeo
              ? (dir.isOutbound ? OUTBOUND_COLOR : dir.isInbound ? INBOUND_COLOR : DOMESTIC_COLOR)
              : isFcMode && shiftSt === 'SURGING'
                ? SURGING_2036_COLOR
                : (SECTOR_COLORS[edge.sectorCode] || '#38bdf8');
        const rgb = hexToRgb(colorHex);

        const { ctrl } = computeControlPoint(pStart, pEnd, edge.id || i);
        const shiftWeightBoost = isFcMode
          ? (shiftSt === 'EMERGING_2036' ? 1.55 : shiftSt === 'SURGING' ? 1.25 : shiftSt === 'DECLINING' ? 0.55 : 0.9)
          : 1.0;
        const volWeight = Math.max(0.6, Math.sqrt(Math.max(4, Number(edge.volumeBillionUsd || 15))) * 0.28) * (matchesGeo ? 2.4 : 1.0) * shiftWeightBoost;
        const speedBase = (1.45 + Math.min(2.2, (Number(edge.flowIntensity || 65) / 100) * 1.9)) * (isFcMode && shiftSt === 'DECLINING' ? 0.65 : isFcMode && shiftSt === 'EMERGING_2036' ? 1.28 : 1.0);

        for (let s = 0; s <= 6; s++) {
          const t = s / 6;
          const pt = evalQuad(pStart, ctrl, pEnd, t);
          if (pt.x < -120 || pt.x > width + 120 || pt.y < -120 || pt.y > height + 120) continue;
          const tan = evalQuadTangent(pStart, ctrl, pEnd, t);
          const mag = Math.hypot(tan.dx, tan.dy) || 1;
          samples.push({
            x: pt.x,
            y: pt.y,
            ux: (tan.dx / mag) * speedBase,
            uy: (tan.dy / mag) * speedBase,
            w: volWeight,
            rgb
          });
        }
      }

      const field = new Float32Array(FIELD_COLS * FIELD_ROWS * 6); // vx, vy, speed, r, g, b
      const cellW = width / FIELD_COLS;
      const cellH = height / FIELD_ROWS;
      const sigma2 = Math.pow(Math.max(width, height) * 0.14, 2);

      for (let gy = 0; gy < FIELD_ROWS; gy++) {
        const py = (gy + 0.5) * cellH;
        for (let gx = 0; gx < FIELD_COLS; gx++) {
          const px = (gx + 0.5) * cellW;
          let sumVx = 0;
          let sumVy = 0;
          let sumR = 0;
          let sumG = 0;
          let sumB = 0;
          let sumW = 0;

          if (samples.length > 0) {
            for (let k = 0; k < samples.length; k++) {
              const smp = samples[k];
              const dx = px - smp.x;
              const dy = py - smp.y;
              const d2 = dx * dx + dy * dy;
              if (d2 > sigma2 * 6.5) continue;
              const w = smp.w / (d2 + 1800);
              sumVx += smp.ux * w;
              sumVy += smp.uy * w;
              sumR += smp.rgb[0] * w;
              sumG += smp.rgb[1] * w;
              sumB += smp.rgb[2] * w;
              sumW += w;
            }
          }

          const idx = (gy * FIELD_COLS + gx) * 6;
          if (sumW > 1e-7) {
            const vx = sumVx / sumW;
            const vy = sumVy / sumW;
            const spd = Math.hypot(vx, vy);
            // Chuẩn hóa nhẹ tốc độ để hạt di chuyển mượt trên toàn bản đồ
            const boost = spd > 0.01 ? Math.min(3.4, Math.max(0.85, spd * 1.15)) / spd : 0;
            field[idx] = vx * boost;
            field[idx + 1] = vy * boost;
            field[idx + 2] = Math.min(3.4, spd * boost);
            field[idx + 3] = Math.round(sumR / sumW);
            field[idx + 4] = Math.round(sumG / sumW);
            field[idx + 5] = Math.round(sumB / sumW);
          } else {
            // Dòng chảy khí quyển nền dịu mắt theo vĩ độ khi ở vùng đại dương trống
            const latBias = Math.cos((py / height - 0.5) * Math.PI) * 0.75;
            field[idx] = 0.65 + latBias * 0.4;
            field[idx + 1] = Math.sin(px * 0.008) * 0.22;
            field[idx + 2] = 0.75;
            field[idx + 3] = 56;
            field[idx + 4] = 189;
            field[idx + 5] = 248;
          }
        }
      }

      vectorFieldRef.current = { width, height, cellW, cellH, field, hasSamples: samples.length > 0 };
    };

    const sampleField = (x, y) => {
      const vf = vectorFieldRef.current;
      if (!vf) return { vx: 0.8, vy: 0.1, speed: 0.8, rgb: '56,189,248' };
      const fx = Math.max(0, Math.min(FIELD_COLS - 1.001, x / vf.cellW - 0.5));
      const fy = Math.max(0, Math.min(FIELD_ROWS - 1.001, y / vf.cellH - 0.5));
      const x0 = Math.floor(fx);
      const y0 = Math.floor(fy);
      const x1 = Math.min(FIELD_COLS - 1, x0 + 1);
      const y1 = Math.min(FIELD_ROWS - 1, y0 + 1);
      const tx = fx - x0;
      const ty = fy - y0;

      const i00 = (y0 * FIELD_COLS + x0) * 6;
      const i10 = (y0 * FIELD_COLS + x1) * 6;
      const i01 = (y1 * FIELD_COLS + x0) * 6;
      const i11 = (y1 * FIELD_COLS + x1) * 6;
      const f = vf.field;

      const vx = (f[i00] * (1 - tx) + f[i10] * tx) * (1 - ty) + (f[i01] * (1 - tx) + f[i11] * tx) * ty;
      const vy = (f[i00 + 1] * (1 - tx) + f[i10 + 1] * tx) * (1 - ty) + (f[i01 + 1] * (1 - tx) + f[i11 + 1] * tx) * ty;
      const speed = Math.hypot(vx, vy);
      const r = Math.round(f[i00 + 3]);
      const g = Math.round(f[i00 + 4]);
      const b = Math.round(f[i00 + 5]);

      return { vx, vy, speed, rgb: `${r},${g},${b}` };
    };

    // Heatmap IDW liên tục phong cách Windy Thermal (navy -> sapphire -> emerald -> amber -> coral)
    const drawHeatmap = () => {
      const size = map.getSize();
      const width = size?.x || 0;
      const height = size?.y || 0;
      if (width <= 0 || height <= 0) return;
      hCtx.clearRect(0, 0, width, height);

      if (!showHeatmapRef.current || !ohCtx) return;

      const nodes = markersRef.current || [];
      const activeGeo = (selectedGeoRef.current || 'WORLD').toUpperCase();
      const sumMap = summaryMapRef.current;

      const hubs = [];
      for (let i = 0; i < nodes.length; i++) {
        const node = nodes[i];
        if (!Number.isFinite(node.lat) || !Number.isFinite(node.lng)) continue;
        const pt = map.latLngToContainerPoint([node.lat, node.lng]);
        if (pt.x < -180 || pt.x > width + 180 || pt.y < -180 || pt.y > height + 180) continue;

        const codeUpper = node.code?.toUpperCase() || '';
        const isSel = codeUpper === activeGeo;
        const lifeSum = sumMap instanceof Map ? sumMap.get(codeUpper) : null;
        const growthBoost = lifeSum ? Math.min(1.0, Math.max(0.25, (lifeSum.topRisingGrowthPct || 15) / 28)) : 0.45;
        const convBoost = lifeSum ? Math.min(1.0, (lifeSum.conversionRatePct || 65) / 85) : 0.65;
        const weight = isSel ? 1.35 : (0.42 + growthBoost * 0.38 + convBoost * 0.25);

        hubs.push({
          gx: (pt.x / Math.max(1, width)) * HEAT_COLS,
          gy: (pt.y / Math.max(1, height)) * HEAT_ROWS,
          weight,
          radius2: isSel ? 125 : 46
        });
      }

      if (hubs.length === 0) return;

      const img = ohCtx.createImageData(HEAT_COLS, HEAT_ROWS);
      const data = img.data;

      for (let y = 0; y < HEAT_ROWS; y++) {
        for (let x = 0; x < HEAT_COLS; x++) {
          let val = 0;
          for (let k = 0; k < hubs.length; k++) {
            const h = hubs[k];
            const dx = x - h.gx;
            const dy = y - h.gy;
            const d2 = dx * dx + dy * dy;
            val += h.weight * Math.exp(-d2 / h.radius2);
          }

          const norm = Math.max(0, Math.min(1, val / 1.45));
          const pIdx = (y * HEAT_COLS + x) * 4;
          if (norm < 0.06) {
            data[pIdx] = 0;
            data[pIdx + 1] = 0;
            data[pIdx + 2] = 0;
            data[pIdx + 3] = 0;
          } else {
            const [r, g, b] = sampleThermalRgb(norm);
            data[pIdx] = r;
            data[pIdx + 1] = g;
            data[pIdx + 2] = b;
            data[pIdx + 3] = Math.round(Math.min(245, norm * 235));
          }
        }
      }

      ohCtx.putImageData(img, 0, 0);

      hCtx.save();
      hCtx.imageSmoothingEnabled = true;
      hCtx.imageSmoothingQuality = 'high';
      hCtx.filter = 'blur(14px)';
      hCtx.drawImage(offHeatCanvas, 0, 0, width, height);
      hCtx.restore();
    };

    const resize = () => {
      const size = map.getSize();
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      const targetW = Math.max(1, Math.round(size.x * dpr));
      const targetH = Math.max(1, Math.round(size.y * dpr));

      if (size.x !== lastCssW || size.y !== lastCssH) {
        lastCssW = size.x;
        lastCssH = size.y;
        canvas.width = targetW;
        canvas.height = targetH;
        canvas.style.width = `${size.x}px`;
        canvas.style.height = `${size.y}px`;
        heatCanvas.width = targetW;
        heatCanvas.height = targetH;
        heatCanvas.style.width = `${size.x}px`;
        heatCanvas.style.height = `${size.y}px`;

        if (trailCanvas) {
          trailCanvas.width = Math.max(1, size.x);
          trailCanvas.height = Math.max(1, size.y);
        }

        for (let i = 0; i < WIND_COUNT; i++) {
          windParticles[i].x = Math.random() * Math.max(300, size.x);
          windParticles[i].y = Math.random() * Math.max(300, size.y);
        }
      }
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      hCtx.setTransform(dpr, 0, 0, dpr, 0, 0);

      rebuildVectorField();
      drawHeatmap();
      computeBadgesRef.current?.();
    };

    const drawGridFallback = (width, height) => {
      ctx.save();
      ctx.strokeStyle = darkRef.current ? 'rgba(56, 189, 248, 0.04)' : 'rgba(15, 23, 42, 0.04)';
      ctx.lineWidth = 1;
      for (let lat = -60; lat <= 75; lat += 30) {
        const p1 = map.latLngToContainerPoint([lat, -170]);
        const p2 = map.latLngToContainerPoint([lat, 175]);
        ctx.beginPath();
        ctx.moveTo(0, p1.y);
        ctx.lineTo(width, p2.y);
        ctx.stroke();
      }
      ctx.restore();
    };

    const drawWindyTrailLayer = (width, height) => {
      if (!tCtx || !trailCanvas || !showWindyRef.current) return;

      // Làm mờ vệt đuôi hạt ở mỗi khung hình (hiệu ứng Windy.com đặc trưng)
      tCtx.save();
      tCtx.globalCompositeOperation = 'destination-in';
      tCtx.fillStyle = 'rgba(0, 0, 0, 0.91)';
      tCtx.fillRect(0, 0, trailCanvas.width, trailCanvas.height);
      tCtx.restore();

      tCtx.save();
      tCtx.lineCap = 'round';
      for (let i = 0; i < WIND_COUNT; i++) {
        const p = windParticles[i];
        const prevX = p.x;
        const prevY = p.y;
        const vec = sampleField(p.x, p.y);
        const stepX = vec.vx * p.speedScale;
        const stepY = vec.vy * p.speedScale;

        p.x += stepX;
        p.y += stepY;
        p.age += 1;

        const lifeAlpha = Math.sin((p.age / p.maxAge) * Math.PI);
        const spdAlpha = Math.min(0.95, 0.28 + vec.speed * 0.24);
        const alpha = Math.max(0.08, lifeAlpha * spdAlpha);

        tCtx.beginPath();
        tCtx.moveTo(prevX, prevY);
        tCtx.lineTo(p.x, p.y);
        tCtx.strokeStyle = `rgba(${vec.rgb}, ${alpha.toFixed(2)})`;
        tCtx.lineWidth = vec.speed > 1.8 ? 1.9 : 1.35;
        tCtx.stroke();

        if (p.age >= p.maxAge || p.x < -16 || p.x > width + 16 || p.y < -16 || p.y > height + 16) {
          p.x = Math.random() * width;
          p.y = Math.random() * height;
          p.age = 0;
        }
      }
      tCtx.restore();

      ctx.save();
      ctx.globalAlpha = darkRef.current ? 0.94 : 0.78;
      ctx.drawImage(trailCanvas, 0, 0, width, height);
      ctx.restore();
    };

    const drawRadarHubs = (width, height) => {
      const nodes = markersRef.current || [];
      const activeGeo = (selectedGeoRef.current || 'WORLD').toUpperCase();

      for (let i = 0; i < nodes.length; i++) {
        const node = nodes[i];
        const isSel = node.code?.toUpperCase() === activeGeo;
        if (!isSel) continue;
        const nLat = node.lat !== null && node.lat !== undefined && node.lat !== '' ? Number(node.lat) : NaN;
        const nLng = node.lng !== null && node.lng !== undefined && node.lng !== '' ? Number(node.lng) : NaN;
        if (!Number.isFinite(nLat) || !Number.isFinite(nLng)) continue;

        let pt;
        try { pt = map.latLngToContainerPoint([nLat, nLng]); } catch { continue; }
        if (!pt || !Number.isFinite(pt.x) || !Number.isFinite(pt.y)) continue;
        if (pt.x < -50 || pt.x > width + 50 || pt.y < -50 || pt.y > height + 50) continue;

        const phase = (tick * 1.35) % 1;
        const ringR = 8 + phase * 38;

        ctx.save();
        ctx.beginPath();
        ctx.arc(pt.x, pt.y, ringR, 0, Math.PI * 2);
        ctx.strokeStyle = '#f59e0b';
        ctx.globalAlpha = (1 - phase) * 0.85;
        ctx.lineWidth = 2.4;
        ctx.stroke();
        ctx.restore();
      }
    };

    const drawScene = () => {
      const size = map.getSize();
      const width = size?.x || 0;
      const height = size?.y || 0;
      if (width <= 0 || height <= 0) return;
      ctx.clearRect(0, 0, width, height);

      drawGridFallback(width, height);
      tick += 0.011;

      // 1. Vẽ lớp 1.400 hạt Windy Jet-Stream trước để các cung hành lang sắc nét nằm hài hòa bên trên
      drawWindyTrailLayer(width, height);

      const currentFlows = displayFlowsRef.current || [];
      const selGeo = (selectedGeoRef.current || 'WORLD').toUpperCase();
      const isFocusCountry = selGeo !== 'WORLD' && !selGeo.startsWith('REG-');
      const selProd = selectedProdRef.current;
      const selRegions = selProd?.primaryRegions
        ? selProd.primaryRegions.split(',').map((s) => s.trim().toUpperCase())
        : [];
      const hoveredId = hoveredEdgeIdRef.current;

      const maxVol = Math.max(20, ...currentFlows.map((e) => Number(e.volumeBillionUsd || 0)));
      const newHitCurves = [];

      if (showCorridorsRef.current) {
        const sortedForPaint = [...currentFlows].sort((a, b) => {
          const aConn = classifyEdgeDirection(a, selGeo).matches ? 1 : 0;
          const bConn = classifyEdgeDirection(b, selGeo).matches ? 1 : 0;
          return aConn - bConn;
        });

        for (let fIdx = 0; fIdx < sortedForPaint.length; fIdx++) {
          const edge = sortedForPaint[fIdx];
          if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
              !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
            continue;
          }
          const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
          const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);
          const dist = Math.hypot(pEnd.x - pStart.x, pEnd.y - pStart.y);
          if (dist < 8) continue;

          if (
            Math.max(pStart.x, pEnd.x) < -140 ||
            Math.min(pStart.x, pEnd.x) > width + 140 ||
            Math.max(pStart.y, pEnd.y) < -140 ||
            Math.min(pStart.y, pEnd.y) > height + 140
          ) {
            continue;
          }

          const dir = classifyEdgeDirection(edge, selGeo);
          const isOutbound = dir.isOutbound;
          const isInbound = dir.isInbound;
          const isDomestic = dir.isDomestic;
          const matchesGeo = dir.matches;
          const matchesProd = selProd
            ? (edge.sectorCode === selProd.sectorCode &&
                (selRegions.includes(edge.sourceGeoCode?.toUpperCase()) ||
                  selRegions.includes(edge.targetGeoCode?.toUpperCase()) ||
                  edge.featuredProducts?.some((fp) => fp.code === selProd.code)))
            : false;

          const dimOther = isFocusCountry ? !matchesGeo : Boolean(selProd) && !matchesProd;
          const isHovered = hoveredId === edge.id;
          const isFcMode = (yearRef.current || 2026) >= 2027;
          const shiftSt = (edge.shiftStatus || 'STABLE').toUpperCase();
          const isEmergingFc = isFcMode && shiftSt === 'EMERGING_2036';
          const isSurgingFc = isFcMode && shiftSt === 'SURGING';
          const isDecliningFc = isFcMode && shiftSt === 'DECLINING';
          const isHighlighted = (isFocusCountry && matchesGeo) || matchesProd || isHovered || isEmergingFc;

          const color = isEmergingFc
            ? EMERGING_2036_COLOR
            : isDecliningFc
              ? DECLINING_2036_COLOR
              : isFocusCountry && matchesGeo
                ? (isOutbound ? OUTBOUND_COLOR : isInbound ? INBOUND_COLOR : DOMESTIC_COLOR)
                : isSurgingFc
                  ? SURGING_2036_COLOR
                  : (SECTOR_COLORS[edge.sectorCode] || '#38bdf8');

          const volRatio = Math.sqrt(Math.max(1, Number(edge.volumeBillionUsd || 10)) / maxVol);
          const growthScale = isEmergingFc
            ? 1.42
            : isSurgingFc
              ? 1.22
              : isDecliningFc
                ? 0.68
                : 1.0;
          const baseWidth = (isFocusCountry && matchesGeo
            ? 2.2 + volRatio * 4.2
            : 1.5 + volRatio * 3.1) * growthScale;

          const { ctrl } = computeControlPoint(pStart, pEnd, edge.id || fIdx);

          if (!dimOther) {
            const pts = [];
            let minX = Infinity;
            let minY = Infinity;
            let maxX = -Infinity;
            let maxY = -Infinity;
            for (let s = 0; s <= CURVE_HIT_SEGMENTS; s++) {
              const p = evalQuad(pStart, ctrl, pEnd, s / CURVE_HIT_SEGMENTS);
              pts.push(p);
              if (p.x < minX) minX = p.x;
              if (p.y < minY) minY = p.y;
              if (p.x > maxX) maxX = p.x;
              if (p.y > maxY) maxY = p.y;
            }
            const hitRadius = Math.max(MIN_CURVE_HIT_RADIUS_PX, baseWidth * 0.6 + 15);
            newHitCurves.push({
              edge,
              pts,
              minX: minX - hitRadius,
              minY: minY - hitRadius,
              maxX: maxX + hitRadius,
              maxY: maxY + hitRadius,
              hitRadius,
              hitRadiusSq: hitRadius * hitRadius,
              color,
              isOutbound,
              isInbound,
              isDomestic
            });
          }

          ctx.save();

          if (dimOther) {
            ctx.beginPath();
            ctx.moveTo(pStart.x, pStart.y);
            ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
            ctx.strokeStyle = darkRef.current ? '#64748b' : '#475569';
            ctx.globalAlpha = 0.07;
            ctx.lineWidth = 1.0;
            ctx.stroke();
            ctx.restore();
            continue;
          }

          // Vầng sáng bao quanh hành lang (thay shadowBlur bằng 2 lớp stroke alpha thấp — 0 GPU stall)
          if (isDecliningFc) {
            ctx.setLineDash([8, 6]);
          }
          ctx.beginPath();
          ctx.moveTo(pStart.x, pStart.y);
          ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
          ctx.strokeStyle = color;
          ctx.lineCap = 'round';
          ctx.globalAlpha = isDecliningFc
            ? (isHovered ? 0.24 : 0.08)
            : isHovered ? 0.26 : isEmergingFc ? 0.20 : isHighlighted ? 0.14 : 0.08;
          ctx.lineWidth = baseWidth + (isHovered ? 10.5 : isEmergingFc ? 9.0 : isHighlighted ? 7.5 : 5.0);
          ctx.stroke();

          ctx.globalAlpha = isDecliningFc
            ? (isHovered ? 0.42 : 0.16)
            : isHovered ? 0.46 : isEmergingFc ? 0.36 : isHighlighted ? 0.28 : 0.16;
          ctx.lineWidth = baseWidth + (isHovered ? 4.5 : isEmergingFc ? 3.5 : 2.6);
          ctx.stroke();

          // Ruy-băng lõi sắc nét (tuyến thu hẹp vẽ nét đứt mờ cam/đỏ; tuyến mới/bứt phá sáng nổi bật)
          const coreGrad = ctx.createLinearGradient(pStart.x, pStart.y, pEnd.x, pEnd.y);
          coreGrad.addColorStop(0, `${color}aa`);
          coreGrad.addColorStop(0.55, color);
          coreGrad.addColorStop(1, isDecliningFc ? '#fda4af' : '#f8fafc');
          ctx.beginPath();
          ctx.moveTo(pStart.x, pStart.y);
          ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
          ctx.strokeStyle = coreGrad;
          ctx.globalAlpha = isDecliningFc
            ? (isHovered ? 0.92 : 0.56)
            : isHovered ? 1 : isEmergingFc ? 0.98 : isHighlighted ? 0.94 : 0.72;
          ctx.lineWidth = baseWidth + (isHovered ? 1.4 : 0);
          ctx.stroke();
          if (isDecliningFc) {
            ctx.setLineDash([]);
          }

          if (dist > 44) {
            const arrowT = 0.78;
            const pt = evalQuad(pStart, ctrl, pEnd, arrowT);
            const tan = evalQuadTangent(pStart, ctrl, pEnd, arrowT);
            const ang = Math.atan2(tan.dy, tan.dx);
            drawArrowHead(ctx, pt.x, pt.y, ang, isDecliningFc ? 4.8 : isHighlighted ? 7.2 : 5.4, color, isDecliningFc ? 0.68 : isHovered ? 1 : 0.92);
          }

          // Xung năng lượng chạy dọc hành lang (tuyến mới/bứt phá chạy nhanh + nhiều hạt hơn, tuyến thu hẹp chậm + ít hạt)
          const intensity = Math.max(20, Math.min(100, edge.flowIntensity || 60));
          const speedFactor = (0.3 + (intensity / 100) * 0.55) * (isEmergingFc ? 1.45 : isSurgingFc ? 1.22 : isDecliningFc ? 0.45 : 1.0);
          const dotCount = isDecliningFc ? 1 : isEmergingFc ? 7 : isHighlighted ? 6 : 3;

          for (let p = 0; p < dotCount; p++) {
            const baseOffset = pulseOffsets[p % pulseOffsets.length];
            const t = (baseOffset + tick * speedFactor + (fIdx % 7) * 0.09) % 1;
            const head = evalQuad(pStart, ctrl, pEnd, t);

            ctx.beginPath();
            ctx.arc(head.x, head.y, isDecliningFc ? 1.6 : isEmergingFc ? 3.1 : isHighlighted ? 2.8 : 2.0, 0, Math.PI * 2);
            ctx.fillStyle = isDecliningFc ? '#fda4af' : '#ffffff';
            ctx.globalAlpha = isDecliningFc ? 0.65 : 0.96;
            ctx.fill();
          }

          ctx.restore();
        }
      }

      hitCurvesRef.current = newHitCurves;
      if (typeof window !== 'undefined') {
        window.__macroflowHitCurves = newHitCurves;
      }
      drawRadarHubs(width, height);
    };

    drawHeatmapRef.current = drawHeatmap;
    rebuildFieldRef.current = rebuildVectorField;

    const onMapMove = () => {
      if (!isPopupPinnedRef.current && hoveredEdgeIdRef.current !== null) {
        clearCloseTimer();
        hoveredEdgeIdRef.current = null;
        setHoveredEdgeInfo(null);
      }
      if (tCtx && trailCanvas) {
        tCtx.clearRect(0, 0, trailCanvas.width, trailCanvas.height);
      }
      rebuildVectorField();
      drawHeatmap();
    };

    const onMapSettle = () => {
      rebuildVectorField();
      drawHeatmap();
      computeBadgesRef.current?.();
    };

    const findBestHitCurve = (ptX, ptY) => {
      const curves = hitCurvesRef.current;
      let best = null;
      let bestDistSq = Infinity;

      for (let i = curves.length - 1; i >= 0; i--) {
        const c = curves[i];
        if (ptX < c.minX || ptX > c.maxX || ptY < c.minY || ptY > c.maxY) {
          continue;
        }
        const pts = c.pts;
        let curveMinDistSq = Infinity;
        for (let j = 0; j < pts.length - 1; j++) {
          const d2 = pointToSegmentDistSq(
            ptX,
            ptY,
            pts[j].x,
            pts[j].y,
            pts[j + 1].x,
            pts[j + 1].y
          );
          if (d2 < curveMinDistSq) {
            curveMinDistSq = d2;
          }
        }
        if (curveMinDistSq <= c.hitRadiusSq && curveMinDistSq < bestDistSq) {
          bestDistSq = curveMinDistSq;
          best = c;
        }
      }
      return best;
    };

    const onMouseMove = (ev) => {
      const pt = ev.containerPoint;
      if (!pt) return;
      const mapContainer = map.getContainer?.();

      // Nếu người dùng đang rê chuột trong popup hoặc đang ghim popup thì giữ nguyên popup
      if (isMouseInPopupRef.current) {
        clearCloseTimer();
        return;
      }

      const best = findBestHitCurve(pt.x, pt.y);

      if (best) {
        if (mapContainer) mapContainer.style.cursor = 'pointer';
        clearCloseTimer();
        if (isPopupPinnedRef.current) {
          return;
        }
        // Giữ nguyên vị trí popup khi vẫn đang rê trên CÙNG một đường luồng để người dùng dễ đưa chuột vào popup
        if (hoveredEdgeIdRef.current !== best.edge.id) {
          hoveredEdgeIdRef.current = best.edge.id;
          const anchor = computePopupAnchor(pt.x, pt.y);
          setHoveredEdgeInfo({
            edge: best.edge,
            x: pt.x,
            y: pt.y,
            left: anchor.left,
            top: anchor.top,
            color: best.color,
            isOutbound: best.isOutbound,
            isInbound: best.isInbound,
            isDomestic: best.isDomestic
          });
        }
      } else {
        if (mapContainer) mapContainer.style.cursor = '';
        if (hoveredEdgeIdRef.current !== null && !isPopupPinnedRef.current) {
          scheduleClosePopup();
        }
      }
    };

    const onMouseOut = () => {
      const mapContainer = map.getContainer?.();
      if (mapContainer) mapContainer.style.cursor = '';
      if (hoveredEdgeIdRef.current !== null && !isPopupPinnedRef.current) {
        scheduleClosePopup();
      }
    };

    resize();
    map.on('resize viewreset', resize);
    map.on('move zoom', onMapMove);
    map.on('moveend zoomend', onMapSettle);
    map.on('mousemove', onMouseMove);
    map.on('mouseout', onMouseOut);

    const renderFrame = () => {
      try {
        drawScene();
      } catch (err) {
        if (typeof console !== 'undefined' && console.debug) {
          console.debug('WindyFlowCanvas frame skipped:', err);
        }
      }
      animId = requestAnimationFrame(renderFrame);
    };

    animId = requestAnimationFrame(renderFrame);

    return () => {
      clearCloseTimer();
      const mapContainer = map.getContainer?.();
      if (mapContainer) mapContainer.style.cursor = '';
      if (typeof window !== 'undefined' && window.__macroflowHitCurves === hitCurvesRef.current) {
        delete window.__macroflowHitCurves;
      }
      drawHeatmapRef.current = null;
      rebuildFieldRef.current = null;
      cancelAnimationFrame(animId);
      map.off('resize viewreset', resize);
      map.off('move zoom', onMapMove);
      map.off('moveend zoomend', onMapSettle);
      map.off('mousemove', onMouseMove);
      map.off('mouseout', onMouseOut);
      if (trailCanvasRef.current) {
        trailCanvasRef.current.width = 0;
        trailCanvasRef.current.height = 0;
        trailCanvasRef.current = null;
      }
      if (offHeatCanvasRef.current) {
        offHeatCanvasRef.current.width = 0;
        offHeatCanvasRef.current.height = 0;
        offHeatCanvasRef.current = null;
      }
      vectorFieldRef.current = null;
      hitCurvesRef.current = [];
    };
  }, [map, clearCloseTimer, scheduleClosePopup, computePopupAnchor]);

  const hoverSrcNode = hoveredEdgeInfo ? nodeMap.get(hoveredEdgeInfo.edge.sourceGeoCode?.toUpperCase()) : null;
  const hoverTgtNode = hoveredEdgeInfo ? nodeMap.get(hoveredEdgeInfo.edge.targetGeoCode?.toUpperCase()) : null;
  const hoverProd = hoveredEdgeInfo?.edge?.featuredProducts?.[0] || null;
  const hoverArticleUrl = hoveredEdgeInfo ? safeHttpsUrl(hoveredEdgeInfo.edge.evidenceArticleUrl) : null;
  const hoverTakeaways = Array.isArray(hoveredEdgeInfo?.edge?.keyTakeaways)
    ? hoveredEdgeInfo.edge.keyTakeaways.filter(Boolean)
    : [];

  return (
    <>
      <canvas
        ref={heatCanvasRef}
        className="windy-heat-canvas"
        data-testid="windy-heat-canvas"
        style={{
          position: 'absolute',
          inset: 0,
          zIndex: 430,
          pointerEvents: 'none',
          mixBlendMode: 'screen',
          opacity: showHeatmap ? 0.34 : 0
        }}
      />
      <canvas
        ref={canvasRef}
        className="windy-flow-canvas"
        data-testid="windy-flow-canvas"
        data-particle-count={WIND_COUNT}
        style={{
          position: 'absolute',
          inset: 0,
          zIndex: 450,
          pointerEvents: 'none'
        }}
      />

      {/* Nhãn Dự báo Cấu trúc 2027–2036 vs 2026 ngay trên bản đồ */}
      {isForecastYear && forecastSummary && (
        <div
          className="forecast-map-banner glass-panel"
          data-testid="forecast-map-banner"
          style={{
            left: `${leftDockOpen ? 330 : 14}px`,
            top: `${leftDockOpen ? 96 : 134}px`
          }}
        >
          <div className="forecast-banner-top">
            <span className="forecast-banner-badge">
              ⚡ Dự báo cấu trúc {year} vs 2026
            </span>
            <span className="forecast-banner-stat emerging">
              ✨ {forecastSummary.emerging} tuyến mới
            </span>
            <span className="forecast-banner-stat surging">
              ▲ {forecastSummary.surging} bứt phá
            </span>
            <span className="forecast-banner-stat declining">
              ▼ {forecastSummary.declining} thu hẹp
            </span>
            <span className="forecast-banner-stat volume">
              Lưu lượng: <strong>{forecastSummary.deltaPct >= 0 ? '+' : ''}{forecastSummary.deltaPct.toFixed(0)}%</strong>
            </span>
          </div>
          <div className="forecast-banner-actions">
            {[2026, 2031, 2036].map((yBtn) => (
              <button
                key={yBtn}
                type="button"
                data-testid={`map-banner-year-${yBtn}`}
                className={`forecast-mini-btn ${year === yBtn ? 'active' : ''}`}
                onClick={() => onYearChange && onYearChange(yBtn)}
              >
                {yBtn === 2026 ? 'So sánh 2026' : `Xem ${yBtn}`}
              </button>
            ))}
            {onOpenGeopoliticsPanel && (
              <button
                type="button"
                data-testid="map-banner-geopolitics-btn"
                className="forecast-mini-btn geopol"
                onClick={onOpenGeopoliticsPanel}
              >
                🏛️ Lãnh đạo, Đối thủ &amp; Niềm tin {year}
              </button>
            )}
            {onOpenServiceShiftPanel && (
              <button
                type="button"
                data-testid="map-banner-service-shift-btn"
                className="forecast-mini-btn accent"
                onClick={onOpenServiceShiftPanel}
              >
                📊 Biến động Dịch vụ 26➔36
              </button>
            )}
          </div>
        </div>
      )}

      {/* Nhãn hành lang sạch sẽ chống chồng lấn */}
      <div className="corridor-badges-layer" data-testid="corridor-badges-layer">
        {corridorBadges.map((b) => (
          <button
            key={b.id}
            type="button"
            className="corridor-badge"
            data-testid={`corridor-badge-${b.id}`}
            style={{
              left: `${b.x}px`,
              top: `${b.y}px`,
              borderColor: `${b.color}cc`
            }}
            title={`${b.edge.directionLabel} · ${formatBillionUsd(b.volume)}`}
            onMouseEnter={() => {
              clearCloseTimer();
              if (isPopupPinnedRef.current) return;
              if (hoveredEdgeIdRef.current !== b.edge.id) {
                hoveredEdgeIdRef.current = b.edge.id;
                const anchor = computePopupAnchor(b.x, b.y);
                setHoveredEdgeInfo({
                  edge: b.edge,
                  x: b.x,
                  y: b.y,
                  left: anchor.left,
                  top: anchor.top,
                  color: b.color,
                  isOutbound: b.directionType === 'outbound',
                  isInbound: b.directionType === 'inbound',
                  isDomestic: b.directionType === 'domestic'
                });
              }
            }}
            onMouseLeave={() => {
              if (!isPopupPinnedRef.current) scheduleClosePopup();
            }}
            onClick={() => onSelectFlowBadge && onSelectFlowBadge(b.edge, b.topProduct)}
          >
            <span className="corridor-dot" style={{ background: b.color, boxShadow: `0 0 8px ${b.color}` }} />
            <span>{b.label}</span>
          </button>
        ))}
      </div>

      {/* Exact Ward/Commune Target Pin */}
      {activeAdminTarget && targetPinPos?.visible && (
        <div
          className="admin-target-pin-wrap"
          data-testid="active-admin-target-pin"
          style={{ left: `${targetPinPos.x}px`, top: `${targetPinPos.y}px` }}
        >
          <span className="admin-target-pulse" />
          <span className="admin-target-core" />
          <div className="admin-target-label glass-panel">
            <span className="admin-target-title">{activeAdminTarget.name}</span>
            {(activeAdminTarget.zoneTag || activeAdminTarget.adminPath) && (
              <span className="admin-target-sub">
                {activeAdminTarget.zoneTag || activeAdminTarget.adminPath}
              </span>
            )}
          </div>
        </div>
      )}

      {/* Interactive Sticky Popup thông tin chi tiết dòng chảy + Bài báo dẫn chứng + Điều rút ra */}
      {hoveredEdgeInfo && (
        <div
          className={`flow-hover-tooltip glass-panel ${isPopupPinned ? 'pinned' : ''}`}
          data-testid="flow-hover-tooltip"
          data-pinned={isPopupPinned ? 'true' : 'false'}
          style={{
            left: `${hoveredEdgeInfo.left}px`,
            top: `${hoveredEdgeInfo.top}px`,
            borderColor: hoveredEdgeInfo.color
          }}
          onMouseEnter={() => {
            isMouseInPopupRef.current = true;
            clearCloseTimer();
          }}
          onMouseLeave={() => {
            isMouseInPopupRef.current = false;
            if (!isPopupPinnedRef.current) {
              scheduleClosePopup();
            }
          }}
          onWheel={(e) => e.stopPropagation()}
          onMouseDown={(e) => e.stopPropagation()}
          onClick={(e) => e.stopPropagation()}
        >
          <div className="flow-popup-header">
            <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap', minWidth: 0 }}>
              <span style={{ fontSize: 12.5, fontWeight: 800, color: '#f8fafc' }}>
                {formatShortCountryName(hoverSrcNode, hoveredEdgeInfo.edge.sourceGeoCode)} ➔ {formatShortCountryName(hoverTgtNode, hoveredEdgeInfo.edge.targetGeoCode)}
              </span>
              <span
                className="badge-tag"
                style={{
                  background: `${hoveredEdgeInfo.color}28`,
                  color: hoveredEdgeInfo.color,
                  border: `1px solid ${hoveredEdgeInfo.color}77`
                }}
              >
                {hoveredEdgeInfo.isOutbound
                  ? 'Xuất khẩu / Đi'
                  : hoveredEdgeInfo.isInbound
                    ? 'Vốn FDI / Nhập vào'
                    : hoveredEdgeInfo.isDomestic
                      ? 'Nội địa liên tỉnh'
                      : hoveredEdgeInfo.edge.sectorCode}
              </span>
            </div>
            <div className="flow-popup-actions">
              <button
                type="button"
                className={`flow-popup-action-btn ${isPopupPinned ? 'active' : ''}`}
                data-testid="flow-popup-pin-btn"
                title={isPopupPinned ? 'Bỏ ghim thẻ luồng' : 'Ghim giữ thẻ luồng để đọc & bấm link'}
                onClick={() => {
                  const next = !isPopupPinned;
                  isPopupPinnedRef.current = next;
                  setIsPopupPinned(next);
                  if (next) clearCloseTimer();
                }}
              >
                {isPopupPinned ? '📌 Đã ghim' : '📌 Ghim'}
              </button>
              <button
                type="button"
                className="flow-popup-action-btn close"
                data-testid="flow-popup-close-btn"
                aria-label="Đóng thẻ thông tin luồng"
                title="Đóng thẻ"
                onClick={closePopupImmediately}
              >
                ✕
              </button>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap', fontSize: 11, color: '#cbd5e1', marginBottom: 5 }}>
            {hoveredEdgeInfo.edge.flowTypeLabelVi && (
              <span
                className="badge-tag"
                style={{
                  background: 'rgba(56, 189, 248, 0.14)',
                  color: '#7dd3fc',
                  border: '1px solid rgba(56, 189, 248, 0.35)'
                }}
              >
                {hoveredEdgeInfo.edge.flowTypeLabelVi}
              </span>
            )}
            <span><strong>Ngành:</strong> {hoveredEdgeInfo.edge.sectorCode}</span>
            {hoverProd ? <span>· <strong>SP chính:</strong> {hoverProd.nameVi}</span> : null}
          </div>

          <div style={{ display: 'flex', gap: 12, fontSize: 11.5, marginBottom: 6, flexWrap: 'wrap', alignItems: 'center' }}>
            <span>Quy mô ({hoveredEdgeInfo.edge.year || year}): <strong style={{ color: '#fbbf24' }}>{formatBillionUsd(hoveredEdgeInfo.edge.volumeBillionUsd)}</strong></span>
            <span>
              Tăng trưởng:{' '}
              <strong style={{ color: Number(hoveredEdgeInfo.edge.growthRatePct || 0) >= 0 ? '#4ade80' : '#fda4af' }}>
                {Number(hoveredEdgeInfo.edge.growthRatePct || 0) >= 0 ? '+' : ''}{Number(hoveredEdgeInfo.edge.growthRatePct || 0).toFixed(1)}%/năm
              </strong>
            </span>
          </div>

          {(hoveredEdgeInfo.edge.year >= 2027 || Math.abs(Number(hoveredEdgeInfo.edge.volumeChangePctVs2026 || 0)) > 0.1) && (
            <div
              data-testid="flow-popup-shift-callout"
              style={{
                padding: '6px 8px',
                borderRadius: 8,
                marginBottom: 6,
                background: hoveredEdgeInfo.edge.shiftStatus === 'DECLINING'
                  ? 'rgba(244, 63, 94, 0.14)'
                  : hoveredEdgeInfo.edge.shiftStatus === 'EMERGING_2036'
                    ? 'rgba(0, 245, 212, 0.14)'
                    : 'rgba(16, 185, 129, 0.14)',
                border: `1px solid ${hoveredEdgeInfo.edge.shiftStatus === 'DECLINING'
                  ? 'rgba(244, 63, 94, 0.45)'
                  : hoveredEdgeInfo.edge.shiftStatus === 'EMERGING_2036'
                    ? 'rgba(0, 245, 212, 0.5)'
                    : 'rgba(16, 185, 129, 0.42)'}`
              }}
            >
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6, flexWrap: 'wrap', marginBottom: 3 }}>
                <span style={{ fontSize: 10.5, fontWeight: 800, color: hoveredEdgeInfo.edge.shiftStatus === 'DECLINING' ? '#fda4af' : '#5eead4' }}>
                  {hoveredEdgeInfo.edge.shiftStatus === 'EMERGING_2036'
                    ? '✨ Tuyến mới 2031–2036'
                    : hoveredEdgeInfo.edge.shiftStatus === 'DECLINING'
                      ? '▼ Thu hẹp / Thay thế so với 2026'
                      : hoveredEdgeInfo.edge.shiftStatus === 'SURGING'
                        ? '▲ Bứt phá mạnh so với 2026'
                        : '● Ổn định so với 2026'}
                </span>
                <span style={{ fontSize: 11, fontWeight: 800, color: Number(hoveredEdgeInfo.edge.volumeChangePctVs2026 || 0) >= 0 ? '#4ade80' : '#fda4af' }}>
                  {Number(hoveredEdgeInfo.edge.volumeChangePctVs2026 || 0) >= 0 ? '+' : ''}
                  {Number(hoveredEdgeInfo.edge.volumeChangePctVs2026 || 0).toFixed(0)}% ({formatBillionUsd(hoveredEdgeInfo.edge.baseline2026VolumeUsdBn)} ➔ {formatBillionUsd(hoveredEdgeInfo.edge.volumeBillionUsd)})
                </span>
              </div>
              {hoveredEdgeInfo.edge.serviceImpactNote && (
                <div style={{ fontSize: 10.2, color: '#e2e8f0', lineHeight: 1.38 }}>
                  <strong style={{ color: '#38bdf8' }}>Tác động Dịch vụ:</strong> {hoveredEdgeInfo.edge.serviceImpactNote}
                </div>
              )}
              {hoveredEdgeInfo.edge.projectionBreakdown && (
                <div className="flow-popup-geopol-box" data-testid="flow-popup-geopolitics-breakdown">
                  <div className="flow-popup-geopol-head">
                    <span>
                      🏛️ {hoveredEdgeInfo.edge.projectionBreakdown.sourceLeaderName} ↔ {hoveredEdgeInfo.edge.projectionBreakdown.targetLeaderName}
                    </span>
                    <span className="flow-popup-geopol-rel">
                      {hoveredEdgeInfo.edge.projectionBreakdown.relationshipLabelVi}
                    </span>
                  </div>
                  <div className="flow-popup-factor-grid">
                    <span className={`factor-chip ${Number(hoveredEdgeInfo.edge.projectionBreakdown.leaderAndTariffPct) >= 0 ? 'up' : 'down'}`}>
                      Thuế &amp; Lãnh đạo: {Number(hoveredEdgeInfo.edge.projectionBreakdown.leaderAndTariffPct) >= 0 ? '+' : ''}{Number(hoveredEdgeInfo.edge.projectionBreakdown.leaderAndTariffPct || 0).toFixed(0)}%
                    </span>
                    <span className={`factor-chip ${Number(hoveredEdgeInfo.edge.projectionBreakdown.reroutingBonusPct) >= 0 ? 'up' : 'down'}`}>
                      China+1: {Number(hoveredEdgeInfo.edge.projectionBreakdown.reroutingBonusPct) >= 0 ? '+' : ''}{Number(hoveredEdgeInfo.edge.projectionBreakdown.reroutingBonusPct || 0).toFixed(0)}%
                    </span>
                    <span className={`factor-chip ${Number(hoveredEdgeInfo.edge.projectionBreakdown.catchUpRealizationPct) >= 0 ? 'up' : 'down'}`}>
                      Bù đắp: {Number(hoveredEdgeInfo.edge.projectionBreakdown.catchUpRealizationPct) >= 0 ? '+' : ''}{Number(hoveredEdgeInfo.edge.projectionBreakdown.catchUpRealizationPct || 0).toFixed(0)}%
                    </span>
                    <span className={`factor-chip ${Number(hoveredEdgeInfo.edge.projectionBreakdown.futureConfidencePct) >= 0 ? 'up' : 'down'}`}>
                      Niềm tin: {Number(hoveredEdgeInfo.edge.projectionBreakdown.futureConfidencePct) >= 0 ? '+' : ''}{Number(hoveredEdgeInfo.edge.projectionBreakdown.futureConfidencePct || 0).toFixed(0)}%
                    </span>
                    <span className={`factor-chip ${Number(hoveredEdgeInfo.edge.projectionBreakdown.sectorWavePct) >= 0 ? 'up' : 'down'}`}>
                      Sóng ngành: {Number(hoveredEdgeInfo.edge.projectionBreakdown.sectorWavePct) >= 0 ? '+' : ''}{Number(hoveredEdgeInfo.edge.projectionBreakdown.sectorWavePct || 0).toFixed(0)}%
                    </span>
                  </div>
                  {hoveredEdgeInfo.edge.geopoliticalThesis && (
                    <div className="flow-popup-geopol-thesis">
                      {hoveredEdgeInfo.edge.geopoliticalThesis}
                    </div>
                  )}
                </div>
              )}
            </div>
          )}

          {hoveredEdgeInfo.edge.targetAdminPath && (
            <div style={{ fontSize: 10.5, color: '#34d399', lineHeight: 1.38, marginBottom: 3 }}>
              <strong style={{ color: '#6ee7b7' }}>Đích danh:</strong> {hoveredEdgeInfo.edge.targetAdminPath}
            </div>
          )}
          {hoveredEdgeInfo.edge.moneyFlowChannel && (
            <div style={{ fontSize: 10.5, color: '#7dd3fc', lineHeight: 1.38, marginBottom: 3 }}>
              <strong style={{ color: '#38bdf8' }}>Luồng tiền:</strong> {hoveredEdgeInfo.edge.moneyFlowChannel}
            </div>
          )}
          {hoveredEdgeInfo.edge.orgRestructuringShift && (
            <div style={{ fontSize: 10.5, color: '#fde68a', lineHeight: 1.38, marginBottom: 5 }}>
              <strong style={{ color: '#fbbf24' }}>Cơ cấu tổ chức:</strong> {hoveredEdgeInfo.edge.orgRestructuringShift}
            </div>
          )}
          <div style={{ fontSize: 10.5, color: '#cbd5e1', lineHeight: 1.42, marginBottom: 7 }}>
            {hoveredEdgeInfo.edge.narrative}
          </div>

          {/* (a) Link bài báo gốc + tên nguồn + nhãn xác thực nguồn & (b) Mô tả chi tiết nội dung bài báo */}
          {(hoverArticleUrl || hoveredEdgeInfo.edge.evidenceArticleSummary) && (
            <div className="flow-popup-evidence-box" data-testid="flow-popup-evidence-section">
              <div className="flow-popup-source-row">
                <span className="flow-popup-source-name" data-testid="flow-popup-source-name">
                  📰 {hoveredEdgeInfo.edge.evidenceSourceName || 'Nguồn kinh tế chính thức'}
                </span>
                <span className="flow-popup-verified-badge" data-testid="flow-popup-verified-badge">
                  ✓ {hoveredEdgeInfo.edge.evidenceSourceBadge || 'Nguồn đã xác thực'}
                </span>
              </div>
              {hoverArticleUrl && (
                <a
                  href={hoverArticleUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="flow-popup-article-link"
                  data-testid="flow-popup-article-link"
                >
                  {hoveredEdgeInfo.edge.evidenceArticleTitle || 'Xem bài báo / báo cáo gốc'} ↗
                </a>
              )}
              {hoveredEdgeInfo.edge.evidenceArticleSummary && (
                <p className="flow-popup-article-summary" data-testid="flow-popup-article-summary">
                  {hoveredEdgeInfo.edge.evidenceArticleSummary}
                </p>
              )}
            </div>
          )}

          {/* (c) Khối "Điều rút ra & Tác động thực tế" */}
          {hoverTakeaways.length > 0 && (
            <div className="flow-popup-takeaways-box" data-testid="flow-popup-takeaways">
              <div className="flow-popup-takeaways-title">💡 Điều rút ra &amp; Tác động thực tế</div>
              <ul className="flow-popup-takeaways-list">
                {hoverTakeaways.map((item, idx) => (
                  <li key={idx}>{item}</li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}

      {/* HUD Lớp bản đồ Windy + Bộ lọc Bản chất Dòng chảy + Chú giải góc dưới trái */}
      <div
        className="windy-hud-stack"
        style={{ left: `${leftDockOpen ? 330 : 14}px` }}
      >
        <div className="windy-flowtype-filter glass-panel" data-testid="windy-flowtype-filter">
          {FLOW_TYPE_OPTIONS.map((opt) => (
            <button
              key={opt.code}
              type="button"
              data-testid={`flowtype-pill-${opt.code}`}
              className={`hud-flowtype-pill ${flowTypeFilter === opt.code ? 'active' : ''}`}
              onClick={() => onFlowTypeChange && onFlowTypeChange(opt.code)}
              title={`Lọc bản chất dòng chảy: ${opt.label}`}
            >
              <FlowTypeIcon code={opt.code} />
              <span>{opt.label}</span>
            </button>
          ))}
        </div>

        <div className="windy-layer-toggles glass-panel" data-testid="windy-layer-toggles">
          <button
            type="button"
            data-testid="toggle-windy-particles"
            className={`hud-toggle-pill ${showWindy ? 'active' : ''}`}
            onClick={() => setShowWindy((v) => !v)}
            title="Bật/tắt 1.400 hạt dòng chảy Windy Jet-Stream"
          >
            🌊 Luồng Windy
          </button>
          <button
            type="button"
            data-testid="toggle-thermal-heatmap"
            className={`hud-toggle-pill ${showHeatmap ? 'active' : ''}`}
            onClick={() => setShowHeatmap((v) => !v)}
            title="Bật/tắt Bản đồ Nhiệt tăng trưởng kinh tế"
          >
            🔥 Bản đồ Nhiệt
          </button>
          <button
            type="button"
            data-testid="toggle-corridors"
            className={`hud-toggle-pill ${showCorridors ? 'active' : ''}`}
            onClick={() => setShowCorridors((v) => !v)}
            title="Bật/tắt Hành lang dòng vốn & thương mại $B"
          >
            🏹 Hành lang $B
          </button>
          <button
            type="button"
            data-testid="toggle-country-badges"
            className={`hud-toggle-pill ${showCountryBadges ? 'active' : ''}`}
            onClick={() => onToggleCountryBadges && onToggleCountryBadges()}
            title="Bật/tắt Nhãn ngành đang lên trực tiếp trên bản đồ"
          >
            🏷️ Ngành QG
          </button>
        </div>

        <div className="flow-map-legend glass-panel" data-testid="flow-map-legend">
          {isForecastYear ? (
            <>
              <span style={{ color: EMERGING_2036_COLOR, fontWeight: 700 }}>✨ Tuyến mới 2036</span>
              <span style={{ color: '#64748b' }}>·</span>
              <span style={{ color: SURGING_2036_COLOR, fontWeight: 700 }}>▲ Bứt phá</span>
              <span style={{ color: '#64748b' }}>·</span>
              <span style={{ color: DECLINING_2036_COLOR, fontWeight: 700 }}>┅ ▼ Thu hẹp</span>
              <span style={{ color: '#64748b' }}>·</span>
              <span style={{ color: '#cbd5e1' }}>Dự báo {year} vs 2026 · Độ dày = $B</span>
            </>
          ) : (
            <>
              <span style={{ color: OUTBOUND_COLOR, fontWeight: 700 }}>Dòng đi / Xuất</span>
              <span style={{ color: '#64748b' }}>·</span>
              <span style={{ color: INBOUND_COLOR, fontWeight: 700 }}>Vốn FDI / Nhập vào</span>
              <span style={{ color: '#64748b' }}>·</span>
              <span style={{ color: DOMESTIC_COLOR, fontWeight: 700 }}>Nội địa</span>
              <span style={{ color: '#64748b' }}>·</span>
              <span style={{ color: '#cbd5e1' }}>1.400 hạt Windy · Độ dày = $B</span>
            </>
          )}
        </div>
      </div>
    </>
  );
}
