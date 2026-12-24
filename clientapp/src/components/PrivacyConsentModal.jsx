import { useEffect, useRef, useState } from 'react';
import { submitVinaConsent, VinaConsentCheckbox } from '../vinacore-ui';

const IDENTITY_KEY = 'macroflow.consent.identity.v1';

function readStoredIdentity() {
  try {
    const raw = window.localStorage.getItem(IDENTITY_KEY);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export default function PrivacyConsentModal({ isOpen, onClose, notify, session, ssoLoginUrl }) {
  const stored = readStoredIdentity();
  const signedIn = Boolean(session?.authenticated);
  const ownEmail = signedIn ? session.email || '' : '';
  const [typedEmail, setEmail] = useState(stored?.email || '');
  const email = ownEmail || typedEmail;
  const [fullName, setFullName] = useState(stored?.fullName || '');
  const [role, setRole] = useState(stored?.role || 'MacroAnalyst');
  const [tier1, setTier1] = useState(Boolean(stored?.tier1));
  const [tier2, setTier2] = useState(Boolean(stored?.tier2));
  const [status, setStatus] = useState(null);
  const [showError, setShowError] = useState(false);
  const [busy, setBusy] = useState(false);
  const backdropRef = useRef(false);

  async function refreshStatus(targetEmail = email) {
    const clean = (targetEmail || '').trim();
    // máy chủ chỉ trả đồng thuận cho chính chủ đã đăng nhập
    if (!clean || !signedIn) {
      setStatus(null);
      return;
    }
    try {
      const res = await fetch(`/api/v1/consent/me?email=${encodeURIComponent(clean)}`, {
        credentials: 'include'
      });
      if (!res.ok) return;
      const data = await res.json();
      setStatus(data);
      if (data?.latestRecord) {
        setTier1(Boolean(data.hasAcceptedTier1));
        setTier2(Boolean(data.hasAcceptedTier2));
        if (!fullName && data.latestRecord.fullName) setFullName(data.latestRecord.fullName);
      }
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
  }

  useEffect(() => {
    if (!isOpen) return;
    setShowError(false);
    if (email) refreshStatus(email);
  }, [isOpen, signedIn]);

  if (!isOpen) return null;

  async function handleSubmit(e) {
    e.preventDefault();
    if (!tier1) {
      setShowError(true);
      notify?.('Vui lòng tích đồng ý Mức 1 (NĐ 13/2023/NĐ-CP) trước khi lưu.');
      return;
    }
    if (!email.trim() || !fullName.trim()) {
      notify?.('Vui lòng nhập đầy đủ Email và Họ tên.');
      return;
    }

    setBusy(true);
    setShowError(false);
    try {
      const saved = await submitVinaConsent('', {
        userId: email.trim().toLowerCase(),
        email: email.trim().toLowerCase(),
        fullName: fullName.trim(),
        role,
        systemCode: 'MacroFlowAtlas',
        consentProfileAndLogin: true,
        consentPreferencesAndAiHistory: tier2
      });
      try {
        window.localStorage.setItem(
          IDENTITY_KEY,
          JSON.stringify({ email: saved.email, fullName: saved.fullName, role, tier1: true, tier2 })
        );
      } catch (err) { console.warn('[VinaCore]', err?.message || err); }
      await refreshStatus(saved.email);
      notify?.('Đã lưu đồng thuận dữ liệu cá nhân NĐ 13/2023/NĐ-CP.');
    } catch (err) {
      notify?.(err?.message || 'Không thể lưu đồng thuận lúc này.');
    } finally {
      setBusy(false);
    }
  }

  async function handleRevoke(tier2Only) {
    const clean = email.trim();
    if (!clean) {
      notify?.('Vui lòng nhập Email để tra cứu hoặc thu hồi.');
      return;
    }
    setBusy(true);
    try {
      const res = await fetch('/api/v1/consent/revoke', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({
          userId: clean.toLowerCase(),
          email: clean.toLowerCase(),
          revokeTier2Only: tier2Only
        })
      });
      if (!res.ok) {
        const err = await res.json().catch(() => ({}));
        throw new Error(err?.message || 'Không thể thu hồi đồng thuận.');
      }
      if (!tier2Only) setTier1(false);
      setTier2(false);
      await refreshStatus(clean);
      notify?.(tier2Only ? 'Đã tắt Mức 2 (giao diện & lịch sử AI).' : 'Đã thu hồi toàn bộ đồng thuận NĐ 13/2023.');
    } catch (err) {
      notify?.(err?.message || 'Thu hồi đồng thuận thất bại.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div
      className="atlas-modal-backdrop"
      data-testid="privacy-consent-modal"
      onMouseDown={(e) => { backdropRef.current = e.target === e.currentTarget; }}
      onClick={(e) => {
        if (backdropRef.current && e.target === e.currentTarget) onClose();
        backdropRef.current = false;
      }}
    >
      <div
        className="atlas-modal glass-panel"
        style={{ color: '#e2e8f0', maxWidth: 620 }}
        onClick={(e) => e.stopPropagation()}
        role="dialog"
        aria-modal="true"
        aria-label="Riêng tư & Đồng thuận NĐ 13/2023/NĐ-CP"
      >
        <div className="dock-header" style={{ padding: '12px 16px' }}>
          <div>
            <div style={{ fontSize: 14, fontWeight: 700, color: '#f8fafc' }}>
              🛡️ Riêng tư &amp; Đồng thuận Dữ liệu Cá nhân (NĐ 13/2023/NĐ-CP)
            </div>
            <div style={{ fontSize: 11, color: '#94a3b8', marginTop: 2 }}>
              Quản lý đồng thuận 2 mức, tải bản sao JSON hoặc rút lại đồng thuận bất kỳ lúc nào
            </div>
          </div>
          <button type="button" className="icon-close-btn" onClick={onClose} aria-label="Đóng">
            ✕
          </button>
        </div>

        <form onSubmit={handleSubmit} style={{ padding: 16, display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))', gap: 10 }}>
            <div>
              <label htmlFor="mf-consent-email" style={{ fontSize: 11.5, fontWeight: 600, color: '#cbd5e1', display: 'block', marginBottom: 4 }}>
                Email hồ sơ *
              </label>
              <div style={{ display: 'flex', gap: 6 }}>
                <input
                  id="mf-consent-email"
                  type="email"
                  required
                  className="atlas-input"
                  value={email}
                  readOnly={Boolean(ownEmail)}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="analyst@macroflow.vn"
                />
              </div>
            </div>

            <div>
              <label htmlFor="mf-consent-name" style={{ fontSize: 11.5, fontWeight: 600, color: '#cbd5e1', display: 'block', marginBottom: 4 }}>
                Họ và tên *
              </label>
              <input
                id="mf-consent-name"
                type="text"
                required
                className="atlas-input"
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                placeholder="Nguyễn Văn Minh"
              />
            </div>
          </div>

          <div>
            <label htmlFor="mf-consent-role" style={{ fontSize: 11.5, fontWeight: 600, color: '#cbd5e1', display: 'block', marginBottom: 4 }}>
              Vai trò phân tích
            </label>
            <select
              id="mf-consent-role"
              className="atlas-select"
              value={role}
              onChange={(e) => setRole(e.target.value)}
            >
              <option value="MacroAnalyst">Nhà phân tích Vĩ mô (MacroAnalyst)</option>
              <option value="PortfolioManager">Quản lý Danh mục (PortfolioManager)</option>
              <option value="Admin">Quản trị viên (Admin)</option>
            </select>
          </div>

          {status ? (
            <div
              style={{
                padding: '8px 12px',
                borderRadius: 10,
                background: 'rgba(15, 23, 42, 0.72)',
                border: '1px solid rgba(56, 189, 248, 0.3)',
                fontSize: 12,
                color: '#cbd5e1'
              }}
            >
              Trạng thái: <strong>{status.isRevoked ? 'Đã thu hồi' : status.hasAcceptedTier1 ? `Hiệu lực (v${status.policyVersion})` : 'Chưa xác nhận'}</strong>
              {' · '}Mức 1: <strong>{status.hasAcceptedTier1 ? 'Đã đồng ý' : 'Chưa'}</strong>
              {' · '}Mức 2 (AI &amp; UI): <strong>{status.hasAcceptedTier2 ? 'Đang bật' : 'Đã tắt'}</strong>
            </div>
          ) : null}

          <div style={{ color: '#0f172a' }}>
            <VinaConsentCheckbox
              consentProfileAndLogin={tier1}
              consentPreferencesAndAiHistory={tier2}
              onChange={({ consentProfileAndLogin, consentPreferencesAndAiHistory }) => {
                setTier1(consentProfileAndLogin);
                setTier2(consentPreferencesAndAiHistory);
                if (consentProfileAndLogin) setShowError(false);
              }}
              showError={showError}
              disabled={busy}
            />
          </div>

          <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
              {!signedIn ? (
                <a href={ssoLoginUrl} className="pill-btn" style={{ textDecoration: 'none' }}>
                  Đăng nhập để xem, tải hoặc rút đồng thuận
                </a>
              ) : null}
              {signedIn && email.trim() ? (
                <a
                  href={`/api/v1/consent/export?email=${encodeURIComponent(email.trim())}&download=1`}
                  className="pill-btn"
                  style={{ textDecoration: 'none' }}
                >
                  ⬇ Tải JSON NĐ 13
                </a>
              ) : null}
              {signedIn ? (
                <>
                  <button type="button" className="pill-btn" disabled={busy || !email.trim()} onClick={() => handleRevoke(true)}>
                    Tắt Mức 2
                  </button>
                  <button
                    type="button"
                    className="pill-btn"
                    style={{ borderColor: 'rgba(248, 113, 113, 0.5)', color: '#fca5a5' }}
                    disabled={busy || !email.trim()}
                    onClick={() => handleRevoke(false)}
                  >
                    Thu hồi toàn bộ
                  </button>
                </>
              ) : null}
            </div>

            <div style={{ display: 'flex', gap: 8 }}>
              <button type="button" className="pill-btn" onClick={onClose}>
                Đóng
              </button>
              <button
                type="submit"
                data-testid="save-privacy-consent-btn"
                className="pill-btn primary"
                disabled={busy || !tier1}
              >
                {busy ? 'Đang lưu...' : 'Lưu Đồng thuận NĐ 13'}
              </button>
            </div>
          </div>
        </form>
      </div>
    </div>
  );
}
