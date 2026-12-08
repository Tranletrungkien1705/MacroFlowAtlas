import { useEffect, useState } from 'react';
import { createProduct, deleteProduct, updateProduct } from '../api';
import PaginationBar from './PaginationBar';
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
 * Thanh dock bên trái (310px, mở mặc định trên desktop) hiển thị danh mục sản phẩm & chuỗi giá trị
 * với phân trang chuẩn 15/25/50 + CRUD Master Thêm/Sửa/Xóa trực tiếp xuống DB.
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
  flowCount,
  onProductsChanged
}) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [editingProd, setEditingProd] = useState(null);
  const [crudMsg, setCrudMsg] = useState('');
  const [saving, setSaving] = useState(false);

  const items = productsCatalog?.items || [];
  const totalCatalog = productsCatalog?.catalogTotalCount || items.length;
  const filteredSubs =
    activeSector === 'ALL'
      ? subIndustries
      : subIndustries.filter((s) => s.sectorCode === activeSector);

  useEffect(() => {
    setPage(1);
  }, [items.length, activeSector, productFilters.q, productFilters.verdict]);

  const totalPages = Math.max(1, Math.ceil(items.length / pageSize));
  const safePage = Math.min(page, totalPages);
  const pagedItems = items.slice((safePage - 1) * pageSize, safePage * pageSize);

  const openCreateForm = () => {
    setCrudMsg('');
    setEditingProd({
      isNew: true,
      code: `SP-${Date.now().toString().slice(-4)}`,
      nameVi: '',
      nameEn: '',
      hsCode: '',
      sectorCode: activeSector !== 'ALL' ? activeSector : sectors[0]?.code || 'SCIENCE',
      subIndustryCode: filteredSubs[0]?.code || subIndustries[0]?.code || 'SEMICONDUCTOR',
      eraTag: 'Hiện đại 2026',
      primaryRegions: 'VN,WORLD',
      exportHub: 'Việt Nam',
      importHub: 'Hoa Kỳ / EU',
      marketSizeUsdBn: 28,
      grossMarginPct: 30,
      cagr2026To2036Pct: 16,
      replacesProduct: '',
      nextGenReplacement: '',
      valueChainSummary: '',
      actionableOpportunityVi: 'Khai thác lợi thế RVC FTA & xuất khẩu trực tiếp biên cao.',
      investmentVerdict: 'TÍCH LŨY',
      evidenceUrl: 'https://www.worldbank.org/en/country/vietnam',
      summaryVi: 'Sản phẩm chiến lược mới bổ sung vào chuỗi giá trị 2026–2036.'
    });
  };

  const handleSaveProduct = async (e) => {
    e.preventDefault();
    if (!editingProd) return;
    setSaving(true);
    setCrudMsg('');
    try {
      if (editingProd.isNew) {
        await createProduct(editingProd);
        setCrudMsg(`Đã thêm SP ${editingProd.code}`);
      } else {
        await updateProduct(editingProd.code, editingProd);
        setCrudMsg(`Đã cập nhật ${editingProd.code}`);
      }
      setEditingProd(null);
      if (onProductsChanged) await onProductsChanged();
    } catch (err) {
      setCrudMsg(err.message);
    } finally {
      setSaving(false);
    }
  };

  const handleDeleteProd = async (p, evt) => {
    evt.stopPropagation();
    try {
      await deleteProduct(p.code);
      if (selectedProduct?.code === p.code) onSelectProduct(null);
      setCrudMsg(`Đã xóa ${p.code}`);
      if (onProductsChanged) await onProductsChanged();
    } catch (err) {
      setCrudMsg(err.message);
    }
  };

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
          <div style={{ display: 'flex', alignItems: 'center', gap: 5 }}>
            <button
              type="button"
              data-testid="product-add-btn"
              className="crumb-btn"
              style={{ fontSize: 10, padding: '3px 7px', color: '#4ade80', borderColor: 'rgba(74,222,128,0.45)' }}
              onClick={openCreateForm}
              title="Thêm mới Sản phẩm / Hàng hóa Master"
            >
              + Thêm SP
            </button>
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

          {crudMsg && <div style={{ fontSize: 10.5, color: '#6ee7b7', marginTop: 2 }}>{crudMsg}</div>}
        </div>

        {editingProd && (
          <form
            data-testid="product-crud-form"
            onSubmit={handleSaveProduct}
            style={{
              margin: '0 10px 8px',
              padding: 8,
              borderRadius: 9,
              background: 'rgba(15,23,42,0.95)',
              border: '1px solid rgba(56,189,248,0.45)',
              display: 'flex',
              flexDirection: 'column',
              gap: 5,
              flexShrink: 0
            }}
          >
            <div style={{ fontSize: 11, fontWeight: 700, color: '#38bdf8' }}>
              {editingProd.isNew ? 'Thêm Sản phẩm Master' : `Sửa SP: ${editingProd.code}`}
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 5 }}>
              <input
                required
                disabled={!editingProd.isNew}
                className="atlas-input"
                style={{ fontSize: 10.5, padding: 4 }}
                placeholder="Mã SP"
                value={editingProd.code}
                onChange={(e) => setEditingProd({ ...editingProd, code: e.target.value.toUpperCase() })}
              />
              <input
                className="atlas-input"
                style={{ fontSize: 10.5, padding: 4 }}
                placeholder="HS Code"
                value={editingProd.hsCode}
                onChange={(e) => setEditingProd({ ...editingProd, hsCode: e.target.value })}
              />
            </div>
            <input
              required
              className="atlas-input"
              style={{ fontSize: 10.5, padding: 4 }}
              placeholder="Tên sản phẩm (Tiếng Việt)..."
              value={editingProd.nameVi}
              onChange={(e) => setEditingProd({ ...editingProd, nameVi: e.target.value })}
            />
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr', gap: 4 }}>
              <input
                type="number"
                step="0.1"
                className="atlas-input"
                style={{ fontSize: 10, padding: 4 }}
                title="Quy mô $B"
                value={editingProd.marketSizeUsdBn}
                onChange={(e) => setEditingProd({ ...editingProd, marketSizeUsdBn: Number(e.target.value) })}
              />
              <input
                type="number"
                step="0.1"
                className="atlas-input"
                style={{ fontSize: 10, padding: 4 }}
                title="Biên LN %"
                value={editingProd.grossMarginPct}
                onChange={(e) => setEditingProd({ ...editingProd, grossMarginPct: Number(e.target.value) })}
              />
              <input
                type="number"
                step="0.1"
                className="atlas-input"
                style={{ fontSize: 10, padding: 4 }}
                title="CAGR %"
                value={editingProd.cagr2026To2036Pct}
                onChange={(e) => setEditingProd({ ...editingProd, cagr2026To2036Pct: Number(e.target.value) })}
              />
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 5 }}>
              <button type="button" className="crumb-btn" onClick={() => setEditingProd(null)}>Hủy</button>
              <button type="submit" disabled={saving} className="pill-btn primary" style={{ fontSize: 10.5, padding: '4px 9px' }}>
                {saving ? 'Đang lưu...' : 'Lưu DB'}
              </button>
            </div>
          </form>
        )}

        <div className="dock-list" data-testid="product-cards-list">
          {items.length === 0 && (
            <div style={{ fontSize: 11.5, color: '#94a3b8', padding: 12, textAlign: 'center' }}>
              Không tìm thấy sản phẩm khớp bộ lọc hiện tại.
            </div>
          )}

          {pagedItems.map((p) => {
            const secColor = SECTOR_COLORS[p.sectorCode] || '#38bdf8';
            const vStyle = getVerdictStyle(p.investmentVerdict);
            const isSelected = selectedProduct?.code === p.code;

            return (
              <div
                key={p.code}
                role="button"
                tabIndex={0}
                data-testid={`product-card-${p.code}`}
                className={`product-card ${isSelected ? 'selected' : ''}`}
                style={{ '--prod-color': secColor }}
                onClick={() => onSelectProduct(p)}
                onKeyDown={(e) => e.key === 'Enter' && onSelectProduct(p)}
              >
                <div className="product-card-top">
                  <span className="product-sector-tag">
                    <span className="sector-chip-dot" style={{ background: secColor }} />
                    <span>{p.sectorCode}</span>
                    {p.hsCode && <span className="hs-code-pill">HS {p.hsCode}</span>}
                  </span>
                  <div style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                    <span
                      className="verdict-pill"
                      style={{ background: vStyle.bg, borderColor: vStyle.border, color: vStyle.color }}
                    >
                      {p.investmentVerdict}
                    </span>
                    <button
                      type="button"
                      className="crumb-btn"
                      style={{ padding: '1px 4px', fontSize: 9.5 }}
                      title="Sửa SP"
                      onClick={(e) => {
                        e.stopPropagation();
                        setEditingProd({ ...p, isNew: false });
                      }}
                    >
                      ✎
                    </button>
                    <button
                      type="button"
                      className="crumb-btn"
                      style={{ padding: '1px 4px', fontSize: 9.5, color: '#fda4af' }}
                      title="Xóa SP"
                      onClick={(e) => handleDeleteProd(p, e)}
                    >
                      ✕
                    </button>
                  </div>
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
              </div>
            );
          })}
        </div>

        <div style={{ padding: '0 8px 6px', flexShrink: 0 }}>
          <PaginationBar
            compact
            page={safePage}
            pageSize={pageSize}
            totalCount={items.length}
            onPageChange={setPage}
            onPageSizeChange={setPageSize}
            unit="SP"
          />
        </div>
      </aside>
    </>
  );
}
