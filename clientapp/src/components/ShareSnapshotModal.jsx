import { useState } from 'react';
import { createBiSnapshot } from '../api';

/**
 * Modal Tạo Liên kết Chia sẻ Snapshot BI ký HMAC có thời hạn (ShareSnapshotModal).
 */
export default function ShareSnapshotModal({
  isOpen,
  onClose,
  defaultTitle = 'Báo cáo Vĩ mô MacroFlow Atlas',
  screenKey = 'workspace',
  filters = {},
  payload = {}
}) {
  const [title, setTitle] = useState(defaultTitle);
  const [expiresInHours, setExpiresInHours] = useState(48);
  const [created, setCreated] = useState(null);
  const [busy, setBusy] = useState(false);
  const [copied, setCopied] = useState(false);
  const [error, setError] = useState('');

  if (!isOpen) return null;

  const handleMint = async (e) => {
    e.preventDefault();
    setBusy(true);
    setError('');
    setCopied(false);
    try {
      const res = await createBiSnapshot({
        title: title.trim() || defaultTitle,
        screenKey,
        filtersJson: JSON.stringify(filters || {}),
        payloadJson: JSON.stringify(payload || {}),
        expiresInHours: Number(expiresInHours) || 48
      });
      setCreated(res);
    } catch (err) {
      setError(err?.message || 'Không thể tạo liên kết Snapshot.');
    } finally {
      setBusy(false);
    }
  };

  const fullShareUrl = created?.token
    ? `${window.location.origin}/?snapshot=${encodeURIComponent(created.token)}`
    : '';

  const handleCopy = async () => {
    if (!fullShareUrl) return;
    try {
      await navigator.clipboard.writeText(fullShareUrl);
      setCopied(true);
    } catch (err) {
      setError(err?.message || 'Trình duyệt không cho phép copy tự động — vui lòng sao chép thủ công.');
    }
  };

  return (
    <div
      data-testid="share-snapshot-modal"
      role="dialog"
      aria-modal="true"
      aria-label="Chia sẻ Snapshot BI Có Thời Hạn"
      style={{
        position: 'fixed',
        inset: 0,
        zIndex: 1460,
        background: 'rgba(2, 6, 23, 0.78)',
        backdropFilter: 'blur(6px)',
        display: 'grid',
        placeItems: 'center',
        padding: 12
      }}
      onClick={() => onClose?.()}
    >
      <div
        className="card-box"
        style={{
          width: 'min(520px, calc(100vw - 24px))',
          maxHeight: '90dvh',
          overflowY: 'auto',
          background: '#0b1426',
          border: '1px solid rgba(56,189,248,0.45)',
          padding: 18
        }}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="card-title" style={{ marginBottom: 12 }}>
          <span style={{ fontSize: 14, fontWeight: 800 }}>🔗 Chia sẻ Snapshot BI Bảo mật (HMAC-SHA256)</span>
          <button type="button" className="crumb-btn" onClick={() => onClose?.()}>✕</button>
        </div>

        <form onSubmit={handleMint} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
          <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
            Tiêu đề Snapshot *
            <input
              required
              className="atlas-input"
              style={{ fontSize: 14, padding: '7px 10px' }}
              value={title}
              onChange={(e) => setTitle(e.target.value)}
            />
          </label>

          <label style={{ fontSize: 12, color: '#cbd5e1', display: 'flex', flexDirection: 'column', gap: 4 }}>
            Thời hạn hiệu lực liên kết
            <select
              className="atlas-select"
              style={{ fontSize: 14, padding: '7px 8px' }}
              value={expiresInHours}
              onChange={(e) => setExpiresInHours(Number(e.target.value))}
            >
              <option value={24}>24 giờ</option>
              <option value={48}>48 giờ (Khuyến nghị)</option>
              <option value={168}>7 ngày (168 giờ)</option>
              <option value={720}>30 ngày (720 giờ)</option>
            </select>
          </label>

          {error && (
            <div style={{ fontSize: 12, color: '#fda4af', padding: '6px 10px', borderRadius: 8, background: 'rgba(244,63,94,0.12)' }}>
              {error}
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
            <button type="button" className="crumb-btn" onClick={() => onClose?.()}>Đóng</button>
            <button type="submit" data-testid="mint-snapshot-btn" className="pill-btn primary" disabled={busy}>
              {busy ? 'Đang ký HMAC...' : '🛡️ Tạo Liên kết Snapshot'}
            </button>
          </div>
        </form>

        {created && (
          <div
            data-testid="snapshot-share-result"
            style={{
              marginTop: 14,
              padding: 12,
              borderRadius: 10,
              background: 'rgba(16,185,129,0.12)',
              border: '1px solid rgba(16,185,129,0.45)'
            }}
          >
            <div style={{ fontSize: 11.5, fontWeight: 700, color: '#4ade80', marginBottom: 6 }}>
              ✓ Liên kết đã ký HMAC · Hết hạn: {new Date(created.expiresAtUtc).toLocaleString('vi-VN')}
            </div>
            <input
              readOnly
              className="atlas-input"
              style={{ width: '100%', fontSize: 12, padding: '6px 8px', marginBottom: 8 }}
              value={fullShareUrl}
              onFocus={(e) => e.target.select()}
            />
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              <button type="button" className="pill-btn primary" style={{ fontSize: 11.5 }} onClick={handleCopy}>
                {copied ? '✓ Đã sao chép' : '📋 Sao chép liên kết'}
              </button>
              <a
                href={fullShareUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="crumb-btn"
                style={{ fontSize: 11.5, textDecoration: 'none', display: 'inline-flex', alignItems: 'center' }}
              >
                Mở tab xem công khai ↗
              </a>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
