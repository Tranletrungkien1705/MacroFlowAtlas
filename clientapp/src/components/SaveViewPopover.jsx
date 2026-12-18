import { useEffect, useState } from 'react';
import { createBiView, deleteBiView, fetchBiViews, pinBiView } from '../api';

/**
 * Popover Lưu & Chọn nhanh Chế độ xem BI (SaveViewPopover) nối trực tiếp /api/v1/views.
 */
export default function SaveViewPopover({
  appCode = 'macroflowatlas',
  screenKey = 'workspace',
  currentState = {},
  onApplyView
}) {
  const [open, setOpen] = useState(false);
  const [views, setViews] = useState([]);
  const [name, setName] = useState('');
  const [isPinned, setIsPinned] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const loadViews = async () => {
    try {
      const res = await fetchBiViews({ appCode, screenKey });
      setViews(res?.items || []);
    } catch (err) {
      setError(err?.message || 'Không thể tải danh sách chế độ xem.');
    }
  };

  useEffect(() => {
    if (open) {
      loadViews();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, screenKey]);

  const handleSave = async (e) => {
    e.preventDefault();
    if (!name.trim()) {
      setError('Vui lòng nhập tên chế độ xem.');
      return;
    }
    setBusy(true);
    setError('');
    try {
      await createBiView({
        appCode,
        screenKey,
        name: name.trim(),
        filtersJson: JSON.stringify(currentState || {}),
        isPinned
      });
      setName('');
      await loadViews();
    } catch (err) {
      setError(err?.message || 'Cần đăng nhập để lưu chế độ xem lên máy chủ.');
    } finally {
      setBusy(false);
    }
  };

  const handleApply = (v) => {
    let parsed = {};
    try {
      parsed = typeof v.filtersJson === 'string' ? JSON.parse(v.filtersJson) : (v.filters || {});
    } catch (err) {
      console.warn('[SaveViewPopover] Lỗi đọc bộ lọc JSON:', err?.message || err);
    }
    onApplyView?.(parsed, v);
    setOpen(false);
  };

  return (
    <div style={{ position: 'relative', display: 'inline-block' }}>
      <button
        type="button"
        data-testid="save-view-popover-btn"
        className="pill-btn"
        style={{ fontSize: 11.5, padding: '5px 10px' }}
        onClick={() => setOpen((o) => !o)}
      >
        💾 Chế độ xem ({views.length})
      </button>

      {open && (
        <div
          data-testid="save-view-popover"
          className="card-box"
          style={{
            position: 'absolute',
            right: 0,
            top: 'calc(100% + 6px)',
            zIndex: 1380,
            width: 'min(340px, calc(100vw - 24px))',
            background: '#0b1426',
            border: '1px solid rgba(56,189,248,0.45)',
            boxShadow: '0 16px 40px rgba(0,0,0,0.6)',
            padding: 12
          }}
        >
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
            <strong style={{ fontSize: 12.5, color: '#f8fafc' }}>Chế độ xem đã lưu (/api/v1/views)</strong>
            <button type="button" className="crumb-btn" onClick={() => setOpen(false)}>✕</button>
          </div>

          <form onSubmit={handleSave} style={{ display: 'flex', flexDirection: 'column', gap: 6, marginBottom: 10 }}>
            <input
              className="atlas-input"
              style={{ fontSize: 13, padding: '6px 8px' }}
              placeholder="Đặt tên chế độ xem hiện tại..."
              value={name}
              onChange={(e) => setName(e.target.value)}
            />
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
              <label style={{ display: 'flex', alignItems: 'center', gap: 5, fontSize: 11, color: '#cbd5e1' }}>
                <input type="checkbox" checked={isPinned} onChange={(e) => setIsPinned(e.target.checked)} />
                Ghim lên đầu
              </label>
              <button type="submit" className="pill-btn primary" style={{ fontSize: 11, padding: '4px 10px' }} disabled={busy}>
                {busy ? 'Đang lưu...' : '+ Lưu chế độ xem'}
              </button>
            </div>
          </form>

          {error && <div style={{ fontSize: 11, color: '#fda4af', marginBottom: 6 }}>{error}</div>}

          <div style={{ display: 'flex', flexDirection: 'column', gap: 5, maxHeight: 220, overflowY: 'auto' }}>
            {views.length === 0 ? (
              <div style={{ fontSize: 11.5, color: '#94a3b8' }}>Chưa có chế độ xem đã lưu cho màn hình này.</div>
            ) : (
              views.map((v) => (
                <div
                  key={v.id}
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'space-between',
                    gap: 6,
                    padding: '6px 8px',
                    borderRadius: 8,
                    background: 'rgba(15,23,42,0.78)',
                    border: '1px solid rgba(148,163,184,0.2)'
                  }}
                >
                  <button
                    type="button"
                    style={{
                      flex: 1,
                      textAlign: 'left',
                      background: 'none',
                      border: 'none',
                      color: '#e2e8f0',
                      fontSize: 12,
                      fontWeight: 600,
                      cursor: 'pointer',
                      padding: 0
                    }}
                    onClick={() => handleApply(v)}
                  >
                    {v.isPinned ? '📌 ' : ''}{v.name}
                  </button>
                  <button
                    type="button"
                    className="crumb-btn"
                    style={{ fontSize: 10 }}
                    title={v.isPinned ? 'Bỏ ghim' : 'Ghim'}
                    onClick={async () => {
                      try {
                        await pinBiView(v.id, !v.isPinned);
                        await loadViews();
                      } catch (err) {
                        setError(err?.message || 'Không thể ghim chế độ xem.');
                      }
                    }}
                  >
                    {v.isPinned ? 'Bỏ ghim' : 'Ghim'}
                  </button>
                  <button
                    type="button"
                    className="crumb-btn"
                    style={{ fontSize: 10, color: '#fda4af' }}
                    onClick={async () => {
                      try {
                        await deleteBiView(v.id);
                        await loadViews();
                      } catch (err) {
                        setError(err?.message || 'Không thể xóa chế độ xem.');
                      }
                    }}
                  >
                    Xóa
                  </button>
                </div>
              ))
            )}
          </div>
        </div>
      )}
    </div>
  );
}
