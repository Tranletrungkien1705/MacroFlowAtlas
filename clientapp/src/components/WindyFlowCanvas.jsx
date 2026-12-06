import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * Bảng màu chuẩn theo từng ngành để vẽ các luồng dòng chảy kiểu Windy / Bloomberg / OEC.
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
  ctx.lineTo(-size * 0.78, -size * 0.56);
  ctx.lineTo(-size * 0.42, 0);
  ctx.lineTo(-size * 0.78, size * 0.56);
  ctx.closePath();
  ctx.fillStyle = color;
  ctx.globalAlpha = alpha;
  ctx.fill();
  ctx.restore();
}

function computeControlPoint(pStart, pEnd, fIdx) {
  const dx = pEnd.x - pStart.x;
  const dy = pEnd.y - pStart.y;
  const dist = Math.hypot(dx, dy);
  const curveSign = fIdx % 2 === 0 ? 1 : -1;
  const arcOffset = Math.min(115, dist * 0.24) * curveSign;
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

/**
 * Lớp phủ Windy.com thực thụ gồm 3 tầng đồng bộ 60fps với Leaflet:
 * 1. Tầng Heatmap Nhiệt Kinh tế (Economic Thermal Field Canvas, mix-blend-mode: screen)
 * 2. Tầng 720 hạt dòng chảy khí quyển (Windy Vector Particle Field) + Đường cong Bezier phát sáng & Radar Hub Rings
 * 3. Tầng Nhãn hành lang sản phẩm chống chồng lấn (8 Corridor Badges có thể click)
 */
export default function WindyFlowCanvas({
  map,
  flows,
  activeSector,
  selectedGeoCode,
  selectedProduct,
  visibleMarkers = [],
  isDarkBasemap = true,
  leftSafePx = 336,
  rightSafePx = 548,
  onSelectFlowBadge
}) {
  const heatCanvasRef = useRef(null);
  const canvasRef = useRef(null);
  const drawHeatmapRef = useRef(null);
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

  const [corridorBadges, setCorridorBadges] = useState([]);

  const computeBadges = useCallback(() => {
    if (!map) return;
    const size = map.getSize();
    const width = size.x;
    const height = size.y;
    const currentFlows = flowsRef.current || [];

    const minX = Math.min(width * 0.4, leftSafePx);
    const maxX = Math.max(minX + 160, width - rightSafePx);
    const minY = 78;
    const maxY = Math.max(150, height - 112);

    const ranked = [...currentFlows]
      .sort((a, b) => (b.flowIntensity || 0) - (a.flowIntensity || 0));

    // Khởi tạo danh sách vùng cấm từ chính các marker địa lý đang hiển thị để pill không đè lên tên quốc gia/thành phố
    const placed = (markersRef.current || [])
      .map((m) => {
        if (!Number.isFinite(m.lat) || !Number.isFinite(m.lng)) return null;
        const pt = map.latLngToContainerPoint([m.lat, m.lng]);
        return { x: pt.x - 56, y: pt.y - 16, w: 144, h: 30 };
      })
      .filter(Boolean);

    const badges = [];
    const COLLISION_PAD = 26;

    for (let i = 0; i < ranked.length && badges.length < 5; i++) {
      const edge = ranked[i];
      if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
          !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
        continue;
      }
      const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
      const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);
      const dist = Math.hypot(pEnd.x - pStart.x, pEnd.y - pStart.y);
      if (dist < 72) continue;

      const { ctrl } = computeControlPoint(pStart, pEnd, i);
      const mid = evalQuad(pStart, ctrl, pEnd, 0.5);

      const topProd = edge.featuredProducts && edge.featuredProducts[0];
      const prodText = topProd
        ? (topProd.nameVi.length > 20 ? `${topProd.nameVi.slice(0, 19)}…` : topProd.nameVi)
        : (edge.directionLabel?.split('->')[0]?.trim() || edge.sectorCode);
      const growthText = `${edge.growthRatePct >= 0 ? '+' : ''}${Number(edge.growthRatePct || 0).toFixed(0)}%`;
      const label = `${prodText} · ${growthText}`;

      const estW = Math.min(220, Math.max(116, label.length * 6.8 + 34));
      const estH = 26;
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
        color: SECTOR_COLORS[edge.sectorCode] || '#38bdf8',
        label,
        volume: edge.volumeBillionUsd,
        edge,
        topProduct: topProd || null
      });
    }

    setCorridorBadges(badges);
  }, [map, leftSafePx, rightSafePx]);

  useEffect(() => {
    computeBadges();
    drawHeatmapRef.current?.();
  }, [flows, activeSector, selectedGeoCode, selectedProduct, visibleMarkers, computeBadges]);

  useEffect(() => {
    if (!map || !canvasRef.current || !heatCanvasRef.current) return;

    const heatCanvas = heatCanvasRef.current;
    const hCtx = heatCanvas.getContext('2d');
    const canvas = canvasRef.current;
    const ctx = canvas.getContext('2d');
    if (!ctx || !hCtx) return;

    let animId = 0;
    let tick = 0;
    const particleOffsets = Array.from({ length: 16 }, (_, i) => i / 16);

    // 720 hạt trường gió/vốn Windy-style chuyển động liên tục trên toàn vùng bản đồ
    const WIND_COUNT = 720;
    const windParticles = Array.from({ length: WIND_COUNT }, (_, i) => ({
      x: ((i * 73) % 1600),
      y: ((i * 137) % 1000),
      age: (i * 17) % 90,
      maxAge: 55 + (i % 55),
      speedScale: 0.75 + (i % 7) * 0.14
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

      const currentFlows = flowsRef.current || [];
      const nodes = markersRef.current || [];
      const secColor = SECTOR_COLORS[activeSectorRef.current] || null;

      // Vẽ trường nhiệt kinh tế nền (Teal -> Emerald -> Gold -> Coral -> Magenta)
      hCtx.save();
      hCtx.globalCompositeOperation = 'lighter';

      for (let i = 0; i < currentFlows.length; i++) {
        const edge = currentFlows[i];
        if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
            !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
          continue;
        }
        const pS = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
        const pE = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);
        if (
          Math.max(pS.x, pE.x) < -240 ||
          Math.min(pS.x, pE.x) > width + 240 ||
          Math.max(pS.y, pE.y) < -240 ||
          Math.min(pS.y, pE.y) > height + 240
        ) {
          continue;
        }

        const intensity = Math.max(0.25, Math.min(1, (edge.flowIntensity || 60) / 100));
        const midX = (pS.x + pE.x) * 0.5;
        const midY = (pS.y + pE.y) * 0.5;
        const baseColor = secColor || SECTOR_COLORS[edge.sectorCode] || '#38bdf8';

        // Tâm nhiệt tại nguồn + đích + điểm giữa hành lang
        const spots = [
          { x: pS.x, y: pS.y, r: 90 + intensity * 75, c1: 'rgba(13, 148, 136, 0.24)', c2: 'rgba(16, 185, 129, 0.14)' },
          { x: midX, y: midY, r: 75 + intensity * 65, c1: `${baseColor}33`, c2: 'rgba(245, 158, 11, 0.10)' },
          { x: pE.x, y: pE.y, r: 105 + intensity * 85, c1: 'rgba(217, 70, 239, 0.22)', c2: 'rgba(244, 63, 94, 0.14)' }
        ];

        for (let s = 0; s < spots.length; s++) {
          const sp = spots[s];
          if (sp.x < -sp.r || sp.x > width + sp.r || sp.y < -sp.r || sp.y > height + sp.r) continue;
          const g = hCtx.createRadialGradient(sp.x, sp.y, 4, sp.x, sp.y, sp.r);
          g.addColorStop(0, sp.c1);
          g.addColorStop(0.45, sp.c2);
          g.addColorStop(1, 'rgba(0, 0, 0, 0)');
          hCtx.fillStyle = g;
          hCtx.beginPath();
          hCtx.arc(sp.x, sp.y, sp.r, 0, Math.PI * 2);
          hCtx.fill();
        }
      }

      // Bổ sung quầng nhiệt tại các nút địa lý đang hiện diện
      for (let i = 0; i < nodes.length; i++) {
        const node = nodes[i];
        const pt = map.latLngToContainerPoint([node.lat, node.lng]);
        if (pt.x < -160 || pt.x > width + 160 || pt.y < -160 || pt.y > height + 160) continue;
        const isSel = node.code === selectedGeoRef.current;
        const rad = isSel ? 170 : 105;
        const g = hCtx.createRadialGradient(pt.x, pt.y, 6, pt.x, pt.y, rad);
        g.addColorStop(0, isSel ? 'rgba(245, 158, 11, 0.34)' : 'rgba(56, 189, 248, 0.18)');
        g.addColorStop(0.45, isSel ? 'rgba(244, 63, 94, 0.20)' : 'rgba(16, 185, 129, 0.10)');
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
      ctx.strokeStyle = darkRef.current ? 'rgba(56, 189, 248, 0.055)' : 'rgba(15, 23, 42, 0.06)';
      ctx.lineWidth = 1;
      for (let lat = -60; lat <= 75; lat += 15) {
        const p1 = map.latLngToContainerPoint([lat, -170]);
        const p2 = map.latLngToContainerPoint([lat, 175]);
        ctx.beginPath();
        ctx.moveTo(0, p1.y);
        ctx.lineTo(width, p2.y);
        ctx.stroke();
      }
      for (let lng = -150; lng <= 150; lng += 30) {
        const p1 = map.latLngToContainerPoint([75, lng]);
        const p2 = map.latLngToContainerPoint([-60, lng]);
        ctx.beginPath();
        ctx.moveTo(p1.x, 0);
        ctx.lineTo(p2.x, height);
        ctx.stroke();
      }
      ctx.restore();
    };

    const drawWindParticleField = (width, height, projectedFlows, advanceTick) => {
      const secColor = SECTOR_COLORS[activeSectorRef.current] || '#7dd3fc';
      ctx.save();
      ctx.lineCap = 'round';

      for (let i = 0; i < WIND_COUNT; i++) {
        const p = windParticles[i];

        // Nội suy vận tốc từ các hành lang gần nhất + luồng gió Đông-Tây khí quyển nhẹ
        let vx = 0.85;
        let vy = Math.sin((p.x + tick * 60) * 0.008) * 0.35;
        let weightSum = 0.25;
        let pColor = secColor;

        for (let f = 0; f < projectedFlows.length; f++) {
          const pf = projectedFlows[f];
          const mx = pf.midX;
          const my = pf.midY;
          const d2 = (p.x - mx) * (p.x - mx) + (p.y - my) * (p.y - my);
          if (d2 < 90000) {
            const w = 1 / (1 + d2 * 0.00018);
            vx += pf.ux * w * 2.2;
            vy += pf.uy * w * 2.2;
            weightSum += w;
            if (w > 0.38) {
              pColor = pf.color;
            }
          }
        }

        vx /= weightSum;
        vy /= weightSum;
        const mag = Math.hypot(vx, vy) || 1;
        const step = (1.35 + Math.min(2.2, mag * 0.65)) * p.speedScale;
        const nx = (vx / mag) * step;
        const ny = (vy / mag) * step;

        const prevX = p.x - nx * 4.2;
        const prevY = p.y - ny * 4.2;

        const lifeRatio = Math.sin((p.age / p.maxAge) * Math.PI);
        ctx.beginPath();
        ctx.moveTo(prevX, prevY);
        ctx.lineTo(p.x, p.y);
        ctx.strokeStyle = i % 5 === 0 ? '#fde68a' : i % 3 === 0 ? '#ffffff' : pColor;
        ctx.globalAlpha = Math.max(0.08, lifeRatio * 0.42);
        ctx.lineWidth = i % 7 === 0 ? 1.6 : 1.05;
        ctx.stroke();

        if (advanceTick) {
          p.x += nx;
          p.y += ny;
          p.age += 1;

          if (
            p.age >= p.maxAge ||
            p.x < -20 ||
            p.x > width + 20 ||
            p.y < -20 ||
            p.y > height + 20
          ) {
            if (projectedFlows.length > 0 && i % 2 === 0) {
              const anchor = projectedFlows[i % projectedFlows.length];
              const jitter = 60;
              const tSeed = ((i * 31) % 100) / 100;
              p.x = anchor.pStart.x + (anchor.pEnd.x - anchor.pStart.x) * tSeed + (Math.random() - 0.5) * jitter;
              p.y = anchor.pStart.y + (anchor.pEnd.y - anchor.pStart.y) * tSeed + (Math.random() - 0.5) * jitter;
            } else {
              p.x = Math.random() * width;
              p.y = Math.random() * height;
            }
            p.age = 0;
          }
        }
      }

      ctx.restore();
    };

    const drawRadarHubs = (width, height) => {
      const nodes = markersRef.current || [];
      const activeGeo = selectedGeoRef.current;

      for (let i = 0; i < nodes.length; i++) {
        const node = nodes[i];
        const pt = map.latLngToContainerPoint([node.lat, node.lng]);
        if (pt.x < -50 || pt.x > width + 50 || pt.y < -50 || pt.y > height + 50) continue;

        const isSel = node.code === activeGeo;
        const phase = (tick * 1.4 + i * 0.37) % 1;
        const maxR = isSel ? 36 : 22;
        const ringR = 5 + phase * maxR;

        ctx.save();
        ctx.beginPath();
        ctx.arc(pt.x, pt.y, ringR, 0, Math.PI * 2);
        ctx.strokeStyle = isSel ? '#f59e0b' : 'rgba(56, 189, 248, 0.72)';
        ctx.globalAlpha = (1 - phase) * (isSel ? 0.78 : 0.36);
        ctx.lineWidth = isSel ? 2.4 : 1.3;
        ctx.stroke();

        if (isSel) {
          const glow = ctx.createRadialGradient(pt.x, pt.y, 2, pt.x, pt.y, 30);
          glow.addColorStop(0, 'rgba(245, 158, 11, 0.52)');
          glow.addColorStop(1, 'rgba(245, 158, 11, 0)');
          ctx.fillStyle = glow;
          ctx.globalAlpha = 1;
          ctx.beginPath();
          ctx.arc(pt.x, pt.y, 30, 0, Math.PI * 2);
          ctx.fill();
        }
        ctx.restore();
      }
    };

    const drawScene = (advanceTick = true) => {
      const size = map.getSize();
      const width = size.x;
      const height = size.y;
      ctx.clearRect(0, 0, width, height);

      drawGridFallback(width, height);

      const currentFlows = flowsRef.current || [];
      if (advanceTick) {
        tick += 0.013;
      }

      const selGeo = selectedGeoRef.current;
      const selProd = selectedProdRef.current;
      const selRegions = selProd?.primaryRegions
        ? selProd.primaryRegions.split(',').map((s) => s.trim().toUpperCase())
        : [];

      const projectedFlows = [];

      for (let fIdx = 0; fIdx < currentFlows.length; fIdx++) {
        const edge = currentFlows[fIdx];
        if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
            !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
          continue;
        }
        const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
        const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);
        const dx = pEnd.x - pStart.x;
        const dy = pEnd.y - pStart.y;
        const dist = Math.hypot(dx, dy);
        if (dist < 6) continue;

        if (
          Math.max(pStart.x, pEnd.x) < -150 ||
          Math.min(pStart.x, pEnd.x) > width + 150 ||
          Math.max(pStart.y, pEnd.y) < -150 ||
          Math.min(pStart.y, pEnd.y) > height + 150
        ) {
          continue;
        }

        const color = SECTOR_COLORS[edge.sectorCode] || '#38bdf8';
        projectedFlows.push({
          pStart,
          pEnd,
          midX: (pStart.x + pEnd.x) * 0.5,
          midY: (pStart.y + pEnd.y) * 0.5,
          ux: dx / dist,
          uy: dy / dist,
          color
        });
      }

      // 1. Vẽ 720 hạt trường dòng chảy khí quyển Windy
      drawWindParticleField(width, height, projectedFlows, advanceTick);

      // 2. Vẽ các vòng Radar Hub
      drawRadarHubs(width, height);

      // 3. Vẽ các dải Bezier phát sáng đa lớp & sao chổi dòng vốn
      for (let fIdx = 0; fIdx < currentFlows.length; fIdx++) {
        const edge = currentFlows[fIdx];
        if (!Number.isFinite(edge.sourceLat) || !Number.isFinite(edge.sourceLng) ||
            !Number.isFinite(edge.targetLat) || !Number.isFinite(edge.targetLng)) {
          continue;
        }
        const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
        const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);

        const dx = pEnd.x - pStart.x;
        const dy = pEnd.y - pStart.y;
        const dist = Math.hypot(dx, dy);
        if (dist < 6) continue;

        if (
          Math.max(pStart.x, pEnd.x) < -140 ||
          Math.min(pStart.x, pEnd.x) > width + 140 ||
          Math.max(pStart.y, pEnd.y) < -140 ||
          Math.min(pStart.y, pEnd.y) > height + 140
        ) {
          continue;
        }

        const color = SECTOR_COLORS[edge.sectorCode] || '#38bdf8';
        const intensity = Math.max(12, Math.min(100, edge.flowIntensity || 60));
        const matchesGeo = edge.sourceGeoCode === selGeo || edge.targetGeoCode === selGeo;
        const matchesProd = selProd
          ? (edge.sectorCode === selProd.sectorCode &&
              (selRegions.includes(edge.sourceGeoCode) ||
                selRegions.includes(edge.targetGeoCode) ||
                edge.featuredProducts?.some((fp) => fp.code === selProd.code)))
          : false;
        const isHighlighted = matchesProd || matchesGeo;
        const dimOther = Boolean(selProd) && !matchesProd;

        const { ctrl } = computeControlPoint(pStart, pEnd, fIdx);

        ctx.save();

        // Outer Glow
        ctx.beginPath();
        ctx.moveTo(pStart.x, pStart.y);
        ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
        ctx.strokeStyle = color;
        ctx.shadowColor = color;
        ctx.shadowBlur = isHighlighted ? 18 : 12;
        ctx.globalAlpha = dimOther ? 0.08 : isHighlighted ? 0.38 : 0.24;
        ctx.lineWidth = isHighlighted ? 8.5 : 4.2 + (intensity / 100) * 3.8;
        ctx.lineCap = 'round';
        ctx.stroke();

        // Core Beam
        ctx.shadowBlur = 0;
        const coreGrad = ctx.createLinearGradient(pStart.x, pStart.y, pEnd.x, pEnd.y);
        coreGrad.addColorStop(0, `${color}55`);
        coreGrad.addColorStop(0.5, color);
        coreGrad.addColorStop(1, '#ffffff');
        ctx.beginPath();
        ctx.moveTo(pStart.x, pStart.y);
        ctx.quadraticCurveTo(ctrl.x, ctrl.y, pEnd.x, pEnd.y);
        ctx.strokeStyle = coreGrad;
        ctx.globalAlpha = dimOther ? 0.14 : isHighlighted ? 0.94 : 0.5 + (intensity / 100) * 0.28;
        ctx.lineWidth = isHighlighted ? 3.5 : 1.9 + (intensity / 100) * 1.9;
        ctx.stroke();

        // Directional Arrowheads
        if (!dimOther && dist > 46) {
          for (const arrowT of [0.58, 0.88]) {
            const pt = evalQuad(pStart, ctrl, pEnd, arrowT);
            const tan = evalQuadTangent(pStart, ctrl, pEnd, arrowT);
            const ang = Math.atan2(tan.dy, tan.dx);
            drawArrowHead(
              ctx,
              pt.x,
              pt.y,
              ang,
              isHighlighted ? 7.5 : 5.5,
              arrowT > 0.8 ? '#ffffff' : color,
              isHighlighted ? 0.95 : 0.76
            );
          }
        }

        // Corridor Comet Particles
        const speedFactor = 0.34 + (intensity / 100) * 0.9;
        const particleCount = dimOther ? 2 : Math.max(4, Math.round((intensity / 100) * 10));

        for (let p = 0; p < particleCount; p++) {
          const baseOffset = particleOffsets[p % particleOffsets.length];
          const t = (baseOffset + tick * speedFactor + fIdx * 0.07) % 1;
          const tTail = Math.max(0, t - 0.1);

          const head = evalQuad(pStart, ctrl, pEnd, t);
          const tail = evalQuad(pStart, ctrl, pEnd, tTail);

          const grad = ctx.createLinearGradient(tail.x, tail.y, head.x, head.y);
          grad.addColorStop(0, 'rgba(255,255,255,0)');
          grad.addColorStop(0.55, color);
          grad.addColorStop(1, '#ffffff');

          ctx.beginPath();
          ctx.moveTo(tail.x, tail.y);
          ctx.lineTo(head.x, head.y);
          ctx.strokeStyle = grad;
          ctx.globalAlpha = dimOther ? 0.18 : isHighlighted ? 0.98 : 0.84;
          ctx.lineWidth = isHighlighted ? 3.2 : 2.2;
          ctx.lineCap = 'round';
          ctx.stroke();

          ctx.beginPath();
          ctx.arc(head.x, head.y, isHighlighted ? 3.0 : 2.1, 0, Math.PI * 2);
          ctx.fillStyle = '#ffffff';
          ctx.globalAlpha = dimOther ? 0.25 : 0.96;
          ctx.fill();
        }

        // Destination Convergence Glow
        if (!dimOther) {
          const pulse = 3.5 + Math.sin(tick * 4 + fIdx) * 1.6;
          ctx.beginPath();
          ctx.arc(pEnd.x, pEnd.y, pulse, 0, Math.PI * 2);
          ctx.fillStyle = color;
          ctx.globalAlpha = isHighlighted ? 0.48 : 0.28;
          ctx.fill();
        }

        ctx.restore();
      }
    };

    drawHeatmapRef.current = drawHeatmap;

    const onMapMove = () => {
      drawHeatmap();
    };

    const onMapSettle = () => {
      drawHeatmap();
      computeBadges();
    };

    resize();
    map.on('resize viewreset', resize);
    map.on('move zoom', onMapMove);
    map.on('moveend zoomend', onMapSettle);

    const renderFrame = () => {
      try {
        drawScene(true);
      } catch {
        // Bỏ qua lỗi khung hình đơn lẻ để RAF không bị dừng vĩnh viễn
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
    };
  }, [map, computeBadges]);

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
          opacity: 0.44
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
              borderColor: `${b.color}88`
            }}
            title={`${b.edge.directionLabel} · $${Number(b.volume || 0).toFixed(1)}B`}
            onClick={() => onSelectFlowBadge && onSelectFlowBadge(b.edge, b.topProduct)}
          >
            <span className="corridor-dot" style={{ background: b.color, boxShadow: `0 0 8px ${b.color}` }} />
            <span>{b.label}</span>
          </button>
        ))}
      </div>
    </>
  );
}
