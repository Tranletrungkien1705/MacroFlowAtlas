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
  const arcOffset = Math.min(110, dist * 0.22) * curveSign;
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
  if (raw === 'Ả Rập Xê Út') return 'Ả Rập Xê Út';
  return raw;
}

function formatBillionUsd(val) {
  const n = Number(val || 0);
  if (n >= 100) return `$${Math.round(n)}B`;
  if (n >= 10) return `$${n.toFixed(0)}B`;
  return `$${n.toFixed(1)}B`;
}

/**
 * Bản đồ Dòng chảy Rõ nét v3:
 * - Chế độ Toàn cầu (WORLD): Chỉ vẽ Top 28 siêu hành lang liên lục địa sắc nét, không chồng chéo chữ.
 * - Chế độ Focus Quốc gia (e.g. Nga RU, Việt Nam VN...): Làm mờ luồng không liên quan xuống 7% opacity;
 *   tô sáng luồng liên quan bằng 2 màu ngữ nghĩa (Cam = Dòng đi/Xuất khẩu, Xanh ngọc = Dòng vào/Nhập khẩu)
 *   kèm tối đa 6 nhãn chống chồng lấn rõ chữ + Hover Card chi tiết + Legend góc dưới trái.
 */
export default function WindyFlowCanvas({
  map,
  flows,
  activeSector,
  selectedGeoCode,
  selectedProduct,
  allNodes = [],
  visibleMarkers = [],
  isDarkBasemap = true,
  leftSafePx = 336,
  rightSafePx = 548,
  leftDockOpen = true,
  onSelectFlowBadge
}) {
  const heatCanvasRef = useRef(null);
  const canvasRef = useRef(null);
  const drawHeatmapRef = useRef(null);
  const hitCurvesRef = useRef([]);

  const flowsRef = useRef(flows);
  flowsRef.current = flows;
  const selectedGeoRef = useRef(selectedGeoCode);
  selectedGeoRef.current = selectedGeoCode;
  const selectedProdRef = useRef(selectedProduct);
  selectedProdRef.current = selectedProduct;
  const markersRef = useRef(visibleMarkers);
  markersRef.current = visibleMarkers;
  const darkRef = useRef(isDarkBasemap);
  darkRef.current = isDarkBasemap;
  const activeSectorRef = useRef(activeSector);
  activeSectorRef.current = activeSector;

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

  // Chuẩn hóa tập luồng hiển thị:
  // - Toàn cầu (WORLD): Top 28 luồng lớn nhất theo VolumeBillionUsd
  // - Quốc gia: Giữ toàn bộ luồng liên quan tới quốc gia + Top 24 luồng nền mờ 7%
  const displayFlows = useMemo(() => {
    const list = [...(flows || [])].sort(
      (a, b) => (b.volumeBillionUsd || 0) - (a.volumeBillionUsd || 0) || (b.flowIntensity || 0) - (a.flowIntensity || 0)
    );
    const sel = (selectedGeoCode || 'WORLD').toUpperCase();
    if (sel === 'WORLD' || sel.startsWith('REG-')) {
      return list.slice(0, 28);
    }

    const connected = list.filter(
      (e) => e.sourceGeoCode?.toUpperCase() === sel || e.targetGeoCode?.toUpperCase() === sel
    );
    const connectedIds = new Set(connected.map((e) => e.id));
    const background = list.filter((e) => !connectedIds.has(e.id)).slice(0, 24);
    return [...background, ...connected];
  }, [flows, selectedGeoCode]);

  const displayFlowsRef = useRef(displayFlows);
  displayFlowsRef.current = displayFlows;

  const computeBadges = useCallback(() => {
    if (!map) return;
    const size = map.getSize();
    const width = size.x;
    const height = size.y;
    const currentFlows = displayFlowsRef.current || [];
    const sel = (selectedGeoRef.current || 'WORLD').toUpperCase();
    const isFocusCountry = sel !== 'WORLD' && !sel.startsWith('REG-');

    const minX = Math.min(width * 0.42, leftSafePx);
    const maxX = Math.max(minX + 160, width - rightSafePx);
    const minY = 98;
    const maxY = Math.max(180, height - 122);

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
        return { x: pt.x - 52, y: pt.y - 14, w: 124, h: 26 };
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
      // Đặt nhãn dọc theo các vị trí trên cung để tránh trùng nhau và tránh đè marker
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

      const estW = Math.min(235, Math.max(122, label.length * 6.4 + 28));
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
  }, [map, leftSafePx, rightSafePx]);

  useEffect(() => {
    computeBadges();
    drawHeatmapRef.current?.();
  }, [displayFlows, activeSector, selectedGeoCode, selectedProduct, visibleMarkers, computeBadges]);

  useEffect(() => {
    if (!map || !canvasRef.current || !heatCanvasRef.current) return;

    const heatCanvas = heatCanvasRef.current;
    const hCtx = heatCanvas.getContext('2d');
    const canvas = canvasRef.current;
    const ctx = canvas.getContext('2d');
    if (!ctx || !hCtx) return;

    let animId = 0;
    let tick = 0;
    const particleOffsets = Array.from({ length: 12 }, (_, i) => i / 12);

    // 160 hạt dòng chảy nhẹ nhàng chạy dọc hành lang (không làm rối bản đồ)
    const WIND_COUNT = 160;
    const windParticles = Array.from({ length: WIND_COUNT }, (_, i) => ({
      x: ((i * 73) % 1600),
      y: ((i * 137) % 1000),
      age: (i * 17) % 85,
      maxAge: 50 + (i % 45),
      speedScale: 0.7 + (i % 6) * 0.14
    }));

    let lastW = 0;
    let lastH = 0;

    const resize = () => {
      const size = map.getSize();
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      const targetW = Math.max(1, Math.round(size.x * dpr));
      const targetH = Math.max(1, Math.round(size.y * dpr));
      if (targetW !== lastW || targetH !== lastH) {
        lastW = targetW;
        lastH = targetH;
        canvas.width = targetW;
        canvas.height = targetH;
        canvas.style.width = `${size.x}px`;
        canvas.style.height = `${size.y}px`;
        heatCanvas.width = targetW;
        heatCanvas.height = targetH;
        heatCanvas.style.width = `${size.x}px`;
        heatCanvas.style.height = `${size.y}px`;
      }
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
      hCtx.setTransform(dpr, 0, 0, dpr, 0, 0);

      for (let i = 0; i < WIND_COUNT; i++) {
        windParticles[i].x = Math.random() * Math.max(300, size.x);
        windParticles[i].y = Math.random() * Math.max(300, size.y);
      }
      drawHeatmap();
      computeBadges();
    };

    const drawHeatmap = () => {
      const size = map.getSize();
      const width = size.x;
      const height = size.y;
      hCtx.clearRect(0, 0, width, height);

      const nodes = markersRef.current || [];
      const activeGeo = (selectedGeoRef.current || 'WORLD').toUpperCase();

      hCtx.save();
      hCtx.globalCompositeOperation = 'lighter';

      for (let i = 0; i < nodes.length; i++) {
        const node = nodes[i];
        const pt = map.latLngToContainerPoint([node.lat, node.lng]);
        if (pt.x < -140 || pt.x > width + 140 || pt.y < -140 || pt.y > height + 140) continue;
        const isSel = node.code?.toUpperCase() === activeGeo;
        const rad = isSel ? 130 : 62;
        const g = hCtx.createRadialGradient(pt.x, pt.y, 4, pt.x, pt.y, rad);
        g.addColorStop(0, isSel ? 'rgba(245, 158, 11, 0.42)' : 'rgba(56, 189, 248, 0.14)');
        g.addColorStop(0.5, isSel ? 'rgba(16, 185, 129, 0.16)' : 'rgba(14, 165, 233, 0.06)');
        g.addColorStop(1, 'rgba(0, 0, 0, 0)');
        hCtx.fillStyle = g;
        hCtx.beginPath();
        hCtx.arc(pt.x, pt.y, rad, 0, Math.PI * 2);
        hCtx.fill();
      }

      hCtx.restore();
    };

    const drawGridFallback = (width, height) => {
      ctx.save();
      ctx.strokeStyle = darkRef.current ? 'rgba(56, 189, 248, 0.045)' : 'rgba(15, 23, 42, 0.045)';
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

    const drawWindParticleField = (width, height, activeProjectedFlows, advanceTick) => {
      if (activeProjectedFlows.length === 0) return;
      ctx.save();
      ctx.lineCap = 'round';

      for (let i = 0; i < WIND_COUNT; i++) {
        const p = windParticles[i];
        const anchor = activeProjectedFlows[i % activeProjectedFlows.length];
        const dx = anchor.pEnd.x - anchor.pStart.x;
        const dy = anchor.pEnd.y - anchor.pStart.y;
        const mag = Math.hypot(dx, dy) || 1;
        const nx = (dx / mag) * 1.4 * p.speedScale;
        const ny = (dy / mag) * 1.4 * p.speedScale;

        const lifeRatio = Math.sin((p.age / p.maxAge) * Math.PI);
        ctx.beginPath();
        ctx.moveTo(p.x - nx * 3.2, p.y - ny * 3.2);
        ctx.lineTo(p.x, p.y);
        ctx.strokeStyle = anchor.color;
        ctx.globalAlpha = Math.max(0.05, lifeRatio * 0.28);
        ctx.lineWidth = 1.2;
        ctx.stroke();

        if (advanceTick) {
          p.x += nx;
          p.y += ny;
          p.age += 1;
          if (p.age >= p.maxAge || p.x < -20 || p.x > width + 20 || p.y < -20 || p.y > height + 20) {
            const tSeed = ((i * 29) % 100) / 100;
            p.x = anchor.pStart.x + dx * tSeed + (Math.random() - 0.5) * 32;
            p.y = anchor.pStart.y + dy * tSeed + (Math.random() - 0.5) * 32;
            p.age = 0;
          }
        }
      }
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

        const phase = (tick * 1.3) % 1;
        const ringR = 8 + phase * 34;

        ctx.save();
        ctx.beginPath();
        ctx.arc(pt.x, pt.y, ringR, 0, Math.PI * 2);
        ctx.strokeStyle = '#f59e0b';
        ctx.globalAlpha = (1 - phase) * 0.82;
        ctx.lineWidth = 2.2;
        ctx.stroke();
        ctx.restore();
      }
    };

    const drawScene = (advanceTick = true) => {
      const size = map.getSize();
      const width = size.x;
      const height = size.y;
      ctx.clearRect(0, 0, width, height);

      drawGridFallback(width, height);

      const currentFlows = displayFlowsRef.current || [];
      if (advanceTick) {
        tick += 0.011;
      }

      const selGeo = (selectedGeoRef.current || 'WORLD').toUpperCase();
      const isFocusCountry = selGeo !== 'WORLD' && !selGeo.startsWith('REG-');
      const selProd = selectedProdRef.current;
      const selRegions = selProd?.primaryRegions
        ? selProd.primaryRegions.split(',').map((s) => s.trim().toUpperCase())
        : [];
      const hoveredId = hoveredEdgeIdRef.current;

      const maxVol = Math.max(20, ...currentFlows.map((e) => Number(e.volumeBillionUsd || 0)));
      const activeProjected = [];
      const newHitCurves = [];

      // Vẽ từ dưới lên: luồng nền mờ trước, luồng nổi bật sau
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
        const dx = pEnd.x - pStart.x;
        const dy = pEnd.y - pStart.y;
        const dist = Math.hypot(dx, dy);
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

        // Focus mode: khi đang chọn 1 quốc gia, mọi luồng không liên quan mờ xuống đúng 7% opacity
        const dimOther = isFocusCountry ? !matchesGeo : Boolean(selProd) && !matchesProd;
        const isHovered = hoveredId === edge.id;
        const isHighlighted = (isFocusCountry && matchesGeo) || matchesProd || isHovered;

        const color = isFocusCountry && matchesGeo
          ? (isOutbound ? OUTBOUND_COLOR : INBOUND_COLOR)
          : (SECTOR_COLORS[edge.sectorCode] || '#38bdf8');

        const volRatio = Math.sqrt(Math.max(1, Number(edge.volumeBillionUsd || 10)) / maxVol);
        const baseWidth = isFocusCountry && matchesGeo
          ? 2.2 + volRatio * 4.2
          : 1.6 + volRatio * 3.4;

        const { ctrl } = computeControlPoint(pStart, pEnd, edge.id || fIdx);

        if (!dimOther) {
          activeProjected.push({ pStart, pEnd, color });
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
          ctx.lineWidth = 1.1;
          ctx.stroke();
          ctx.restore();
          continue;
        }

        // Glow nhẹ phía ngoài cho luồng rõ nét
        ctx.beginPath();
        ctx.moveTo(pStart.x, pStart.y);
        ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
        ctx.strokeStyle = color;
        ctx.shadowColor = color;
        ctx.shadowBlur = isHovered ? 16 : isHighlighted ? 11 : 6;
        ctx.globalAlpha = isHovered ? 0.55 : isHighlighted ? 0.34 : 0.22;
        ctx.lineWidth = baseWidth + (isHovered ? 4.5 : 2.6);
        ctx.lineCap = 'round';
        ctx.stroke();

        // Đường chính sắc nét (uniform clean thickness scaled by $B)
        ctx.shadowBlur = 0;
        const coreGrad = ctx.createLinearGradient(pStart.x, pStart.y, pEnd.x, pEnd.y);
        coreGrad.addColorStop(0, `${color}aa`);
        coreGrad.addColorStop(0.55, color);
        coreGrad.addColorStop(1, '#f8fafc');
        ctx.beginPath();
        ctx.moveTo(pStart.x, pStart.y);
        ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
        ctx.strokeStyle = coreGrad;
        ctx.globalAlpha = isHovered ? 1 : isHighlighted ? 0.94 : 0.78;
        ctx.lineWidth = baseWidth + (isHovered ? 1.4 : 0);
        ctx.stroke();

        // Mũi tên hướng dòng chảy
        if (dist > 44) {
          const arrowT = 0.78;
          const pt = evalQuad(pStart, ctrl, pEnd, arrowT);
          const tan = evalQuadTangent(pStart, ctrl, pEnd, arrowT);
          const ang = Math.atan2(tan.dy, tan.dx);
          drawArrowHead(
            ctx,
            pt.x,
            pt.y,
            ang,
            isHighlighted ? 7.2 : 5.6,
            color,
            isHovered ? 1 : 0.92
          );
        }

        // Chấm sáng chuyển động dọc hướng chảy
        const intensity = Math.max(20, Math.min(100, edge.flowIntensity || 60));
        const speedFactor = 0.28 + (intensity / 100) * 0.52;
        const dotCount = isHighlighted ? 6 : 4;

        for (let p = 0; p < dotCount; p++) {
          const baseOffset = particleOffsets[p % particleOffsets.length];
          const t = (baseOffset + tick * speedFactor + (fIdx % 7) * 0.09) % 1;
          const head = evalQuad(pStart, ctrl, pEnd, t);

          ctx.beginPath();
          ctx.arc(head.x, head.y, isHighlighted ? 2.8 : 2.1, 0, Math.PI * 2);
          ctx.fillStyle = '#ffffff';
          ctx.globalAlpha = 0.95;
          ctx.fill();
        }

        ctx.restore();
      }

      hitCurvesRef.current = newHitCurves;

      drawWindParticleField(width, height, activeProjected, advanceTick);
      drawRadarHubs(width, height);
    };

    drawHeatmapRef.current = drawHeatmap;

    const onMapMove = () => {
      drawHeatmap();
    };

    const onMapSettle = () => {
      drawHeatmap();
      computeBadges();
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
        hoveredEdgeIdRef.current = best.edge.id;
        setHoveredEdgeInfo({
          edge: best.edge,
          x: pt.x,
          y: pt.y,
          color: best.color,
          isOutbound: best.isOutbound,
          isInbound: best.isInbound
        });
      } else if (hoveredEdgeIdRef.current !== null) {
        hoveredEdgeIdRef.current = null;
        setHoveredEdgeInfo(null);
      }
    };

    const onMouseOut = () => {
      hoveredEdgeIdRef.current = null;
      setHoveredEdgeInfo(null);
    };

    resize();
    map.on('resize viewreset', resize);
    map.on('move zoom', onMapMove);
    map.on('moveend zoomend', onMapSettle);
    map.on('mousemove', onMouseMove);
    map.on('mouseout', onMouseOut);

    const renderFrame = () => {
      try {
        drawScene(true);
      } catch {
        // Giữ vòng lặp vẽ mượt mà nếu resize tạm thời
      }
      animId = requestAnimationFrame(renderFrame);
    };

    animId = requestAnimationFrame(renderFrame);

    return () => {
      drawHeatmapRef.current = null;
      cancelAnimationFrame(animId);
      map.off('resize viewreset', resize);
      map.off('move zoom', onMapMove);
      map.off('moveend zoomend', onMapSettle);
      map.off('mousemove', onMouseMove);
      map.off('mouseout', onMouseOut);
    };
  }, [map, computeBadges]);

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
          opacity: 0.24
        }}
      />
      <canvas
        ref={canvasRef}
        className="windy-flow-canvas"
        data-testid="windy-flow-canvas"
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

      {/* Chú giải bản đồ góc dưới trái rõ nghĩa */}
      <div
        className="flow-map-legend glass-panel"
        data-testid="flow-map-legend"
        style={{ left: `${leftDockOpen ? 330 : 14}px` }}
      >
        <span style={{ color: OUTBOUND_COLOR, fontWeight: 700 }}>🟠 Dòng đi / Xuất khẩu</span>
        <span style={{ color: '#64748b' }}>·</span>
        <span style={{ color: INBOUND_COLOR, fontWeight: 700 }}>🟢 Dòng vào / Nhập khẩu</span>
        <span style={{ color: '#64748b' }}>·</span>
        <span style={{ color: '#cbd5e1' }}>Độ dày = $B</span>
      </div>
    </>
  );
}
