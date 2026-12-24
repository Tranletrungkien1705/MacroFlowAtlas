import { useEffect, useMemo, useState } from 'react';
import { fetchFlowOverview, fetchMacroEvents, fetchWatchlistPulseDigest } from '../api';
import { VinaScene } from '../scene/VinaScene.jsx';
import './overview.css';

const SOURCES = {
  flow: () => fetchFlowOverview(),
  watch: () => fetchWatchlistPulseDigest(),
  events: () => fetchMacroEvents()
};
const nf = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 });
const pct = (v) => `${v > 0 ? '+' : ''}${nf.format(v)}%`;
const MIN_VOLUME = 20; // tỷ USD: tuyến nhỏ hơn dễ nhảy phần trăm mà không nói lên điều gì

// Mỗi khối tự tải và tự báo lỗi, một nguồn hỏng không làm trắng cả trang.
function Block({ of, state, retry, height = 90, children }) {
  if (state.failed[of]) return <p className="of-failed" role="alert">Không tải được phần này. <button type="button" onClick={() => retry(of)}>Thử lại</button></p>;
  if (!state.data[of]) return <div className="of-skel" style={{ height }} role="status" aria-label="Đang tải" />;
  return children();
}

/** Điểm giữa của tuyến theo đường ngắn nhất quanh trái đất, dùng để các phao không chồng nhau. */
const middle = ({ from, to }) => {
  let a = from[0] < -30 ? from[0] + 360 : from[0]; let b = to[0] < -30 ? to[0] + 360 : to[0];
  if (Math.abs(a - b) > 180) { if (a < b) a += 360; else b += 360; }
  return [(a + b) / 2, (from[1] + to[1]) / 2];
};

/** Tuyến tăng mạnh nhất và các tuyến lớn cách xa nhau trên bản đồ. */
function chooseLanes(corridors) {
  const big = corridors.filter((c) => c.volume >= MIN_VOLUME);
  const fastest = [...big].sort((x, y) => Math.abs(y.growth) - Math.abs(x.growth))[0];
  if (!fastest) return { fastest: null, lanes: [], rest: [] };
  const lanes = [];
  for (const c of [fastest, ...big]) {
    if (lanes.length === 8) break;
    const m = middle(c);
    if (m[0] < 35 || m[0] > 322) continue; // phao nằm sát chân trời hoặc ngoài khung, không bấm được: để ở danh sách bên dưới
    if (lanes.every((l) => Math.hypot((l.mid[0] - m[0]) / 13.4, (l.mid[1] - m[1]) / 8.6) > 2.5)) lanes.push({ ...c, mid: m });
  }
  const used = new Set(lanes.map((l) => `${l.source}-${l.target}`));
  return { fastest, lanes, rest: corridors.filter((c) => !used.has(`${c.source}-${c.target}`)).slice(0, 26) };
}

