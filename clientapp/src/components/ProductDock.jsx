import { SECTOR_COLORS } from './WindyFlowCanvas';

const VERDICT_OPTIONS = [
  { value: 'ALL', label: 'Tất cả' },
  { value: 'ĐẦU TƯ MẠNH', label: 'Đầu tư mạnh' },
  { value: 'TÍCH LŨY', label: 'Tích lũy' },
  { value: 'THEO DÕI TOÀN CẦU', label: 'Theo dõi TG' },
  { value: 'SUY GIẢM', label: 'Suy giảm' }
];

export function getVerdictStyle(verdict) {
  switch (verdict) {
    case 'ĐẦU TƯ MẠNH':
      return { bg: 'rgba(34, 197, 94, 0.16)', border: 'rgba(34, 197, 94, 0.48)', color: '#4ade80' };
    case 'TÍCH LŨY':
      return { bg: 'rgba(56, 189, 248, 0.16)', border: 'rgba(56, 189, 248, 0.45)', color: '#38bdf8' };
    case 'THEO DÕI TOÀN CẦU':
      return { bg: 'rgba(245, 158, 11, 0.16)', border: 'rgba(245, 158, 11, 0.48)', color: '#fbbf24' };
    case 'SUY GIẢM':
      return { bg: 'rgba(244, 63, 94, 0.16)', border: 'rgba(244, 63, 94, 0.48)', color: '#fda4af' };
    default:
      return { bg: 'rgba(148, 163, 184, 0.14)', border: 'rgba(148, 163, 184, 0.35)', color: '#cbd5e1' };
  }
}

/**
 * Thanh dock bên trái (310px, mở mặc định trên desktop) hiển thị danh mục 64+ sản phẩm & chuỗi giá trị
 * kết hợp bộ lọc Ngành / Phân ngành / Khuyến nghị đầu tư theo phong cách Bloomberg/OEC.
 */
