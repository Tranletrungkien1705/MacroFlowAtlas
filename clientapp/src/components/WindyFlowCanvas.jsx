import { useEffect, useRef } from 'react';

/**
 * Bảng màu chuẩn theo từng ngành để vẽ các luồng dòng chảy kiểu Windy.com.
 */
const SECTOR_COLORS = {
  SERVICES: '#38bdf8',
  ECONOMY: '#f59e0b',
  HEALTHCARE: '#f43f5e',
  SCIENCE: '#a855f7',
  CONSTRUCTION: '#fb923c',
  INDUSTRY: '#6366f1',
  AGRICULTURE: '#22c55e',
  ENERGY: '#eab308'
};

/**
 * Lớp phủ HTML5 Canvas đồng bộ trực tiếp với bản đồ Leaflet (move/zoom/resize).
 * Vẽ lưới kinh-vĩ tuyến khí quyển tối, đường cong dòng chảy Bezier phát sáng và
 * các hạt chuyển động liên tục theo cường độ luồng lưu trên cơ sở dữ liệu server.
 *
 * @param {{
 *   map: import('leaflet').Map | null,
 *   flows: Array<object>,
 *   activeSector: string,
 *   selectedGeoCode: string
 * }} props Thuộc tính truyền vào lớp phủ dòng chảy Windy.
 */