export default function OverviewPage({ onOpenMap, onOpenWorkspace, onOpenCountry }) {
  const [state, setState] = useState({ data: {}, failed: {} });
  const load = (key) => SOURCES[key]()
    .then((r) => setState((s) => ({ data: { ...s.data, [key]: r }, failed: { ...s.failed, [key]: false } })))
    .catch(() => setState((s) => ({ ...s, failed: { ...s.failed, [key]: true } })));
  useEffect(() => { Object.keys(SOURCES).forEach(load); }, []);

  const { flow, watch, events } = state.data;
  const { fastest, lanes, rest } = useMemo(() => chooseLanes(flow?.corridors || []), [flow]);
  const scene = useMemo(() => ({ lanes: lanes.map((l) => ({ from: l.from, to: l.to, value: l.volume, growth: l.growth, bow: 0.55, name: `${l.sourceName} đến ${l.targetName}`, note: `${nf.format(l.volume)} tỷ USD, ${pct(l.growth)}` })), rest: rest.map((l) => ({ from: l.from, to: l.to, value: l.volume })) }), [lanes, rest]);
  const top = Math.max(1, ...(flow?.years || []).map((y) => y.volume));
  const lead = Math.max(1, ...(flow?.sectors || []).map((s) => s.volume));
  const todos = watch ? [
    { n: watch.criticalUnacknowledged, text: 'cảnh báo nghiêm trọng chưa ai nhận', late: true },
    { n: watch.unacknowledgedAlerts - watch.criticalUnacknowledged, text: 'cảnh báo khác chưa ai nhận' },
    { n: watch.totalRules - watch.enabledRules, text: 'quy tắc theo dõi đang tắt' }
  ].filter((t) => t.n > 0) : [];
  const nowYear = new Date().getFullYear();
  const marks = (events?.items || events || []).filter((e) => e.year >= nowYear - 2).sort((a, b) => a.year - b.year).slice(0, 7);

  return (
    <div className="of" data-dash="nen-ban-do">
      <section className="of-sea">
        <VinaScene
          className="of-scene"
          label="Đại dương ban đêm, mỗi dòng sáng là một tuyến dòng tiền giữa hai nền kinh tế"
          load={() => import('../scene/oceanflow.js')}
          data={scene}
          items={lanes.map((l) => ({ label: `${l.sourceName} đến ${l.targetName}`, note: `${nf.format(l.volume)} tỷ USD, ${pct(l.growth)}` }))}
          onPick={(i) => lanes[i] && onOpenCountry(lanes[i].target)}
        />
        <header className="of-hero">
          <Block of="flow" state={state} retry={load} height={150}>
            {() => fastest ? (
              <h1><b>{pct(fastest.growth)}</b><span>Biến động mạnh nhất năm {flow.year}<small>{fastest.sourceName} đến {fastest.targetName}, {nf.format(fastest.volume)} tỷ USD</small></span></h1>
            ) : <h1><span>Chưa có tuyến dòng tiền nào đủ lớn trong năm {flow.year}</span></h1>}
          </Block>
        </header>
        <aside className="of-todo">
          <h2>Cần xem</h2>
          <Block of="watch" state={state} retry={load} height={70}>
            {() => todos.length === 0 ? <p>Không có cảnh báo nào đang mở.</p> : (
              <ul>{todos.map((t) => <li key={t.text}><button type="button" className={t.late ? 'late' : ''} onClick={() => onOpenWorkspace('watchlist')}><b>{nf.format(t.n)}</b> {t.text}</button></li>)}</ul>
            )}
          </Block>
          <button type="button" className="of-open" onClick={onOpenMap}>Mở bản đồ dòng chảy</button>
        </aside>
      </section>

      <section className="of-below">
        <div>
          <h2>Tổng giá trị các tuyến, tỷ USD</h2>
          <Block of="flow" state={state} retry={load} height={220}>
            {() => flow.years.length === 0 ? <p>Chưa có số liệu theo năm.</p> : (
              <ol className="of-years">{flow.years.map((y) => <li key={y.year} className={y.forecast ? 'next' : ''} style={{ '--h': y.volume / top }}><b>{nf.format(y.volume)}</b><i /><span>{y.year}{y.forecast && <small>dự báo</small>}</span></li>)}</ol>
            )}
          </Block>
        </div>
        <div>
          <h2>Nhóm ngành kéo dòng tiền</h2>
          <Block of="flow" state={state} retry={load} height={220}>
            {() => flow.sectors.length === 0 ? <p>Chưa có số liệu theo ngành.</p> : (
              <ul className="of-sectors">{flow.sectors.slice(0, 7).map((s) => <li key={s.code} style={{ '--w': s.volume / lead }}><span>{s.name}</span><b>{nf.format(s.volume)}</b><i /></li>)}</ul>
            )}
          </Block>
        </div>
        <div>
          <h2>Tuyến lớn nhất</h2>
          <Block of="flow" state={state} retry={load} height={300}>
            {() => flow.corridors.length === 0 ? <p>Chưa có tuyến nào.</p> : (
              <ul className="of-lanes">{flow.corridors.slice(0, 7).map((c) => <li key={`${c.source}-${c.target}`}><button type="button" onClick={() => onOpenCountry(c.target)}><strong>{c.sourceName} đến {c.targetName}</strong><span>{c.sector}</span><b>{nf.format(c.volume)}</b><em className={c.growth < 0 ? 'down' : ''}>{pct(c.growth)}</em></button></li>)}</ul>
            )}
          </Block>
          <button type="button" className="of-link" onClick={() => onOpenWorkspace('corridors')}>Xem tất cả tuyến</button>
        </div>
        <div>
          <h2>Mốc gần đây và sắp tới</h2>
          <Block of="events" state={state} retry={load} height={300}>
            {() => marks.length === 0 ? <p>Chưa có mốc nào.</p> : (
              <ol className="of-marks">{marks.map((e) => <li key={e.id || `${e.year}${e.title}`} className={e.year > nowYear ? 'next' : ''}><time>{e.year}</time><span>{e.title.replace(/^Dự báo( \d+)?: /, '')}</span></li>)}</ol>
            )}
          </Block>
        </div>
      </section>
    </div>
  );
}
