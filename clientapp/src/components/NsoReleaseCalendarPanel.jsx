import { useState } from 'react';
import { planNsoReleaseReview } from '../../scripts/atlas-nso-release-calendar-v1.mjs';
import './nso-release-calendar.css';

const emptyDraft = () => ({ date: '', time: '', cutoff: '' });
const states = {
  DISABLED: 'Chưa tính lịch',
  NOT_DUE: 'Chưa đến hạn rà soát',
  DUE_FOR_MANUAL_REVIEW: 'Đến hạn rà soát thủ công',
  OVERDUE_NO_VERIFIED_PUBLICATION: 'Quá hạn, chưa xác minh',
};
const ICT_OFFSET = 7 * 3600000;
function selectedClock(date, time) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(date) || !/^(?:[01]\d|2[0-3]):[0-5]\d$/.test(time)) return null;
  const value = `${date}T${time}`, ms = Date.parse(`${value}:00+07:00`);
  if (!Number.isFinite(ms) || new Date(ms + ICT_OFFSET).toISOString().slice(0, 16) !== value) return null;
  return new Date(ms).toISOString();
}
function dateLabel(date) {
  return date ? date.split('-').reverse().join('/') : '—';
}
function ictLabel(utc) {
  if (!utc) return '—';
  const ict = new Date(Date.parse(utc) + ICT_OFFSET).toISOString();
  return `${dateLabel(ict.slice(0, 10))} · ${ict.slice(11, 16)}`;
}