export default function WindyFlowCanvas({ map, flows, activeSector, selectedGeoCode }) {
  const canvasRef = useRef(null);
  const flowsRef = useRef(flows);
  flowsRef.current = flows;
  const selectedRef = useRef(selectedGeoCode);
  selectedRef.current = selectedGeoCode;

  useEffect(() => {
    if (!map || !canvasRef.current) return;

    const canvas = canvasRef.current;
    const ctx = canvas.getContext('2d');
    let animId = 0;
    let tick = 0;

    // Khởi tạo trạng thái hạt chuyển động độc lập theo từng cạnh dòng chảy
    const particleOffsets = Array.from({ length: 14 }, (_, i) => i / 14);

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
      }
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    };

    const drawGridFallback = (width, height) => {
      ctx.save();
      ctx.strokeStyle = 'rgba(56, 189, 248, 0.05)';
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

    const drawScene = (advanceTick = true) => {
      const size = map.getSize();
      const width = size.x;
      const height = size.y;
      ctx.clearRect(0, 0, width, height);

      drawGridFallback(width, height);

      const currentFlows = flowsRef.current || [];
      if (advanceTick) {
        tick += 0.012;
      }

      for (let fIdx = 0; fIdx < currentFlows.length; fIdx++) {
        const edge = currentFlows[fIdx];
        const pStart = map.latLngToContainerPoint([edge.sourceLat, edge.sourceLng]);
        const pEnd = map.latLngToContainerPoint([edge.targetLat, edge.targetLng]);

        const dx = pEnd.x - pStart.x;
        const dy = pEnd.y - pStart.y;
        const dist = Math.hypot(dx, dy);
        if (dist < 4) continue;

        // Bỏ qua các tuyến nằm hoàn toàn ngoài khung nhìn
        if (
          Math.max(pStart.x, pEnd.x) < -120 ||
          Math.min(pStart.x, pEnd.x) > width + 120 ||
          Math.max(pStart.y, pEnd.y) < -120 ||
          Math.min(pStart.y, pEnd.y) > height + 120
        ) {
          continue;
        }

        const color = SECTOR_COLORS[edge.sectorCode] || '#38bdf8';
        const intensity = Math.max(10, Math.min(100, edge.flowIntensity || 60));
        const isHighlighted =
          edge.sourceGeoCode === selectedRef.current ||
          edge.targetGeoCode === selectedRef.current;

        // Điểm điều khiển Bezier tạo độ cong khí động học đặc trưng của Windy
        const curveSign = (fIdx % 2 === 0 ? 1 : -1);
        const arcOffset = Math.min(90, dist * 0.22) * curveSign;
        const nx = -dy / dist;
        const ny = dx / dist;
        const ctrlX = (pStart.x + pEnd.x) * 0.5 + nx * arcOffset;
        const ctrlY = (pStart.y + pEnd.y) * 0.5 + ny * arcOffset;

        // 1. Đường dẫn nền mờ phát sáng
        ctx.save();
        ctx.beginPath();
        ctx.moveTo(pStart.x, pStart.y);
        ctx.quadraticCurveTo(ctrlX, ctrlY, pEnd.x, pEnd.y);
        ctx.strokeStyle = color;
        ctx.globalAlpha = isHighlighted ? 0.42 : 0.18 + (intensity / 100) * 0.14;
        ctx.lineWidth = isHighlighted ? 2.4 : 1.1 + (intensity / 100) * 1.2;
        ctx.stroke();

        // 2. Các hạt gió/dòng chảy chuyển động dọc đường cong Bezier
        const speedFactor = 0.35 + (intensity / 100) * 0.95;
        const particleCount = Math.max(4, Math.round((intensity / 100) * 11));

        for (let p = 0; p < particleCount; p++) {
          const baseOffset = particleOffsets[p % particleOffsets.length];
          const t = (baseOffset + tick * speedFactor + fIdx * 0.07) % 1;
          const tTail = Math.max(0, t - 0.085);

          const x = (1 - t) * (1 - t) * pStart.x + 2 * (1 - t) * t * ctrlX + t * t * pEnd.x;
          const y = (1 - t) * (1 - t) * pStart.y + 2 * (1 - t) * t * ctrlY + t * t * pEnd.y;
          const xt = (1 - tTail) * (1 - tTail) * pStart.x + 2 * (1 - tTail) * tTail * ctrlX + tTail * tTail * pEnd.x;
          const yt = (1 - tTail) * (1 - tTail) * pStart.y + 2 * (1 - tTail) * tTail * ctrlY + tTail * tTail * pEnd.y;

          const grad = ctx.createLinearGradient(xt, yt, x, y);
          grad.addColorStop(0, 'rgba(255,255,255,0)');
          grad.addColorStop(0.65, color);
          grad.addColorStop(1, '#ffffff');

          ctx.beginPath();
          ctx.moveTo(xt, yt);
          ctx.lineTo(x, y);
          ctx.strokeStyle = grad;
          ctx.globalAlpha = isHighlighted ? 0.95 : 0.72;
          ctx.lineWidth = isHighlighted ? 2.8 : 2.0;
          ctx.lineCap = 'round';
          ctx.stroke();

          ctx.beginPath();
          ctx.arc(x, y, isHighlighted ? 2.6 : 1.9, 0, Math.PI * 2);
          ctx.fillStyle = '#ffffff';
          ctx.globalAlpha = 0.9;
          ctx.fill();
        }

        // 3. Điểm phát sáng tại đích dòng chảy
        const pulse = 3.2 + Math.sin(tick * 4 + fIdx) * 1.4;
        ctx.beginPath();
        ctx.arc(pEnd.x, pEnd.y, pulse, 0, Math.PI * 2);
        ctx.fillStyle = color;
        ctx.globalAlpha = 0.25;
        ctx.fill();

        ctx.restore();
      }
    };

    const onMapTransform = () => {
      drawScene(false);
    };

    resize();
    map.on('resize viewreset', resize);
    map.on('move zoom moveend zoomend', onMapTransform);

    const renderFrame = () => {
      drawScene(true);
      animId = requestAnimationFrame(renderFrame);
    };

    animId = requestAnimationFrame(renderFrame);

    return () => {
      cancelAnimationFrame(animId);
      map.off('resize viewreset', resize);
      map.off('move zoom moveend zoomend', onMapTransform);
    };
  }, [map, activeSector]);

  return (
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
  );
}
