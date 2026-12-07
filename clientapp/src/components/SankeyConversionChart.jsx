import { useMemo, useState } from 'react';

function shortLabel(text, maxLen) {
  const s = String(text || '').trim();
  if (s.length <= maxLen) return s;
  return `${s.slice(0, maxLen - 1)}…`;
}

function wrapTwoLines(text, maxChars) {
  const s = String(text || '').trim();
  if (s.length <= maxChars) return [s, ''];
  const words = s.split(/\s+/);
  let line1 = '';
  let idx = 0;
  while (idx < words.length) {
    const candidate = line1 ? `${line1} ${words[idx]}` : words[idx];
    if (candidate.length > maxChars && line1) break;
    line1 = candidate;
    idx += 1;
  }
  const rest = words.slice(idx).join(' ');
  return [shortLabel(line1, maxChars), rest ? shortLabel(rest, maxChars) : ''];
}

function buildColumnNodes(items, colX, startY, totalH, gap) {
  if (!items || items.length === 0) return [];
  const totalVol = Math.max(1, items.reduce((acc, it) => acc + Math.max(2, it.weight || 1), 0));
  const availH = Math.max(80, totalH - gap * Math.max(0, items.length - 1));
  let curY = startY;

  return items.map((it) => {
    const rawH = (Math.max(2, it.weight || 1) / totalVol) * availH;
    const h = Math.max(22, rawH);
    const node = {
      ...it,
      x: colX,
      y: curY,
      h
    };
    curY += h + gap;
    return node;
  });
}

/**
 * Biểu đồ Sankey SVG tương tác 3 cột biểu diễn Tỷ lệ Chuyển đổi Cơ cấu Ngành (% & $B):
 * Cột 1: 🔵 Đã lên / 🔴 Thu hẹp  ➔  Cột 2: 🟢 Đang lên mạnh (2024–2026)  ➔  Cột 3: 🚀 Có thể lên (2027–2036).
 */
