import { useEffect, useState } from 'react';
import { acknowledgeWatchlistAlert, executeWatchlistBulkAction, fetchBiAlertHistory } from '../api';
import PaginationBar from './PaginationBar';

/**
 * Nhật ký Lịch sử Kích hoạt Cảnh báo Ngưỡng (AlertHistoryLog) kèm phân trang & xác nhận hàng loạt.
 */
export default function AlertHistoryLog({ refreshSignal = 0, onAlertsChanged, compact = false }) {
  const [paged, setPaged] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15 });
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(15);
  const [selectedIds, setSelectedIds] = useState([]);
  const [loading, setLoading] = useState(false);
  const [statusMsg, setStatusMsg] = useState('');

  const loadHistory = async (pg = page, ps = pageSize) => {
    setLoading(true);
    try {
      const res = await fetchBiAlertHistory({ page: pg, pageSize: ps });
      setPaged(res || { items: [], totalCount: 0, page: pg, pageSize: ps });
    } catch (err) {
      setStatusMsg(err?.message || 'Không thể tải lịch sử cảnh báo.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadHistory(page, pageSize);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page, pageSize, refreshSignal]);

  const items = paged.items || [];
  const allOnPageSelected = items.length > 0 && items.every((a) => selectedIds.includes(a.id));

  const toggleSelectAll = () => {
    if (allOnPageSelected) {
      setSelectedIds([]);
    } else {
      setSelectedIds(items.map((a) => a.id));
    }
  };

  const handleBulkAck = async () => {
    if (selectedIds.length === 0) return;
    setLoading(true);
    try {
      const res = await executeWatchlistBulkAction({
        target: 'alerts',
        action: 'Acknowledge',
        ids: selectedIds
      });
      setStatusMsg(res?.message || `Đã xác nhận ${res?.succeededCount ?? 0} cảnh báo.`);
      setSelectedIds([]);
      await loadHistory(page, pageSize);
      onAlertsChanged?.();
    } catch (err) {
      setStatusMsg(err?.message || 'Lỗi xác nhận hàng loạt cảnh báo.');
    } finally {
      setLoading(false);
    }
  };

  const handleBulkDelete = async () => {
    if (selectedIds.length === 0) return;
    setLoading(true);
    try {
      const res = await executeWatchlistBulkAction({
        target: 'alerts',
        action: 'Delete',
        ids: selectedIds
      });
      setStatusMsg(res?.message || `Đã xóa ${res?.succeededCount ?? 0} bản ghi lịch sử.`);
      setSelectedIds([]);
      await loadHistory(page, pageSize);
      onAlertsChanged?.();
    } catch (err) {
      setStatusMsg(err?.message || 'Lỗi xóa hàng loạt cảnh báo.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div data-testid="alert-history-log" className="card-box">
      <div className="card-title">
        <span>📜 Nhật ký Lịch sử Cảnh báo Ngưỡng ({paged.totalCount})</span>
        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
          {selectedIds.length > 0 && (
            <>
              <button type="button" className="pill-btn primary" style={{ fontSize: 10.5, padding: '3px 9px' }} disabled={loading} onClick={handleBulkAck}>
                ✓ Xác nhận ({selectedIds.length})
              </button>
              <button type="button" className="crumb-btn" style={{ fontSize: 10.5, color: '#fda4af' }} disabled={loading} onClick={handleBulkDelete}>
                Xóa ({selectedIds.length})
              </button>
            </>
          )}
          <button type="button" className="crumb-btn" style={{ fontSize: 10.5 }} disabled={loading} onClick={() => loadHistory(page, pageSize)}>
            {loading ? 'Đang tải...' : '⟳ Làm mới'}
          </button>
        </div>
      </div>

      {statusMsg && (
        <div style={{ fontSize: 11, color: '#6ee7b7', marginBottom: 8 }}>{statusMsg}</div>
      )}

      <div className="table-wrap">
        <table className="data-table" data-testid="alert-history-table">
          <thead>
            <tr>
              <th style={{ width: 30 }}>
                <input
                  type="checkbox"
                  aria-label="Chọn tất cả lịch sử cảnh báo"
                  checked={allOnPageSelected}
                  onChange={toggleSelectAll}
                />
              </th>
              <th>Chỉ báo</th>
              <th>Đo được / Ngưỡng</th>
              <th>Mức độ</th>
              <th>Thông điệp</th>
              <th>Thời điểm</th>
              <th>Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={7} style={{ textAlign: 'center', color: '#94a3b8', padding: 14 }}>
                  Chưa có cảnh báo ngưỡng nào được ghi nhận.
                </td>
              </tr>
            ) : (
              items.map((a) => (
                <tr key={a.id}>
                  <td>
                    <input
                      type="checkbox"
                      aria-label={`Chọn cảnh báo ${a.id}`}
                      checked={selectedIds.includes(a.id)}
                      onChange={(e) => {
                        const checked = e.target.checked;
                        setSelectedIds((prev) =>
                          checked ? Array.from(new Set([...prev, a.id])) : prev.filter((id) => id !== a.id)
                        );
                      }}
                    />
                  </td>
                  <td style={{ fontWeight: 700, color: '#38bdf8' }}>{a.assetOrMetricCode}</td>
                  <td style={{ whiteSpace: 'nowrap', color: '#f8fafc' }}>
                    {Number(a.measuredValue || 0).toLocaleString('en-US', { maximumFractionDigits: 2 })} / {Number(a.thresholdValue || 0).toLocaleString('en-US', { maximumFractionDigits: 2 })}
                  </td>
                  <td>
                    <span
                      className="badge-tag"
                      style={{
                        color: a.severity === 'Critical' ? '#fda4af' : a.severity === 'Warning' ? '#fbbf24' : '#38bdf8'
                      }}
                    >
                      {a.severity}
                    </span>
                  </td>
                  <td style={{ color: '#cbd5e1', maxWidth: compact ? 200 : 340 }}>{a.message}</td>
                  <td style={{ whiteSpace: 'nowrap', color: '#94a3b8', fontSize: 10.5 }}>
                    {a.triggeredAtUtc ? new Date(a.triggeredAtUtc).toLocaleString('vi-VN') : '—'}
                  </td>
                  <td>
                    {a.isAcknowledged ? (
                      <span style={{ color: '#4ade80', fontWeight: 600, fontSize: 10.5 }}>Đã xác nhận ✓</span>
                    ) : (
                      <button
                        type="button"
                        className="crumb-btn"
                        style={{ fontSize: 10 }}
                        onClick={async () => {
                          try {
                            await acknowledgeWatchlistAlert(a.id);
                            await loadHistory(page, pageSize);
                            onAlertsChanged?.();
                          } catch (err) {
                            setStatusMsg(err?.message || 'Lỗi xác nhận cảnh báo.');
                          }
                        }}
                      >
                        Xác nhận
                      </button>
                    )}
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      <PaginationBar
        compact={compact}
        page={paged.page}
        pageSize={paged.pageSize}
        totalCount={paged.totalCount}
        onPageChange={(pg) => setPage(pg)}
        onPageSizeChange={(ps) => {
          setPageSize(ps);
          setPage(1);
        }}
        unit="cảnh báo"
      />
    </div>
  );
}
