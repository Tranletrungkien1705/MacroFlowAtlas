/**
 * Thanh Breadcrumb Bộ lọc Chéo đa chiều (CrossFilterBreadcrumb).
 */
export default function CrossFilterBreadcrumb({
  crossFilters = [],
  onRemoveFilter,
  onClearAll,
  onDrillFilter
}) {
  if (!Array.isArray(crossFilters) || crossFilters.length === 0) return null;

  return (
    <div
      data-testid="cross-filter-breadcrumb"
      style={{
        display: 'flex',
        alignItems: 'center',
        flexWrap: 'wrap',
        gap: 6,
        padding: '7px 10px',
        borderRadius: 10,
        background: 'rgba(15, 23, 42, 0.85)',
        border: '1px solid rgba(56, 189, 248, 0.32)'
      }}
    >
      <span style={{ fontSize: 11, fontWeight: 700, color: '#38bdf8' }}>
        🔎 Lọc chéo ({crossFilters.length}):
      </span>
      {crossFilters.map((cf, idx) => (
        <span
          key={`${cf.dimension}:${cf.value}:${idx}`}
          style={{
            display: 'inline-flex',
            alignItems: 'center',
            gap: 5,
            padding: '3px 8px',
            borderRadius: 999,
            background: 'rgba(56,189,248,0.16)',
            border: '1px solid rgba(56,189,248,0.4)',
            color: '#e0f2fe',
            fontSize: 11,
            fontWeight: 600
          }}
        >
          <button
            type="button"
            style={{
              background: 'none',
              border: 'none',
              color: 'inherit',
              padding: 0,
              cursor: 'pointer',
              fontSize: 'inherit',
              fontWeight: 600
            }}
            onClick={() => onDrillFilter?.(cf)}
            title="Phân rã chi tiết chiều dữ liệu này"
          >
            {cf.label || `${cf.dimension}: ${cf.value}`}
          </button>
          <button
            type="button"
            aria-label={`Bỏ lọc ${cf.label || cf.value}`}
            style={{
              background: 'none',
              border: 'none',
              color: '#93c5fd',
              padding: 0,
              cursor: 'pointer',
              fontSize: 11,
              fontWeight: 800
            }}
            onClick={() => onRemoveFilter?.(cf)}
          >
            ✕
          </button>
        </span>
      ))}
      {crossFilters.length > 0 && (
        <button
          type="button"
          className="crumb-btn"
          style={{ fontSize: 10.5, marginLeft: 'auto' }}
          onClick={() => onClearAll?.()}
        >
          Xóa lọc chéo
        </button>
      )}
    </div>
  );
}
