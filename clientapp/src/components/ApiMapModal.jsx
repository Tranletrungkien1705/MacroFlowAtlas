import { useRef, useState } from 'react';
import { FREE_API_PROVIDERS } from '../basemaps';

/**
 * Hộp thoại cấu hình lớp bản đồ nền bằng API Key miễn phí
 * (OpenFreeMap 0-key, MapTiler 100k/tháng, Stadia 200k/tháng, Esri Developer 2M/tháng).
 */
export default function ApiMapModal({
  isOpen,
  onClose,
  customProvider,
  customApiKey,
  onApplyCustomMap
}) {
  const [provider, setProvider] = useState(customProvider || 'openfreemap');
  const [apiKey, setApiKey] = useState(customApiKey || '');
  const backdropRef = useRef(false);

  if (!isOpen) return null;

  const selectedMeta = FREE_API_PROVIDERS.find((p) => p.id === provider) || FREE_API_PROVIDERS[0];

  const handleSave = (e) => {
    e.preventDefault();
    onApplyCustomMap(provider, apiKey.trim());
    onClose();
  };

  return (
    <div
      className="atlas-modal-backdrop"
      data-testid="api-map-modal"
      onMouseDown={(e) => { backdropRef.current = e.target === e.currentTarget; }}
      onClick={(e) => {
        if (backdropRef.current && e.target === e.currentTarget) onClose();
        backdropRef.current = false;
      }}
    >
      <div className="atlas-modal glass-panel" onClick={(e) => e.stopPropagation()}>
        <div className="dock-header" style={{ padding: '12px 16px' }}>
          <div>
            <div style={{ fontSize: 14, fontWeight: 700, color: '#f8fafc' }}>
              🔑 Bản đồ Thế giới Miễn phí &amp; API Key Free
            </div>
            <div style={{ fontSize: 11, color: '#94a3b8', marginTop: 2 }}>
              Chọn lớp OpenFreeMap (0 key) hoặc dán API key miễn phí từ nhà cung cấp toàn cầu
            </div>
          </div>
          <button type="button" className="icon-close-btn" onClick={onClose}>
            ✕
          </button>
        </div>

        <form onSubmit={handleSave} style={{ padding: 16, display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
            <label style={{ fontSize: 11.5, fontWeight: 600, color: '#cbd5e1' }}>
              1. Chọn nhà cung cấp bản đồ miễn phí:
            </label>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr', gap: 6 }}>
              {FREE_API_PROVIDERS.map((p) => (
                <label
                  key={p.id}
                  style={{
                    display: 'flex',
                    alignItems: 'flex-start',
                    justifyContent: 'space-between',
                    gap: 10,
                    padding: '8px 10px',
                    borderRadius: 10,
                    cursor: 'pointer',
                    background: provider === p.id ? 'rgba(56, 189, 248, 0.14)' : 'rgba(15, 23, 42, 0.65)',
                    border: `1px solid ${provider === p.id ? '#38bdf8' : 'rgba(148, 163, 184, 0.2)'}`
                  }}
                >
                  <div style={{ display: 'flex', gap: 8, alignItems: 'flex-start' }}>
                    <input
                      type="radio"
                      name="mapProvider"
                      checked={provider === p.id}
                      onChange={() => setProvider(p.id)}
                      style={{ marginTop: 3, accentColor: '#38bdf8' }}
                    />
                    <div>
                      <div style={{ fontSize: 12, fontWeight: 700, color: '#f8fafc' }}>{p.name}</div>
                      <div style={{ fontSize: 11, color: '#94a3b8', marginTop: 2 }}>{p.description}</div>
                    </div>
                  </div>
                  <a
                    href={p.signupUrl}
                    target="_blank"
                    rel="noopener noreferrer"
                    style={{ fontSize: 11, color: '#38bdf8', whiteSpace: 'nowrap', fontWeight: 600, textDecoration: 'none' }}
                    onClick={(e) => e.stopPropagation()}
                  >
                    Lấy Key ↗
                  </a>
                </label>
              ))}
            </div>
          </div>

          {selectedMeta.requiresKey ? (
            <div>
              <label style={{ fontSize: 11.5, fontWeight: 600, color: '#cbd5e1', display: 'block', marginBottom: 4 }}>
                2. Dán API Key miễn phí ({selectedMeta.freeQuota}):
              </label>
              <input
                type="text"
                data-testid="custom-map-apikey-input"
                className="atlas-input"
                placeholder="Dán MapTiler / Stadia / Esri API key (lưu cục bộ trên trình duyệt)..."
                value={apiKey}
                onChange={(e) => setApiKey(e.target.value)}
              />
            </div>
          ) : (
            <div
              style={{
                padding: '8px 10px',
                borderRadius: 8,
                background: 'rgba(34, 197, 94, 0.12)',
                border: '1px solid rgba(34, 197, 94, 0.35)',
                fontSize: 11.5,
                color: '#86efac'
              }}
            >
              ✓ OpenFreeMap / OpenStreetMap không cần API key — kích hoạt ngay lập tức.
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 4 }}>
            <button type="button" className="pill-btn" onClick={onClose}>
              Hủy
            </button>
            <button type="submit" data-testid="apply-custom-map-btn" className="pill-btn primary">
              Áp dụng lớp bản đồ này
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
