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
  ENERGY: '#eab308'
};

export const OUTBOUND_COLOR = '#f59e0b'; // Cam: Xuất khẩu / Dòng đi
export const INBOUND_COLOR = '#10b981';  // Xanh ngọc: Nhập khẩu / Vốn vào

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
  activeSector,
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
  onSelectFlowBadge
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
  const hoveredEdgeIdRef = useRef(null);
  const lastHoverPosRef = useRef({ x: -9999, y: -9999 });

  const displayFlows = useMemo(() => {
    const list = [...(flows || [])].sort(
      (a, b) => (b.volumeBillionUsd || 0) - (a.volumeBillionUsd || 0) || (b.flowIntensity || 0) - (a.flowIntensity || 0)
    );
    const sel = (selectedGeoCode || 'WORLD').toUpperCase();
    if (sel === 'WORLD' || sel.startsWith('REG-')) {
      return list.slice(0, 32);
    }

    const connected = list.filter(
      (e) => e.sourceGeoCode?.toUpperCase() === sel || e.targetGeoCode?.toUpperCase() === sel
    );
    const connectedIds = new Set(connected.map((e) => e.id));
    const background = list.filter((e) => !connectedIds.has(e.id)).slice(0, 22);
    return [...background, ...connected];
  }, [flows, selectedGeoCode]);

  const displayFlowsRef = useRef(displayFlows);
  displayFlowsRef.current = displayFlows;

  const computeBadges = useCallback(() => {
    if (!map || !showCorridorsRef.current) {
      setCorridorBadges([]);
      return;
    }
    const size = map.getSize();
    const width = size.x;
    const height = size.y;
    const currentFlows = displayFlowsRef.current || [];
    const sel = (selectedGeoRef.current || 'WORLD').toUpperCase();
    const isFocusCountry = sel !== 'WORLD' && !sel.startsWith('REG-');

    const { left: safeLeft, right: safeRight } = safeInsetsRef.current;
    const minX = Math.min(width * 0.42, safeLeft);
    const maxX = Math.max(minX + 160, width - safeRight);
    const minY = 98;
    const maxY = Math.max(180, height - 132);

    const candidates = isFocusCountry
      ? currentFlows.filter(
          (e) => e.sourceGeoCode?.toUpperCase() === sel || e.targetGeoCode?.toUpperCase() === sel
        )
      : currentFlows;

    const ranked = [...candidates].sort(
      (a, b) => (b.volumeBillionUsd || 0) - (a.volumeBillionUsd || 0)
    );

    const placed = (markersRef.current || [])
      .map((m) => {
        if (!Number.isFinite(m.lat) || !Number.isFinite(m.lng)) return null;
        const pt = map.latLngToContainerPoint([m.lat, m.lng]);
        return { x: pt.x - 56, y: pt.y - 16, w: 148, h: 30 };
      })
      .filter(Boolean);

    const badges = [];
    const maxBadges = isFocusCountry ? 6 : 4;
    const COLLISION_PAD = isFocusCountry ? 8 : 26;
    const nMap = nodeMapRef.current;

    for (let i = 0; i < ranked.length && badges.length < maxBadges; i++) {
      const edge = ranked[i];
      if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
          !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
        continue;
      }
      const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
      const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);
      const dist = Math.hypot(pEnd.x - pStart.x, pEnd.y - pStart.y);
      if (dist < 64) continue;

      const { ctrl } = computeControlPoint(pStart, pEnd, edge.id || i);
      const candidateTs = isFocusCountry ? [0.55, 0.42, 0.68, 0.30, 0.78] : [0.5, 0.38];

      const srcNode = nMap.get(edge.sourceGeoCode?.toUpperCase());
      const tgtNode = nMap.get(edge.targetGeoCode?.toUpperCase());
      const srcName = formatShortCountryName(srcNode, edge.sourceGeoCode);
      const tgtName = formatShortCountryName(tgtNode, edge.targetGeoCode);
      const volText = formatBillionUsd(edge.volumeBillionUsd);
      const label = `${srcName} ➔ ${tgtName} · ${volText}`;

      const isOutbound = isFocusCountry && edge.sourceGeoCode?.toUpperCase() === sel;
      const isInbound = isFocusCountry && edge.targetGeoCode?.toUpperCase() === sel;
      const color = isFocusCountry
        ? (isOutbound ? OUTBOUND_COLOR : isInbound ? INBOUND_COLOR : '#38bdf8')
        : (SECTOR_COLORS[edge.sectorCode] || '#38bdf8');

      const estW = Math.min(240, Math.max(122, label.length * 6.4 + 28));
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
        badges.push({
          id: edge.id,
          x: mid.x,
          y: mid.y,
          color,
          directionType: isOutbound ? 'outbound' : isInbound ? 'inbound' : 'global',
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
    computeBadges();
    drawHeatmapRef.current?.();
    rebuildFieldRef.current?.();
  }, [displayFlows, activeSector, selectedGeoCode, selectedProduct, visibleMarkers, showCorridors, showHeatmap, showWindy, lifecycleSummaryMap, computeBadges]);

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
      const width = Math.max(1, size.x);
      const height = Math.max(1, size.y);
      const currentFlows = displayFlowsRef.current || [];
      const selGeo = (selectedGeoRef.current || 'WORLD').toUpperCase();
      const isFocusCountry = selGeo !== 'WORLD' && !selGeo.startsWith('REG-');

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

        const isOutbound = isFocusCountry && edge.sourceGeoCode?.toUpperCase() === selGeo;
        const isInbound = isFocusCountry && edge.targetGeoCode?.toUpperCase() === selGeo;
        const matchesGeo = isOutbound || isInbound;

        // Khi Focus 1 quốc gia, ưu tiên cực mạnh luồng Xuất (cam) và Nhập (xanh ngọc) của quốc gia đó
        if (isFocusCountry && !matchesGeo && currentFlows.some((e) => e.sourceGeoCode?.toUpperCase() === selGeo || e.targetGeoCode?.toUpperCase() === selGeo)) {
          continue;
        }

        const colorHex = isFocusCountry && matchesGeo
          ? (isOutbound ? OUTBOUND_COLOR : INBOUND_COLOR)
          : (SECTOR_COLORS[edge.sectorCode] || '#38bdf8');
        const rgb = hexToRgb(colorHex);

        const { ctrl } = computeControlPoint(pStart, pEnd, edge.id || i);
        const volWeight = Math.max(0.6, Math.sqrt(Math.max(4, Number(edge.volumeBillionUsd || 15))) * 0.28) * (matchesGeo ? 2.4 : 1.0);
        const speedBase = 1.45 + Math.min(2.2, (Number(edge.flowIntensity || 65) / 100) * 1.9);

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
      const width = size.x;
      const height = size.y;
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

        const pt = map.latLngToContainerPoint([node.lat, node.lng]);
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
      const width = size.x;
      const height = size.y;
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
          const aConn = a.sourceGeoCode?.toUpperCase() === selGeo || a.targetGeoCode?.toUpperCase() === selGeo ? 1 : 0;
          const bConn = b.sourceGeoCode?.toUpperCase() === selGeo || b.targetGeoCode?.toUpperCase() === selGeo ? 1 : 0;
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

          const isOutbound = edge.sourceGeoCode?.toUpperCase() === selGeo;
          const isInbound = edge.targetGeoCode?.toUpperCase() === selGeo;
          const matchesGeo = isOutbound || isInbound;
          const matchesProd = selProd
            ? (edge.sectorCode === selProd.sectorCode &&
                (selRegions.includes(edge.sourceGeoCode?.toUpperCase()) ||
                  selRegions.includes(edge.targetGeoCode?.toUpperCase()) ||
                  edge.featuredProducts?.some((fp) => fp.code === selProd.code)))
            : false;

          const dimOther = isFocusCountry ? !matchesGeo : Boolean(selProd) && !matchesProd;
          const isHovered = hoveredId === edge.id;
          const isHighlighted = (isFocusCountry && matchesGeo) || matchesProd || isHovered;

          const color = isFocusCountry && matchesGeo
            ? (isOutbound ? OUTBOUND_COLOR : INBOUND_COLOR)
            : (SECTOR_COLORS[edge.sectorCode] || '#38bdf8');

          const volRatio = Math.sqrt(Math.max(1, Number(edge.volumeBillionUsd || 10)) / maxVol);
          const baseWidth = isFocusCountry && matchesGeo
            ? 2.2 + volRatio * 4.2
            : 1.5 + volRatio * 3.1;

          const { ctrl } = computeControlPoint(pStart, pEnd, edge.id || fIdx);

          if (!dimOther) {
            const pts = [];
            for (let s = 1; s <= 9; s++) {
              pts.push(evalQuad(pStart, ctrl, pEnd, s / 10));
            }
            newHitCurves.push({ edge, pts, color, isOutbound, isInbound });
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
          ctx.beginPath();
          ctx.moveTo(pStart.x, pStart.y);
          ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
          ctx.strokeStyle = color;
          ctx.lineCap = 'round';
          ctx.globalAlpha = isHovered ? 0.22 : isHighlighted ? 0.14 : 0.08;
          ctx.lineWidth = baseWidth + (isHovered ? 10.5 : isHighlighted ? 7.5 : 5.0);
          ctx.stroke();

          ctx.globalAlpha = isHovered ? 0.44 : isHighlighted ? 0.28 : 0.16;
          ctx.lineWidth = baseWidth + (isHovered ? 4.5 : 2.6);
          ctx.stroke();

          // Ruy-băng lõi sắc nét
          const coreGrad = ctx.createLinearGradient(pStart.x, pStart.y, pEnd.x, pEnd.y);
          coreGrad.addColorStop(0, `${color}aa`);
          coreGrad.addColorStop(0.55, color);
          coreGrad.addColorStop(1, '#f8fafc');
          ctx.beginPath();
          ctx.moveTo(pStart.x, pStart.y);
          ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
          ctx.strokeStyle = coreGrad;
          ctx.globalAlpha = isHovered ? 1 : isHighlighted ? 0.94 : 0.72;
          ctx.lineWidth = baseWidth + (isHovered ? 1.4 : 0);
          ctx.stroke();

          if (dist > 44) {
            const arrowT = 0.78;
            const pt = evalQuad(pStart, ctrl, pEnd, arrowT);
            const tan = evalQuadTangent(pStart, ctrl, pEnd, arrowT);
            const ang = Math.atan2(tan.dy, tan.dx);
            drawArrowHead(ctx, pt.x, pt.y, ang, isHighlighted ? 7.2 : 5.4, color, isHovered ? 1 : 0.92);
          }

          // Xung năng lượng chạy dọc hành lang
          const intensity = Math.max(20, Math.min(100, edge.flowIntensity || 60));
          const speedFactor = 0.3 + (intensity / 100) * 0.55;
          const dotCount = isHighlighted ? 6 : 3;

          for (let p = 0; p < dotCount; p++) {
            const baseOffset = pulseOffsets[p % pulseOffsets.length];
            const t = (baseOffset + tick * speedFactor + (fIdx % 7) * 0.09) % 1;
            const head = evalQuad(pStart, ctrl, pEnd, t);

            ctx.beginPath();
            ctx.arc(head.x, head.y, isHighlighted ? 2.8 : 2.0, 0, Math.PI * 2);
            ctx.fillStyle = '#ffffff';
            ctx.globalAlpha = 0.95;
            ctx.fill();
          }

          ctx.restore();
        }
      }

      hitCurvesRef.current = newHitCurves;
      drawRadarHubs(width, height);
    };

    drawHeatmapRef.current = drawHeatmap;
    rebuildFieldRef.current = rebuildVectorField;

    const onMapMove = () => {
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

    const onMouseMove = (ev) => {
      const pt = ev.containerPoint;
      if (!pt) return;
      const curves = hitCurvesRef.current;
      let best = null;
      let bestDist = 14;

      for (let i = 0; i < curves.length; i++) {
        const c = curves[i];
        for (let j = 0; j < c.pts.length; j++) {
          const d = Math.hypot(c.pts[j].x - pt.x, c.pts[j].y - pt.y);
          if (d < bestDist) {
            bestDist = d;
            best = c;
          }
        }
      }

      if (best) {
        const moved = Math.hypot(pt.x - lastHoverPosRef.current.x, pt.y - lastHoverPosRef.current.y);
        if (hoveredEdgeIdRef.current !== best.edge.id || moved > 8) {
          hoveredEdgeIdRef.current = best.edge.id;
          lastHoverPosRef.current = { x: pt.x, y: pt.y };
          setHoveredEdgeInfo({
            edge: best.edge,
            x: pt.x,
            y: pt.y,
            color: best.color,
            isOutbound: best.isOutbound,
            isInbound: best.isInbound
          });
        }
      } else if (hoveredEdgeIdRef.current !== null) {
        hoveredEdgeIdRef.current = null;
        lastHoverPosRef.current = { x: -9999, y: -9999 };
        setHoveredEdgeInfo(null);
      }
    };

    const onMouseOut = () => {
      if (hoveredEdgeIdRef.current !== null) {
        hoveredEdgeIdRef.current = null;
        lastHoverPosRef.current = { x: -9999, y: -9999 };
        setHoveredEdgeInfo(null);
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
  }, [map]);

  const hoverSrcNode = hoveredEdgeInfo ? nodeMap.get(hoveredEdgeInfo.edge.sourceGeoCode?.toUpperCase()) : null;
  const hoverTgtNode = hoveredEdgeInfo ? nodeMap.get(hoveredEdgeInfo.edge.targetGeoCode?.toUpperCase()) : null;
  const hoverProd = hoveredEdgeInfo?.edge?.featuredProducts?.[0] || null;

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
            onClick={() => onSelectFlowBadge && onSelectFlowBadge(b.edge, b.topProduct)}
          >
            <span className="corridor-dot" style={{ background: b.color, boxShadow: `0 0 8px ${b.color}` }} />
            <span>{b.label}</span>
          </button>
        ))}
      </div>

      {/* Hover Card thông tin chi tiết dòng chảy khi di chuột lên cung đường */}
      {hoveredEdgeInfo && (
        <div
          className="flow-hover-tooltip glass-panel"
          data-testid="flow-hover-tooltip"
          style={{
            left: `${Math.min((typeof window !== 'undefined' ? window.innerWidth - 320 : 900), hoveredEdgeInfo.x + 16)}px`,
            top: `${Math.max(100, hoveredEdgeInfo.y - 18)}px`,
            borderColor: hoveredEdgeInfo.color
          }}
        >
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: 4 }}>
            <span style={{ fontSize: 12, fontWeight: 800, color: '#f8fafc' }}>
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
              {hoveredEdgeInfo.isOutbound ? '🟠 Xuất khẩu / Đi' : hoveredEdgeInfo.isInbound ? '🟢 Nhập khẩu / Vào' : hoveredEdgeInfo.edge.sectorCode}
            </span>
          </div>
          <div style={{ fontSize: 11, color: '#cbd5e1', marginBottom: 4 }}>
            <strong>Ngành:</strong> {hoveredEdgeInfo.edge.sectorCode}
            {hoverProd ? <> · <strong>SP chính:</strong> {hoverProd.nameVi}</> : null}
          </div>
          <div style={{ display: 'flex', gap: 12, fontSize: 11, marginBottom: 4 }}>
            <span>Quy mô: <strong style={{ color: '#fbbf24' }}>{formatBillionUsd(hoveredEdgeInfo.edge.volumeBillionUsd)}</strong></span>
            <span>Tăng trưởng: <strong style={{ color: '#4ade80' }}>+{Number(hoveredEdgeInfo.edge.growthRatePct || 0).toFixed(1)}%</strong></span>
          </div>
          <div style={{ fontSize: 10.5, color: '#94a3b8', lineHeight: 1.4 }}>
            {hoveredEdgeInfo.edge.narrative}
          </div>
        </div>
      )}

      {/* HUD Lớp bản đồ Windy + Chú giải góc dưới trái */}
      <div
        className="windy-hud-stack"
        style={{ left: `${leftDockOpen ? 330 : 14}px` }}
      >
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
          <span style={{ color: OUTBOUND_COLOR, fontWeight: 700 }}>🟠 Dòng đi / Xuất khẩu</span>
          <span style={{ color: '#64748b' }}>·</span>
          <span style={{ color: INBOUND_COLOR, fontWeight: 700 }}>🟢 Dòng vào / Nhập khẩu</span>
          <span style={{ color: '#64748b' }}>·</span>
          <span style={{ color: '#cbd5e1' }}>1.400 hạt Windy · Độ dày = $B</span>
        </div>
      </div>
    </>
  );
}
