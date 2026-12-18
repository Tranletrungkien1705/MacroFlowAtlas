import { useEffect } from 'react';

/**
 * Ngăn kéo hiển thị các bản tin tổng hợp định kỳ & bản tin kiểm thử (ScheduledDigestDrawer).
 */
export default function ScheduledDigestDrawer({
  isOpen,
  onClose,
  digests = [],
  liveDigest = null,
  highlightedDigest = null,
  loading = false,
  onRefresh
}) {
  useEffect(() => {
    if (!isOpen) return undefined;
    const onKey = (e) => {
      if (e.key === 'Escape') onClose?.();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [isOpen, onClose]);

  if (!isOpen) return null;

  return (
    <div
      data-testid="scheduled-digest-drawer"
      style={{
        position: 'fixed',
        inset: 0,
        zIndex: 1440,
        background: 'rgba(2, 6, 23, 0.65)',
        display: 'flex',
        justifyContent: 'flex-end'
      }}
      onClick={() => onClose?.()}
    >
      <aside
        role="dialog"
        aria-modal="true"
        aria-label="Ngăn kéo Bản tin Tổng hợp Định kỳ"
        style={{
          width: 'min(480px, 100vw)',
          height: '100dvh',
          background: '#091121',
          borderLeft: '1px solid rgba(56,189,248,0.35)',
          padding: 16,
          overflowY: 'auto',
          display: 'flex',
          flexDirection: 'column',
          gap: 12
        }}
        onClick={(e) => e.stopPropagation()}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
          <div>
            <div style={{ fontSize: 15, fontWeight: 800, color: '#f8fafc' }}>📬 Bản tin BI Pulse (Scheduled Digest)</div>
            <div style={{ fontSize: 11.5, color: '#94a3b8' }}>
              Lịch sử phát bản tin tự động &amp; kiểm thử đa kênh
            </div>
          </div>
          <div style={{ display: 'flex', gap: 6 }}>
            {onRefresh && (
              <button type="button" className="crumb-btn" disabled={loading} onClick={onRefresh}>
                {loading ? '...' : '⟳'}
              </button>
            )}
            <button type="button" className="crumb-btn" onClick={() => onClose?.()}>✕</button>
          </div>
        </div>

        {liveDigest && (
          <div className="card-box" style={{ borderColor: 'rgba(56,189,248,0.45)', background: 'rgba(15,23,42,0.88)' }}>
            <div style={{ fontSize: 11, fontWeight: 700, color: '#38bdf8', marginBottom: 4 }}>
              TRẠNG THÁI PULSE TRỰC TIẾP
            </div>
            <div style={{ fontSize: 13, fontWeight: 700, color: '#f8fafc', marginBottom: 8 }}>
              {liveDigest.digestHeadline}
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, minmax(0, 1fr))', gap: 6 }}>
              {(liveDigest.telemetry || []).slice(0, 4).map((m) => (
                <div key={m.code} className="mini-stat-box" style={{ padding: '6px 8px' }}>
                  <div style={{ fontSize: 10, color: '#94a3b8' }}>{m.code}</div>
                  <div style={{ fontSize: 13, fontWeight: 800, color: '#6ee7b7' }}>
                    {Number(m.currentValue || 0).toLocaleString('en-US', { maximumFractionDigits: 2 })} {m.unit}
                  </div>
                </div>
              ))}
            </div>
          </div>
        )}

        {highlightedDigest && (
          <div
            data-testid="digest-highlighted-banner"
            className="card-box"
            style={{ borderColor: 'rgba(74,222,128,0.6)', background: 'rgba(6,78,59,0.28)' }}
          >
            <div style={{ fontSize: 11, fontWeight: 800, color: '#4ade80', marginBottom: 4 }}>
              ✓ BẢN TIN VỪA PHÁT ({highlightedDigest.deliveryStatus})
            </div>
            <div style={{ fontSize: 13, fontWeight: 700, color: '#f8fafc' }}>{highlightedDigest.digestHeadline}</div>
            <div style={{ fontSize: 12, color: '#d1fae5', marginTop: 4 }}>{highlightedDigest.summaryText}</div>
          </div>
        )}

        <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
          <div style={{ fontSize: 12, fontWeight: 700, color: '#cbd5e1' }}>
            Nhật ký Bản tin đã gửi ({digests.length})
          </div>
          {digests.length === 0 ? (
            <div style={{ fontSize: 12, color: '#94a3b8', padding: 12 }}>
              Chưa có bản tin nào được phát. Nhấn &quot;Gửi thử&quot; trên một đăng ký Pulse để xem ngay.
            </div>
          ) : (
            digests.map((d) => (
              <div
                key={d.id}
                style={{
                  padding: '10px 12px',
                  borderRadius: 10,
                  background: 'rgba(15,23,42,0.72)',
                  border: '1px solid rgba(148,163,184,0.2)'
                }}
              >
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6, marginBottom: 4 }}>
                  <span className="badge-tag" style={{ color: d.isTest ? '#fbbf24' : '#38bdf8' }}>
                    {d.channel} · {d.isTest ? 'Kiểm thử' : 'Định kỳ'}
                  </span>
                  <span style={{ fontSize: 10.5, color: '#94a3b8' }}>
                    {d.generatedAtUtc ? new Date(d.generatedAtUtc).toLocaleString('vi-VN') : '—'}
                  </span>
                </div>
                <div style={{ fontSize: 12.5, fontWeight: 700, color: '#f8fafc' }}>{d.digestHeadline}</div>
                <div style={{ fontSize: 11.5, color: '#cbd5e1', marginTop: 4, lineHeight: 1.45 }}>{d.summaryText}</div>
                <div style={{ fontSize: 10.5, color: '#94a3b8', marginTop: 6 }}>
                  Người nhận: <strong style={{ color: '#e2e8f0' }}>{d.recipient || 'Hệ thống'}</strong> · Cảnh báo mở: {d.triggeredAlertsCount}
                </div>
              </div>
            ))
          )}
        </div>
      </aside>
    </div>
  );
}
