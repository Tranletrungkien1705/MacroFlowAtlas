import {useLayoutEffect,useRef,useState} from 'react';
import raw from '../../scripts/review-inputs/atlas-phu-tho-rural-stock-table8-20261231.json?raw';
import {PHU_THO_GEO,PHU_THO_SOURCE,PHU_THO_LABELS,loadPinnedPhuThoFacts,selectPhuThoStockRow,filterPhuThoStockRows,phuThoDisplayValue} from '../../scripts/atlas-phu-tho-stock-reference-v1.mjs';
import {createVhlssReviewEpoch,vhlssSessionOwner} from './atlasVhlssReviewOwner.mjs';
import '../styles-phu-tho-stock-review.css';
const format=n=>new Intl.NumberFormat('vi-VN').format(n);
function Values({values,testId}){
 return <dl className="phutho-values">{values.map((v,i)=>{const d=phuThoDisplayValue(v);return <div key={i} data-testid={testId} data-metric-index={i} data-value-kind={d.kind} data-value-token={d.token??undefined}><dt>{PHU_THO_LABELS[i]}</dt><dd>{d.display}{d.kind==='published-integer'&&<small> người</small>}</dd></div>})}</dl>
}
export default function AtlasPhuThoStockReviewPage({session,onReturnVhlss}){
 const epoch=useRef(null);if(!epoch.current)epoch.current=createVhlssReviewEpoch();const latest=useRef(session);latest.current=session;
 const [state,setState]=useState({status:'LOADING',lease:null,result:null}),[query,setQuery]=useState(''),[code,setCode]=useState('');
 const owner=vhlssSessionOwner(session);
 useLayoutEffect(()=>{
  const e=epoch.current,lease=e.begin(latest.current,window.location);let disposed=false;
  setCode('');setQuery('');setState({status:lease?'LOADING':'HELD',lease:null,result:null});
  if(lease)loadPinnedPhuThoFacts(raw,globalThis.crypto?.subtle).then(result=>{if(!disposed&&e.isCurrent(lease,latest.current,window.location))setState({status:result.status,lease,result})});
  return()=>{disposed=true;e.invalidate()}
 },[owner]);
 if(state.status==='HELD'||state.status==='READY_FACTUAL_REVIEW_ONLY'&&!epoch.current.isCurrent(state.lease,session,window.location))return <main className="vhlss-review-shell" data-testid="phutho-review-held"><div className="vhlss-review-sheet"><button type="button" className="vhlss-back" onClick={onReturnVhlss}>← VHLSS</button><h1>Chưa mở được nguồn Phú Thọ</h1><p className="vhlss-note" role="status">Nguồn hoặc phạm vi phiên chưa đủ bằng chứng. Không hiển thị số liệu chưa được kiểm tra.</p></div></main>;
 if(state.status!=='READY_FACTUAL_REVIEW_ONLY')return <main className="vhlss-review-shell" data-testid="phutho-review-loading"><div className="vhlss-review-sheet"><p role="status">Đang kiểm tra bản tham chiếu Biểu 8 và mã địa bàn…</p></div></main>;
 const result=state.result,filtered=filterPhuThoStockRows(result,query),selected=selectPhuThoStockRow(result,code);
 return <main className="vhlss-review-shell phutho-review" data-testid="phutho-stock-review" data-source-rows={result.sourceRows} data-numeric-cells={result.numericSourceCells}>
  <div className="vhlss-review-sheet">
   <header className="vhlss-header"><button className="vhlss-back" type="button" onClick={onReturnVhlss}>← VHLSS 2012</button><span className="vhlss-review-tag">Số liệu địa phương · chỉ xem</span><a href="/country/VN" className="vhlss-back">Việt Nam ↗</a></header>
   <section className="vhlss-intro"><div><p className="vhlss-eyebrow">Việt Nam / Phú Thọ / Biểu 8</p><h1>Lao động nông thôn theo ngành</h1><p className="vhlss-lede">Số lao động tại thời điểm 01/07/2025 theo 8 nhóm ngành kinh tế trong bảng công bố nguồn. Địa bàn theo danh mục hành chính 2025.</p></div><aside className="vhlss-period"><strong>01/07/2025</strong><span>Mốc thống kê, không phải số hiện tại</span><span>Công bố 28/08/2026 · Phú Thọ</span></aside></section>
   <section className="vhlss-note"><strong>Đây là tồn lượng lao động nông thôn, không phải luồng dịch chuyển.</strong> Không phải tổng lao động mọi khu vực, số tuyển mới, mã ngành VSIC, số người đổi ngành hay điểm đi–đến. Phạm vi so sánh lịch sử trang 37 chưa chứng minh tương đương; không cộng hoặc suy diễn.</section>
   <section className="phutho-overview" aria-label="Phạm vi nguồn"><div><span>Tổng nguồn cấp tỉnh · người</span><strong>{format(result.province[0])}</strong><small>Biểu 8, trang in 111; không phải tổng từ dữ liệu ứng dụng.</small></div><div><span>Địa bàn trong bảng</span><strong>{result.sourceRows}</strong><small>{result.communeNumericRows} xã có số · {result.wardBlankRows} phường trống nguồn.</small></div><div><span>Ô số công bố</span><strong>{format(result.numericSourceCells)}</strong><small>{result.explicitDashCells} dấu '-' · {result.blankSourceCells} ô trống.</small></div></section>
   <section className="vhlss-matrix phutho-chooser"><div className="vhlss-matrix-heading"><p className="vhlss-eyebrow">Tra cứu địa bàn hiện hành</p><h2>Chọn xã hoặc phường trong đúng danh mục</h2><p>Tỉnh 25 · QĐ19/2025/QĐ-TTg · hiệu lực 01/07/2025. Không tự chọn địa bàn từ tên cũ, huyện cũ hoặc số nhập gần đúng.</p></div>
    <div className="phutho-fields"><label>Tìm để lọc danh sách<input type="search" data-testid="phutho-search" value={query} maxLength={80} onChange={e=>{setQuery(e.target.value);setCode('')}} placeholder="Tên hoặc mã địa bàn"/></label><label>Địa bàn<select data-testid="phutho-code" value={code} onChange={e=>setCode(e.target.value)} disabled={!filtered.length}><option value="">{filtered.length?'Chọn xã/phường':'Không có địa bàn phù hợp'}</option>{filtered.map(row=><option key={row.code} value={row.code}>{row.label} · {row.code}</option>)}</select></label><p role="status" data-testid="phutho-filter-count">{filtered.length} / {result.sourceRows} địa bàn phù hợp. Chọn một dòng để xem số liệu.</p></div>
    {!selected?<p className="phutho-empty" role="status" data-testid="phutho-no-selection">Chưa chọn địa bàn. Không hiển thị số liệu mặc định.</p>:<div className="phutho-detail" data-testid="phutho-selected" data-code={selected.code} data-source-status={selected.sourceStatus}><div className="phutho-detail-heading"><div><h2>{selected.label}</h2><p>Mã {selected.code} · Biểu 8, trang in {selected.printedPage}</p></div><span className="vhlss-review-tag">{selected.kind==='ward'?'Phường · ô trống nguồn':'Xã · số liệu nông thôn công bố'}</span></div>
     {selected.kind==='ward'&&<p className="vhlss-note">Cả 9 ô trong bảng nguồn để trống. Chưa có số liệu trong phạm vi biểu này, không phải 0 người.</p>}
     <Values values={selected.values} testId="phutho-value"/>
     <p className="vhlss-footnote">Dấu '-' là ký hiệu in trong nguồn, chưa xác minh ý nghĩa. Ô trống ghi “Chưa có số”. Không điền 0 hoặc tính lại số nguồn.</p>
     <div className="vhlss-source-links"><a href={PHU_THO_SOURCE.pdfUrl+'#page='+selected.pdfPage} target="_blank" rel="noopener noreferrer">Biểu 8 · trang {selected.printedPage} ↗</a><a href={PHU_THO_GEO.signedDirectoryUrl+'#page='+selected.legalGazettePdfPage} target="_blank" rel="noopener noreferrer">Đối chiếu mã QĐ19 ↗</a></div>
    </div>}
   </section>
   <details className="vhlss-matrix phutho-province"><summary>Đối chiếu 9 tổng số cấp tỉnh đã công bố</summary><div className="phutho-detail"><Values values={result.province} testId="phutho-province-value"/><p className="vhlss-footnote">Đây là tổng số in trong Biểu 8; đối chiếu tổng các ô số công bố, không xác định số tại ô dấu '-' hoặc ô trống.</p></div></details>
   <footer className="vhlss-attribution"><strong>Xuất xứ và phạm vi sử dụng</strong><p>Thống kê tỉnh Phú Thọ, {PHU_THO_SOURCE.title}, ấn phẩm tháng 07/2026, đăng 28/08/2026, Biểu 8 trang in 111–118. Số thực tế từ bảng công bố đã ghim; bản gốc PDF chưa có mã băm kiểm chứng. Chỉ trình bày thông tin thống kê đã công bố để tham chiếu, không sao chép toàn bộ ấn phẩm hoặc vi dữ liệu; quyền tự động thu thập hay phát hành lại ngoài phạm vi này chưa được xác nhận.</p><div className="vhlss-source-links"><a href={PHU_THO_SOURCE.releaseUrl} target="_blank" rel="noopener noreferrer">Công bố chính thức ↗</a><a href={PHU_THO_SOURCE.pdfUrl+'#page=113'} target="_blank" rel="noopener noreferrer">Biểu 8 ↗</a><a href={PHU_THO_SOURCE.rightsDecisionUrl} target="_blank" rel="noopener noreferrer">Quy chế công bố QĐ963 ↗</a></div><p className="vhlss-footnote">Không tự cập nhật mô hình, không phải kết quả thống kê mới, không có cơ sở suy ra luồng dịch chuyển lao động.</p></footer>
  </div>
 </main>
}
