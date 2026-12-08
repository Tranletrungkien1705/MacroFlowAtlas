/**
 * Thanh phân trang chuẩn 15 / 25 / 50 bản ghi cho MacroFlow Atlas (Dark Glass).
 */
export default function PaginationBar({
  page = 1,
  pageSize = 15,
  totalCount = 0,
  onPageChange,
  onPageSizeChange,
  unit = 'bản ghi',
  compact = false
}) {
  const safeSize = [15, 25, 50].includes(Number(pageSize)) ? Number(pageSize) : 15;
  const totalPages = Math.max(1, Math.ceil(totalCount / safeSize));
  const safePage = Math.min(Math.max(1, page), totalPages);

  return (
    <div
      data-testid="atlas-pagination-bar"
      style={{
        display: 'flex',
        flexWrap: 'wrap',
        alignItems: 'center',
        justifyContent: 'space-between',
        gap: 6,
        padding: compact ? '6px 8px' : '8px 10px',
        marginTop: 6,
        borderRadius: 8,
        background: 'rgba(6, 11, 20, 0.72)',
        border: '1px solid rgba(148, 163, 184, 0.2)',
        fontSize: compact ? 10.5 : 11,
        color: '#cbd5e1'
      }}
    >
      <span>
        Trang <strong style={{ color: '#38bdf8' }}>{safePage}</strong> / {totalPages} · Tổng{' '}
        <strong style={{ color: '#f8fafc' }}>{totalCount}</strong> {unit}
      </span>

      <div style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
        <select
          data-testid="atlas-page-size-select"
          className="atlas-select"
          style={{ width: 72, padding: '2px 5px', fontSize: 10.5 }}
          value={safeSize}
          onChange={(e) => {
            const next = Number(e.target.value);
            if (onPageSizeChange) onPageSizeChange(next);
            if (onPageChange) onPageChange(1);
          }}
        >
          <option value={15}>15 / tr</option>
          <option value={25}>25 / tr</option>
          <option value={50}>50 / tr</option>
        </select>

        <button
          type="button"
          className="crumb-btn"
          style={{ padding: '2px 7px', opacity: safePage <= 1 ? 0.4 : 1 }}
          disabled={safePage <= 1}
          onClick={() => onPageChange && onPageChange(safePage - 1)}
        >
          ‹ Trước
        </button>
        <button
          type="button"
          className="crumb-btn"
          style={{ padding: '2px 7px', opacity: safePage >= totalPages ? 0.4 : 1 }}
          disabled={safePage >= totalPages}
          onClick={() => onPageChange && onPageChange(safePage + 1)}
        >
          Sau ›
        </button>
      </div>
    </div>
  );
}
