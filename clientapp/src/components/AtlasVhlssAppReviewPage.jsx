import {useEffect,useLayoutEffect,useRef,useState} from 'react';
import raw from '../../scripts/review-inputs/atlas-vhlss-sector-evidence-2012-20261230.json?raw';
import {VHLSS_REFERENCE,VHLSS_IDS} from '../../scripts/atlas-vhlss-reference-contract-v1.mjs';
import {createVhlssReviewEpoch,vhlssSessionOwner} from './atlasVhlssReviewOwner.mjs';
import {loadVhlssBrowserReview} from './atlasVhlssBrowserReviewModel.mjs';
import '../atlas-vhlss-app-review.css';

const labels={agri:'Nông nghiệp',industry:'Công nghiệp',service:'Dịch vụ','not-working':'Không làm việc'};
const holdText='Dữ liệu tham chiếu đang bị giữ lại. Tải lại trang để kiểm tra lại phiên và phạm vi hiện tại.';
function Held(){return <main className="vhlss-review-shell" data-testid="vhlss-review-held"><div className="vhlss-review-sheet"><a className="vhlss-back" href="/country/VN">← Việt Nam</a><h1>Chưa thể mở bản tham chiếu</h1><p className="vhlss-note" role="status">{holdText}</p><a className="vhlss-back" href="/country/VN?tab=vhlss-source-review">Kiểm tra lại</a></div></main>}
function Matrix({groups,basis}){
 const visible=groups.filter(g=>g.basis===basis),forward=basis==='forward';
 return <section className="vhlss-matrix" aria-label={forward?'Bảng 3(c)':'Bảng 3(d)'} data-testid="vhlss-matrix" data-basis={basis}>
  <div className="vhlss-matrix-heading"><span className="vhlss-eyebrow">Bảng 3({forward?'c':'d'}) · 16 ô</span><h2>{forward?'Ngành tại nơi đến, theo ngành ban đầu':'Ngành ban đầu, theo ngành tại nơi đến'}</h2><p>{forward?'Mỗi hàng có mẫu số riêng: người di cư thuộc ngành ban đầu ghi ở đầu hàng.':'Mỗi hàng có mẫu số riêng: người di cư thuộc ngành tại nơi đến ghi ở đầu hàng. Đây không phải đảo thời gian.'} Cỡ mẫu có/không trọng số không được công bố.</p></div>
  <div className="vhlss-matrix-head"><span>{forward?'Ngành ban đầu':'Ngành tại nơi đến'}</span>{VHLSS_IDS.map(id=><span key={id}>{labels[id]}</span>)}</div>
  {visible.map(g=><div className="vhlss-matrix-row" key={g.condition}><strong>{labels[g.condition]}</strong>{g.cells.map(c=><div key={c.id} className="vhlss-matrix-cell" data-testid="vhlss-cell" data-cell={c.id} data-source-page={c.pdfPage}><small>{labels[c.numerator]}</small><span>{c.display}<span className="vhlss-percent">%</span></span></div>)}</div>)}
  <p className="vhlss-footnote">Tỷ lệ có điều kiện; giữ nguyên cách làm tròn đã công bố. Không cộng hai bảng hoặc suy ra số người.</p>
 </section>
}
function Margin({group}){
 return <section className="vhlss-margin"><h3>{group.basis==='home-margin'?'Cơ cấu ngành ban đầu — Bảng 3(d)':'Cơ cấu ngành tại nơi đến — Bảng 3(c)'}</h3><p>Mẫu số: toàn bộ mẫu người di cư trong Bảng 3, không rõ n.</p><dl>{group.cells.map(c=><div key={c.id} data-testid="vhlss-margin" data-cell={c.id} data-source-page={c.pdfPage}><dt>{labels[c.numerator]}</dt><dd>{c.display}%</dd></div>)}</dl></section>
}

