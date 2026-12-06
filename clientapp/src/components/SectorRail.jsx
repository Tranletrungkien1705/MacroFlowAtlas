/**
 * Thanh chọn ngành nổi bên phải gồm 2 tầng theo phong cách Windy.com:
 * Tầng 1: Nhóm ngành (Tất cả luồng + 8 nhóm ngành).
 * Tầng 2: Phân ngành cụ thể (Sub-Industry Selector) để lọc chi tiết bản đồ và phân tích.
 *
 * @param {{
 *   sectors: Array<object>,
 *   subIndustries: Array<object>,
 *   activeSector: string,
 *   activeSubIndustry: string,
 *   onSelectSector: (code: string) => void,
 *   onSelectSubIndustry: (code: string) => void,
 *   flowCount: number
 * }} props
 */
export default function SectorRail({
  sectors,
  subIndustries,
  activeSector,
  activeSubIndustry,
  onSelectSector,
  onSelectSubIndustry,
  flowCount
}) {
  const filteredSubs =
    activeSector === 'ALL'
      ? subIndustries
      : subIndustries.filter((s) => s.sectorCode === activeSector);

  return (
    <aside className="sector-rail glass-panel" data-testid="sector-rail">
      <div className="card-title" style={{ marginBottom: 4, padding: '2px 4px' }}>
        <span>Lớp Luồng Ngành</span>
        <span style={{ color: '#38bdf8', fontSize: 11 }}>{flowCount} tuyến</span>
      </div>

      <button
        type="button"
        data-testid="sector-btn-ALL"
        className={`sector-item ${activeSector === 'ALL' ? 'active' : ''}`}
        style={{ '--item-color': '#38bdf8' }}
        onClick={() => {
          onSelectSector('ALL');
          onSelectSubIndustry('ALL');
        }}
      >
        <span
          className="sector-dot"
          style={{ background: 'linear-gradient(135deg, #38bdf8, #a855f7, #f59e0b)' }}
        />
        <span>Tất cả luồng</span>
      </button>

      {sectors.map((sec) => (
        <button
          key={sec.code}
          type="button"
          data-testid={`sector-btn-${sec.code}`}
          className={`sector-item ${activeSector === sec.code ? 'active' : ''}`}
          style={{ '--item-color': sec.colorHex }}
          onClick={() => {
            onSelectSector(sec.code);
            onSelectSubIndustry('ALL');
          }}
        >
          <span
            className="sector-dot"
            style={{ background: sec.colorHex, boxShadow: `0 0 8px ${sec.colorHex}` }}
          />
          <span>{sec.name}</span>
        </button>
      ))}

      <div style={{ borderTop: '1px solid rgba(148,163,184,0.16)', marginTop: 4, paddingTop: 6 }}>
        <div style={{ fontSize: 10.5, color: '#94a3b8', marginBottom: 4, fontWeight: 600 }}>
          Phân ngành cụ thể ({filteredSubs.length}):
        </div>
        <select
          data-testid="subindustry-select"
          className="atlas-select"
          style={{ fontSize: 11, padding: '5px 6px' }}
          value={activeSubIndustry}
          onChange={(e) => onSelectSubIndustry(e.target.value)}
        >
          <option value="ALL">— Tất cả phân ngành —</option>
          {filteredSubs.map((sub) => (
            <option key={sub.code} value={sub.code}>
              {sub.name}
            </option>
          ))}
        </select>
      </div>
    </aside>
  );
}