export default function SankeyConversionChart({
  links = [],
  geoName = 'Toàn cầu',
  large = false
}) {
  const [hoveredIdx, setHoveredIdx] = useState(null);

  const layout = useMemo(() => {
    const safeLinks = Array.isArray(links) ? links.slice(0, large ? 12 : 9) : [];
    const W = large ? 960 : 352;
    const H = large ? 370 : 252;
    const nodeW = large ? 205 : 94;
    const col1X = large ? 14 : 4;
    const col2X = large ? (W - nodeW) / 2 : (W - nodeW) / 2;
    const col3X = large ? W - nodeW - 14 : W - nodeW - 4;
    const padTop = large ? 28 : 22;
    const padBot = large ? 14 : 10;
    const usableH = H - padTop - padBot;

    const col1Map = new Map();
    const col2Map = new Map();
    const col3Map = new Map();

    safeLinks.forEach((lk) => {
      const vol = Math.max(1, Number(lk.volumeUsdBn || 5));
      if (lk.fromStage === 'matured' || lk.fromStage === 'declining') {
        const key = `${lk.fromStage}::${lk.fromName}`;
        const prev = col1Map.get(key) || {
          key,
          name: lk.fromName,
          stage: lk.fromStage,
          color: lk.fromStage === 'declining' ? '#f43f5e' : '#38bdf8',
          weight: 0
        };
        prev.weight += vol;
        col1Map.set(key, prev);
      }
      if (lk.toStage === 'rising') {
        const key = `rising::${lk.toName}`;
        const prev = col2Map.get(key) || {
          key,
          name: lk.toName,
          stage: 'rising',
          color: '#10b981',
          weight: 0
        };
        prev.weight += vol;
        col2Map.set(key, prev);
      }
      if (lk.fromStage === 'rising') {
        const key = `rising::${lk.fromName}`;
        const prev = col2Map.get(key) || {
          key,
          name: lk.fromName,
          stage: 'rising',
          color: '#10b981',
          weight: 0
        };
        prev.weight += vol;
        col2Map.set(key, prev);
      }
      if (lk.toStage === 'emerging') {
        const key = `emerging::${lk.toName}`;
        const prev = col3Map.get(key) || {
          key,
          name: lk.toName,
          stage: 'emerging',
          color: '#a855f7',
          weight: 0
        };
        prev.weight += vol;
        col3Map.set(key, prev);
      }
    });

    const gap = large ? 10 : 6;
    const c1 = buildColumnNodes(Array.from(col1Map.values()), col1X, padTop, usableH, gap);
    const c2 = buildColumnNodes(Array.from(col2Map.values()), col2X, padTop, usableH, gap);
    const c3 = buildColumnNodes(Array.from(col3Map.values()), col3X, padTop, usableH, gap);

    const nodeLookup = new Map();
    [...c1, ...c2, ...c3].forEach((n) => nodeLookup.set(n.key, n));

    const outOffset = new Map();
    const inOffset = new Map();
    const placedBadges = [];

    const ribbons = safeLinks
      .map((lk, idx) => {
        const fromKey =
          lk.fromStage === 'rising' ? `rising::${lk.fromName}` : `${lk.fromStage}::${lk.fromName}`;
        const toKey =
          lk.toStage === 'rising' ? `rising::${lk.toName}` : `${lk.toStage}::${lk.toName}`;

        const src = nodeLookup.get(fromKey);
        const tgt = nodeLookup.get(toKey);
        if (!src || !tgt) return null;

        const outRatio = Math.min(0.75, Math.max(0.22, Number(lk.volumeUsdBn || 5) / Math.max(1, src.weight)));
        const inRatio = Math.min(0.75, Math.max(0.22, Number(lk.volumeUsdBn || 5) / Math.max(1, tgt.weight)));
        const thick = Math.max(large ? 7 : 4.5, Math.min(large ? 22 : 12, (src.h * outRatio + tgt.h * inRatio) * 0.45));

        const oOff = outOffset.get(fromKey) || 0;
        const iOff = inOffset.get(toKey) || 0;
        const y0 = Math.min(src.y + src.h - 4, src.y + 6 + oOff + thick * 0.35);
        const y1 = Math.min(tgt.y + tgt.h - 4, tgt.y + 6 + iOff + thick * 0.35);
        outOffset.set(fromKey, oOff + thick * 0.72);
        inOffset.set(toKey, iOff + thick * 0.72);

        const x0 = src.x + nodeW;
        const x1 = tgt.x;
        const mx = (x0 + x1) * 0.5;
        const d = `M ${x0} ${y0.toFixed(1)} C ${mx.toFixed(1)} ${y0.toFixed(1)}, ${mx.toFixed(1)} ${y1.toFixed(1)}, ${x1} ${y1.toFixed(1)}`;

        // Tính vị trí nhãn không chồng lấn dọc theo đường cong Bezier
        let badgeX = mx;
        let badgeY = (y0 + y1) * 0.5;
        let showStaticBadge = false;
        if (large) {
          for (const tCand of [0.5, 0.34, 0.66]) {
            const mt = 1 - tCand;
            const bx = mt * mt * mt * x0 + 3 * mt * mt * tCand * mx + 3 * mt * tCand * tCand * mx + tCand * tCand * tCand * x1;
            const by = mt * mt * mt * y0 + 3 * mt * mt * tCand * y0 + 3 * mt * tCand * tCand * y1 + tCand * tCand * tCand * y1;
            const collides = placedBadges.some((pb) => Math.abs(pb.x - bx) < 76 && Math.abs(pb.y - by) < 20);
            if (!collides) {
              badgeX = bx;
              badgeY = by;
              showStaticBadge = true;
              placedBadges.push({ x: bx, y: by });
              break;
            }
          }
        }

        return {
          idx,
          lk,
          d,
          thick,
          midX: badgeX,
          midY: badgeY,
          showStaticBadge,
          color: lk.colorHex || tgt.color || '#38bdf8'
        };
      })
      .filter(Boolean);

    return { W, H, nodeW, col1X, col2X, col3X, c1, c2, c3, ribbons };
  }, [links, large]);

  if (!links || links.length === 0) {
    return (
      <div style={{ fontSize: 11, color: '#94a3b8', padding: 10 }}>
        Đang tổng hợp biểu đồ chuyển đổi Sankey cho {geoName}...
      </div>
    );
  }

  const hoveredRibbon = hoveredIdx !== null ? layout.ribbons.find((r) => r.idx === hoveredIdx) : null;

  return (
    <div className="sankey-wrapper" data-testid={large ? 'sankey-chart-large' : 'sankey-chart-compact'}>
      <svg
        viewBox={`0 0 ${layout.W} ${layout.H}`}
        style={{ width: '100%', height: large ? 370 : 252, display: 'block', overflow: 'visible' }}
      >
        <defs>
          <filter id="sankeyGlow" x="-20%" y="-20%" width="140%" height="140%">
            <feGaussianBlur stdDeviation="2.5" result="blur" />
            <feMerge>
              <feMergeNode in="blur" />
              <feMergeNode in="SourceGraphic" />
            </feMerge>
          </filter>
        </defs>

        {/* Tiêu đề 3 cột chu kỳ */}
        <text x={layout.col1X} y={13} fill="#93c5fd" fontSize={large ? 11.5 : 8.5} fontWeight="800">
          🔵 ĐÃ LÊN / 🔴 THU HẸP
        </text>
        <text x={layout.col2X + layout.nodeW / 2} y={13} textAnchor="middle" fill="#6ee7b7" fontSize={large ? 11.5 : 8.5} fontWeight="800">
          🟢 ĐANG LÊN (2024–26)
        </text>
        <text x={layout.col3X + layout.nodeW} y={13} textAnchor="end" fill="#d8b4fe" fontSize={large ? 11.5 : 8.5} fontWeight="800">
          🚀 CÓ THỂ LÊN (2027–36)
        </text>

        {/* Dải ruy-băng Sankey phát sáng */}
        {layout.ribbons.map((r) => {
          const isHov = hoveredIdx === r.idx;
          const dim = hoveredIdx !== null && !isHov;
          return (
            <g
              key={`rib-${r.idx}`}
              style={{ cursor: 'pointer' }}
              onMouseEnter={() => setHoveredIdx(r.idx)}
              onMouseLeave={() => setHoveredIdx(null)}
            >
              <path
                d={r.d}
                fill="none"
                stroke={r.color}
                strokeWidth={r.thick}
                strokeOpacity={dim ? 0.1 : isHov ? 0.88 : 0.4}
                filter={isHov ? 'url(#sankeyGlow)' : undefined}
                style={{ transition: 'stroke-opacity 0.16s ease' }}
              />
              <path
                d={r.d}
                fill="none"
                stroke="#f8fafc"
                strokeWidth={Math.max(1.2, r.thick * 0.22)}
                strokeOpacity={dim ? 0.05 : isHov ? 0.95 : 0.48}
                strokeDasharray="6 9"
                className="sankey-flow-dash"
              />
              {(isHov || (large && r.showStaticBadge)) && (
                <g pointerEvents="none">
                  <rect
                    x={r.midX - (large ? 36 : 26)}
                    y={r.midY - 9}
                    width={large ? 72 : 52}
                    height={17}
                    rx="8"
                    fill="rgba(6, 11, 20, 0.92)"
                    stroke={r.color}
                    strokeWidth="0.9"
                  />
                  <text
                    x={r.midX}
                    y={r.midY + 3}
                    textAnchor="middle"
                    fill="#f8fafc"
                    fontSize={large ? 9.5 : 7.8}
                    fontWeight="800"
                  >
                    {r.lk.conversionRatePct}% · ${r.lk.volumeUsdBn}B
                  </text>
                </g>
              )}
            </g>
          );
        })}

        {/* Các hộp nút của 3 cột */}
        {[...layout.c1, ...layout.c2, ...layout.c3].map((node) => {
          const maxChars = large ? 27 : 15;
          const [textLines, secondLine] = large
            ? wrapTwoLines(node.name, maxChars)
            : [shortLabel(node.name, maxChars), ''];
          return (
            <g key={node.key}>
              <rect
                x={node.x}
                y={node.y}
                width={layout.nodeW}
                height={node.h}
                rx="6"
                fill={`${node.color}22`}
                stroke={node.color}
                strokeWidth="1.2"
              />
              <rect x={node.x} y={node.y} width="4" height={node.h} rx="2" fill={node.color} />
              <text
                x={node.x + 8}
                y={node.y + (secondLine ? node.h / 2 - 2 : node.h / 2 + 3)}
                fill="#f8fafc"
                fontSize={large ? 10 : 7.8}
                fontWeight="700"
              >
                {textLines}
              </text>
              {secondLine && (
                <text
                  x={node.x + 8}
                  y={node.y + node.h / 2 + 10}
                  fill="#cbd5e1"
                  fontSize={9}
                >
                  {secondLine}
                </text>
              )}
            </g>
          );
        })}
      </svg>

      {/* Chi tiết động lực chuyển đổi khi rê chuột lên luồng */}
      <div className="sankey-driver-caption" data-testid="sankey-driver-caption">
        {hoveredRibbon ? (
          <>
            <strong style={{ color: hoveredRibbon.color }}>
              {hoveredRibbon.lk.fromName} ➔ {hoveredRibbon.lk.toName} ({hoveredRibbon.lk.conversionRatePct}% · ${hoveredRibbon.lk.volumeUsdBn}B):
            </strong>{' '}
            {hoveredRibbon.lk.driverVi}
          </>
        ) : (
          <span style={{ color: '#94a3b8' }}>
            💡 Rê chuột lên dải luồng Sankey để xem tỷ lệ chuyển đổi (%) &amp; động lực dịch chuyển vốn tại {geoName}.
          </span>
        )}
      </div>
    </div>
  );
}