export default function AtlasVhlssAppReviewPage({session,onOpenPhuTho,onOpenCanTho,onOpenDakLak,onOpenQuangTri,onOpenHcmc,onOpenSonLa,onOpenTuyenQuang,onOpenNationalRural,onOpenLamDong,onOpenDienBien,onOpenDakLakNlts,onOpenCaoBang,onOpenHaiPhong,onOpenNorthernLocality}){
 const epoch=useRef(null);if(!epoch.current)epoch.current=createVhlssReviewEpoch();
 const latest=useRef(session);latest.current=session;
 const [state,setState]=useState({status:'LOADING',lease:null,result:null});
 const [basis,setBasis]=useState('forward'),owner=vhlssSessionOwner(session);
 const blocked=useRef(false);
 // Never reuse a prior review on session/owner or document/navigation changes.
 useLayoutEffect(()=>{
  if(blocked.current){setState({status:'HELD',lease:null,result:null});return}
  const e=epoch.current,lease=e.begin(latest.current,window.location);
  let disposed=false;
  const invalidate=()=>{blocked.current=true;e.invalidate();setState({status:'HELD',lease:null,result:null})};
  const onVisibility=()=>{if(document.hidden)invalidate()};
  const onPageShow=event=>{if(event.persisted)invalidate()};
  const listeners=[['popstate',invalidate],['hashchange',invalidate],['pagehide',invalidate],['pageshow',onPageShow],['storage',invalidate]];
  for(const [name,fn] of listeners)window.addEventListener(name,fn);
  document.addEventListener('visibilitychange',onVisibility);
  window.navigation?.addEventListener('currententrychange',invalidate);
  setState({status:lease?'LOADING':'HELD',lease:null,result:null});
  if(lease)loadVhlssBrowserReview(raw,globalThis.crypto?.subtle).then(result=>{
    if(!disposed&&!blocked.current&&e.isCurrent(lease,latest.current,window.location))setState({status:result.status,lease,result});
  });
  return ()=>{disposed=true;e.invalidate();for(const [name,fn] of listeners)window.removeEventListener(name,fn);document.removeEventListener('visibilitychange',onVisibility);window.navigation?.removeEventListener('currententrychange',invalidate)};
 },[owner]);
 if(state.status==='HELD'||(state.status==='READY_LOCAL_REVIEW_ONLY'&&!epoch.current.isCurrent(state.lease,session,window.location)))return <Held/>;
 if(state.status!=='READY_LOCAL_REVIEW_ONLY')return <main className="vhlss-review-shell" data-testid="vhlss-review-loading"><div className="vhlss-review-sheet"><p role="status">Đang kiểm tra phiên bản nguồn và 40 ô đã ghim…</p></div></main>;
 const {result}=state;
 return <main className="vhlss-review-shell" data-testid="vhlss-source-review" data-source-rows={result.sourceReferenceRows}>
  <div className="vhlss-review-sheet">
   <header className="vhlss-header"><a className="vhlss-back" href="/country/VN">← Việt Nam</a><span className="vhlss-review-tag">Bản tham chiếu lịch sử · chỉ xem</span><button type="button" className="vhlss-back" data-testid="open-phutho-stock" onClick={onOpenPhuTho}>Số liệu xã/phường Phú Thọ 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-cantho-bhtn" onClick={onOpenCanTho}>BHTN Cần Thơ · sơ bộ 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-daklak-age" onClick={onOpenDakLak}>Đắk Lắk · cơ cấu tuổi 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-quangtri-bhtn" onClick={onOpenQuangTri}>BHTN Quảng Trị · sơ bộ 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-hcmc-labour" onClick={onOpenHcmc}>Cung – cầu TP.HCM 2026 ↗</button><button type="button" className="vhlss-back" data-testid="open-sonla-labour" onClick={onOpenSonLa}>Lao động cơ sở cá thể Sơn La 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-tuyenquang-bhtn" onClick={onOpenTuyenQuang}>BHTN Tuyên Quang · sơ bộ 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-national-rural" onClick={onOpenNationalRural}>Lao động nông thôn 34 tỉnh · 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-lamdong-bhtn" onClick={onOpenLamDong}>BHTN Lâm Đồng · sơ bộ 2025 ↗</button><button type="button" className="vhlss-back" data-testid="open-dienbien-labour" onClick={onOpenDienBien}>Lao động cơ sở cá thể Điện Biên 2025 →</button><button type="button" className="vhlss-back" data-testid="open-daklak-nlts" onClick={onOpenDakLakNlts}>Đắk Lắk · lao động NLTS theo hộ 2025 →</button><button type="button" className="vhlss-back" data-testid="open-caobang-bhtn" onClick={onOpenCaoBang}>BHTN Cao Bằng · sơ bộ 2025 →</button><button type="button" className="vhlss-back" data-testid="open-haiphong-events" onClick={onOpenHaiPhong}>Hải Phòng · cung cầu việc làm 2026 →</button><button type="button" className="vhlss-back" data-testid="open-northern-locality" onClick={onOpenNorthernLocality}>Quảng Ninh / Bắc Ninh · nguồn địa phương 2026 →</button></header>
   <section className="vhlss-intro"><div><p className="vhlss-eyebrow">Việt Nam / Nguồn nghiên cứu</p><h1>Dịch chuyển ngành nghề</h1><p className="vhlss-lede">Các tỷ lệ được báo cáo trong nghiên cứu World Bank, dựa trên VHLSS 2012. 40 ô đã ghim phiên bản nguồn; không phải dữ liệu lao động hiện tại.</p></div><aside className="vhlss-period"><strong>2012</strong><span>Năm khảo sát · hồi cứu tối đa 10 năm</span><span>Không rõ ngày chuyển dịch từng người</span></aside></section>
   <section className="vhlss-note" aria-label="Giới hạn dữ liệu"><strong>Không phải luồng người theo địa phương.</strong> Mẫu tổng hợp theo địa bàn hộ gốc của khảo sát Việt Nam, gồm động cơ làm việc và không làm việc; không xác lập riêng di cư nội địa. Không có mã xã/huyện hoặc ngành VSIC, số người, ngày dịch chuyển, dữ liệu hiện tại hay dự báo.</section>
   <div className="vhlss-switch" role="group" aria-label="Mẫu số phân tích">
    <button type="button" aria-pressed={basis==='forward'} onClick={()=>setBasis('forward')}>Theo ngành ban đầu</button>
    <button type="button" aria-pressed={basis==='reverse'} onClick={()=>setBasis('reverse')}>Theo ngành tại nơi đến</button>
   </div>
   <Matrix groups={result.groups} basis={basis}/>
   <div className="vhlss-margins">{result.groups.filter(g=>g.condition===null).map(g=><Margin key={g.basis} group={g}/>)}</div>
   <footer className="vhlss-attribution"><strong>Xuất xứ và quyền sử dụng</strong><p>{VHLSS_REFERENCE.publisher}, Coxhead, Ian; Nguyen Viet Cuong; Linh Hoang Vu, <i>Migration in Vietnam: New Evidence from Recent Surveys</i>, Discussion Paper 2, tháng 11/2015, Bảng 3(c)–(d), PDF trang 15–16 / trang in 13–14. Bản trích bảng đã khóa phiên bản; tên nhóm được dịch sang tiếng Việt. Không hàm ý sự bảo trợ của World Bank.</p><div className="vhlss-source-links"><a href={VHLSS_REFERENCE.url} target="_blank" rel="noopener noreferrer">Nguồn PDF ↗</a><a href="https://openknowledge.worldbank.org/handle/10986/23597" target="_blank" rel="noopener noreferrer">Hồ sơ xuất bản ↗</a><a href="https://creativecommons.org/licenses/by/3.0/igo/" target="_blank" rel="noopener noreferrer">CC BY 3.0 IGO ↗</a></div><p className="vhlss-footnote">Không chứa vi dữ liệu, không tự đồng bộ vào mô hình, không xác minh lại toàn bộ PDF khi mở trang.</p></footer>
  </div>
 </main>
}