export default function ProductDock({
  isOpen,
  onToggleOpen,
  productsCatalog,
  selectedProduct,
  onSelectProduct,
  productFilters,
  onProductFiltersChange,
  sectors,
  subIndustries,
  activeSector,
  activeSubIndustry,
  onSelectSector,
  onSelectSubIndustry,
  flowCount
}) {
  const items = productsCatalog?.items || [];
  const totalCatalog = productsCatalog?.catalogTotalCount || items.length;
  const filteredSubs =
    activeSector === 'ALL'
      ? subIndustries
      : subIndustries.filter((s) => s.sectorCode === activeSector);

  return (
    <>
      {!isOpen && (
        <button
          type="button"
          data-testid="product-dock-open-btn"
          className="pill-btn primary dock-toggle-left"
          onClick={onToggleOpen}
        >
          📦 Sản phẩm & Ngành ({totalCatalog})
        </button>
      )}

      <aside
        className={`product-dock glass-panel ${isOpen ? '' : 'collapsed'}`}
        data-testid="product-dock"
      >
        <div className="dock-header">
          <div>
            <div className="dock-title">
              <span>Sản phẩm &amp; Chuỗi giá trị</span>
              <span className="dock-count-pill" data-testid="product-count-badge">
                {items.length}/{totalCatalog}
              </span>
            </div>
            <div className="dock-sub">
              Quy mô lọc: <strong>${(productsCatalog?.totalMarketSizeUsdBn ?? 0).toLocaleString('en-US')}B</strong> · {flowCount} luồng
            </div>
          </div>
          <button
            type="button"
            data-testid="product-dock-close-btn"
            className="icon-close-btn"
            title="Thu gọn bảng Sản phẩm"
            onClick={onToggleOpen}
          >
            ◀
          </button>
        </div>

        <div className="dock-controls">
          <input
            type="search"
            data-testid="product-search-input"
            className="atlas-input"
            style={{ padding: '6px 10px', fontSize: 11.5 }}
            placeholder="Tìm SP (GPU, EV, ST25, HS 8542, RWA...)"
            value={productFilters.q}
            onChange={(e) => onProductFiltersChange({ ...productFilters, q: e.target.value })}
          />

          {/* Quick Sector Filter Pills */}
          <div className="sector-chips-wrap" data-testid="sector-rail">
            <button
              type="button"
              data-testid="sector-btn-ALL"
              className={`sector-chip ${activeSector === 'ALL' ? 'active' : ''}`}
              style={{ '--chip-color': '#38bdf8' }}
              onClick={() => {
                onSelectSector('ALL');
                onSelectSubIndustry('ALL');
              }}
            >
              <span
                className="sector-chip-dot"
                style={{ background: 'linear-gradient(135deg, #38bdf8, #a855f7, #f59e0b)' }}
              />
              <span>Tất cả</span>
            </button>
            {sectors.map((sec) => (
              <button
                key={sec.code}
                type="button"
                data-testid={`sector-btn-${sec.code}`}
                className={`sector-chip ${activeSector === sec.code ? 'active' : ''}`}
                style={{ '--chip-color': sec.colorHex }}
                title={sec.name}
                onClick={() => {
                  onSelectSector(sec.code);
                  onSelectSubIndustry('ALL');
                }}
              >
                <span
                  className="sector-chip-dot"
                  style={{ background: sec.colorHex, boxShadow: `0 0 6px ${sec.colorHex}` }}
                />
                <span>{sec.name.split('&')[0].trim()}</span>
              </button>
            ))}
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 5 }}>
            <select
              data-testid="subindustry-select"
              className="atlas-select"
              style={{ fontSize: 10.5, padding: '4px 6px' }}
              value={activeSubIndustry}
              onChange={(e) => onSelectSubIndustry(e.target.value)}
            >
              <option value="ALL">Phân ngành ({filteredSubs.length})</option>
              {filteredSubs.map((sub) => (
                <option key={sub.code} value={sub.code}>
                  {sub.name}
                </option>
              ))}
            </select>

            <select
              data-testid="product-verdict-select"
              className="atlas-select"
              style={{ fontSize: 10.5, padding: '4px 6px' }}
              value={productFilters.verdict}
              onChange={(e) => onProductFiltersChange({ ...productFilters, verdict: e.target.value })}
            >
              {VERDICT_OPTIONS.map((v) => (
                <option key={v.value} value={v.value}>
                  {v.label}
                </option>
              ))}
            </select>
          </div>

          {selectedProduct && (
            <div className="selected-prod-banner">
              <span>Đang lọc hành lang: <strong>{selectedProduct.nameVi}</strong></span>
              <button
                type="button"
                className="clear-mini-btn"
                onClick={() => onSelectProduct(null)}
              >
                Bỏ chọn ✕
              </button>
            </div>
          )}
        </div>

        <div className="dock-list" data-testid="product-cards-list">
          {items.length === 0 && (
            <div style={{ fontSize: 11.5, color: '#94a3b8', padding: 12, textAlign: 'center' }}>
              Không tìm thấy sản phẩm khớp bộ lọc hiện tại.
            </div>
          )}

          {items.map((p) => {
            const secColor = SECTOR_COLORS[p.sectorCode] || '#38bdf8';
            const vStyle = getVerdictStyle(p.investmentVerdict);
            const isSelected = selectedProduct?.code === p.code;

            return (
              <button
                key={p.code}
                type="button"
                data-testid={`product-card-${p.code}`}
                className={`product-card ${isSelected ? 'selected' : ''}`}
                style={{ '--prod-color': secColor }}
                onClick={() => onSelectProduct(p)}
              >
                <div className="product-card-top">
                  <span className="product-sector-tag">
                    <span className="sector-chip-dot" style={{ background: secColor }} />
                    <span>{p.sectorCode}</span>
                    {p.hsCode && <span className="hs-code-pill">HS {p.hsCode}</span>}
                  </span>
                  <span
                    className="verdict-pill"
                    style={{ background: vStyle.bg, borderColor: vStyle.border, color: vStyle.color }}
                  >
                    {p.investmentVerdict}
                  </span>
                </div>

                <div className="product-card-name">{p.nameVi}</div>

                <div className="product-kpi-row">
                  <span>
                    Quy mô <strong>${p.marketSizeUsdBn}B</strong>
                  </span>
                  <span>
                    Biên LN <strong style={{ color: '#38bdf8' }}>{p.grossMarginPct}%</strong>
                  </span>
                  <span>
                    CAGR{' '}
                    <strong style={{ color: p.cagr2026To2036Pct >= 0 ? '#4ade80' : '#fda4af' }}>
                      {p.cagr2026To2036Pct >= 0 ? '+' : ''}
                      {p.cagr2026To2036Pct}%
                    </strong>
                  </span>
                </div>

                <div className="product-evolution">
                  <span style={{ color: '#94a3b8' }}>Thay thế:</span> {p.replacesProduct}
                  <br />
                  <span style={{ color: '#c084fc' }}>Tương lai:</span> {p.nextGenReplacement}
                </div>
              </button>
            );
          })}
        </div>
      </aside>
    </>
  );
}