// Only a local calendar calculation. Existing World Bank scanner, session, and API are untouched.
export default function NsoReleaseCalendarPanel() {
  const [draft, setDraft] = useState(emptyDraft);
  const [plan, setPlan] = useState(() => planNsoReleaseReview());
  const [error, setError] = useState('');
  const ready = Boolean(draft.date && draft.time && draft.cutoff);
  const calculated = plan.status === 'NOT_DUE' || plan.status === 'MANUAL_REVIEW_REQUIRED';

  function change(field, value) {
    setDraft(previous => ({ ...previous, [field]: value }));
    setPlan(planNsoReleaseReview());
    setError('');
  }
  function calculate() {
    const clock = selectedClock(draft.date, draft.time);
    if (!clock) {
      setPlan(planNsoReleaseReview());
      setError('Chọn ngày và giờ tính lịch hợp lệ.');
      return;
    }
    const next = planNsoReleaseReview({ enabled: true, operatorReviewCutoffIct: draft.cutoff }, clock);
    if (next.status !== 'NOT_DUE' && next.status !== 'MANUAL_REVIEW_REQUIRED') {
      setPlan(planNsoReleaseReview());
      setError('Không tính được lịch. Kiểm tra lại ngày và giờ rà soát đã chọn.');
      return;
    }
    setPlan(next);
    setError('');
  }
  function reset() {
    setDraft(emptyDraft());
    setPlan(planNsoReleaseReview());
    setError('');
  }

  return (
    <section className="atlas-nso-calendar" data-testid="nso-release-calendar" aria-labelledby="nso-calendar-title"
      data-plan-status={plan.status} data-actually-scheduled="false">
      <header className="atlas-nso-calendar__header">
        <div>
          <p className="atlas-nso-calendar__eyebrow">Nguồn thống kê Việt Nam · 2027</p>
          <h2 id="nso-calendar-title">Lịch rà soát công bố lao động, việc làm</h2>
          <p>Bốn mốc công bố dự kiến theo lịch của Cục Thống kê. Chỉ tính kế hoạch kiểm tra thủ công, không phải kết quả thu thập dữ liệu.</p>
        </div>
        <span className="atlas-nso-calendar__flag">Không tự động chạy</span>
      </header>

      <div className="atlas-nso-calendar__toolbar" aria-label="Thời điểm tính lịch (giờ Việt Nam)">
        <label>Ngày cần xem
          <input type="date" min="2000-01-01" max="2100-12-31" value={draft.date}
            data-testid="nso-clock-date" onChange={event => change('date', event.target.value)} />
        </label>
        <label>Giờ cần xem (UTC+7)
          <input type="time" step="60" value={draft.time} data-testid="nso-clock-time"
            onChange={event => change('time', event.target.value)} />
        </label>
        <label>Giờ rà soát tự chọn (UTC+7)
          <input type="time" step="60" value={draft.cutoff} data-testid="nso-review-cutoff"
            onChange={event => change('cutoff', event.target.value)} />
        </label>
        <div className="atlas-nso-calendar__actions">
          <button type="button" className="atlas-nso-calendar__calculate" disabled={!ready} onClick={calculate}>Tính lịch kiểm tra</button>
          <button type="button" className="atlas-nso-calendar__reset" onClick={reset} disabled={!ready && !draft.date && !draft.time && !draft.cutoff}>Xóa lựa chọn</button>
        </div>
      </div>
      <p className="atlas-nso-calendar__hint">Giờ rà soát do bạn chọn, không phải giờ công bố chính thức. Lựa chọn chỉ tồn tại trên màn hình này.</p>

      <div className="atlas-nso-calendar__summary" aria-live="polite" data-testid="nso-calendar-summary">
        {error ? <strong>{error}</strong> : calculated ? (
          <>
            <div><strong>{plan.dueRows} đến hạn · {plan.overdueRows} quá hạn</strong><span>Chưa xác minh tài liệu công bố.</span></div>
            <div><strong>{plan.nextCheckAtUtc ? ictLabel(plan.nextCheckAtUtc) : 'Không có mốc tiếp theo'}</strong>
              <span>{plan.nextCheckAtUtc ? 'Mốc kiểm tra đề xuất (UTC+7), không tự chạy' : 'Các mốc chưa xác minh vẫn cần người rà soát'}</span></div>
          </>
        ) : <div><strong>Chưa tính lịch</strong><span>Chọn đủ thời điểm cần xem và giờ rà soát, sau đó bấm Tính lịch kiểm tra.</span></div>}
      </div>

      <ul className="atlas-nso-calendar__releases" aria-label="Bốn mốc công bố theo lịch chính thức">
        {plan.rows.map(row => (
          <li key={row.id} data-testid="nso-calendar-release" data-release-id={row.id} data-review-state={row.reviewState}>
            <div className="atlas-nso-calendar__date"><span>Ngày công bố dự kiến</span><time dateTime={row.officialPublicationDate}>{dateLabel(row.officialPublicationDate)}</time></div>
            <div className="atlas-nso-calendar__period"><strong>{row.period}</strong><span>Chưa xác minh tài liệu công bố</span></div>
            <div className="atlas-nso-calendar__status">
              <span className="atlas-nso-calendar__state">{states[row.reviewState] || 'Chưa tính lịch'}</span>
              <span>{row.nextCheckAtUtc ? `Kiểm tra đề xuất: ${ictLabel(row.nextCheckAtUtc)}` : 'Không có lịch kiểm tra tự động'}</span>
            </div>
          </li>
        ))}
      </ul>

      <footer className="atlas-nso-calendar__sources">
        <p>Nguồn: {plan.source.publisher}, {plan.source.scheduleDecision}; đính chính {plan.source.correctionDocument}. Đối chiếu metadata công khai; chưa kiểm chứng toàn văn, chữ ký hoặc nội dung bản công bố. Chưa xác minh quyền thu thập tự động, nên không tải hoặc nhập dữ liệu và không đồng bộ.</p>
        <div className="atlas-nso-calendar__links">
          <a href={plan.source.calendarUrl} target="_blank" rel="noopener noreferrer">Lịch công bố</a>
          <a href={plan.source.scheduleDocumentUrl} target="_blank" rel="noopener noreferrer">Quyết định 802 · trang 20</a>
          <a href={plan.source.correctionDocumentUrl} target="_blank" rel="noopener noreferrer">Đính chính 3952</a>
        </div>
      </footer>
    </section>
  );
}
