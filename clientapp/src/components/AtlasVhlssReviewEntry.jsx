import {lazy,Suspense,useLayoutEffect,useRef,useState} from 'react';
import {classifyVhlssReviewOwner,canReadVhlssReview,vhlssSessionOwner} from './atlasVhlssReviewOwner.mjs';
import '../atlas-vhlss-app-review.css';
const ReviewPage=lazy(()=>import('./AtlasVhlssAppReviewPage.jsx'));
const PhuThoPage=lazy(()=>import('./AtlasPhuThoStockReviewPage.jsx'));
const CanThoPage=lazy(()=>import('./AtlasCanThoBhtnReviewPage.jsx'));
const DakLakPage=lazy(()=>import('./AtlasDakLakAgeReviewPage.jsx'));
const QuangTriPage=lazy(()=>import('./AtlasQuangTriBhtnReviewPage.jsx'));
const HcmcPage=lazy(()=>import('./AtlasHcmcProviderLabourReviewPage.jsx'));
const SonLaPage=lazy(()=>import('./AtlasSonLaLabourReviewPage.jsx'));
const TuyenQuangPage=lazy(()=>import('./AtlasTuyenQuangBhtnReviewPage.jsx'));
const NationalRuralPage=lazy(()=>import('./AtlasNationalRuralReviewPage.jsx'));
const LamDongPage=lazy(()=>import('./AtlasLamDongBhtnReviewPage.jsx'));
const DienBienPage=lazy(()=>import('./AtlasDienBienLabourReviewPage.jsx'));
const DakLakNltsPage=lazy(()=>import('./AtlasDakLakNltsHouseholdReviewPage.jsx'));
const CaoBangPage=lazy(()=>import('./AtlasCaoBangBhtnReviewPage.jsx'));
const HaiPhongPage=lazy(()=>import('./AtlasHaiPhongEmploymentEventsReviewPage.jsx'));
const NorthernLocalityPage=lazy(()=>import('./AtlasNorthernLocalityLabourReviewPage.jsx'));
export default function AtlasVhlssReviewEntry({session,entryOwner}){
 const [invalidated,setInvalidated]=useState(false),[sourcePanel,setSourcePanel]=useState('vhlss');
 const initialSession=useRef(session), currentOwner=vhlssSessionOwner(session), initialOwner=useRef(currentOwner);
 useLayoutEffect(()=>{if(session!==initialSession.current||currentOwner!==initialOwner.current)setInvalidated(true)},[session,currentOwner]);
 useLayoutEffect(()=>{
  const invalidate=()=>setInvalidated(true);
  const hidden=()=>{if(document.hidden)invalidate()};
  const restored=e=>{if(e.persisted)invalidate()};
  const listeners=[['popstate',invalidate],['hashchange',invalidate],['pagehide',invalidate],['pageshow',restored],['storage',invalidate]];
  for(const [event,handler] of listeners)window.addEventListener(event,handler);
  document.addEventListener('visibilitychange',hidden);window.navigation?.addEventListener('currententrychange',invalidate);
  return()=>{for(const [event,handler] of listeners)window.removeEventListener(event,handler);document.removeEventListener('visibilitychange',hidden);window.navigation?.removeEventListener('currententrychange',invalidate)};
 },[]);
 if(invalidated||session!==initialSession.current||currentOwner!==initialOwner.current||entryOwner!=='EXACT'||classifyVhlssReviewOwner(window.location)!=='EXACT'||!canReadVhlssReview(session))return <main className="vhlss-review-shell" data-testid="vhlss-review-held"><div className="vhlss-review-sheet"><a href="/country/VN" className="vhlss-back">← Việt Nam</a><h1>Chưa thể mở bản tham chiếu</h1><p className="vhlss-note" role="status">Phạm vi hoặc phiên hiện tại chưa đủ bằng chứng. Không hiển thị dữ liệu. Tải lại trang sau khi xác nhận quyền truy cập.</p><a className="vhlss-back" href="/country/VN?tab=vhlss-source-review">Kiểm tra lại</a></div></main>;
 return <Suspense fallback={<main className="vhlss-review-shell" data-testid="vhlss-review-loading"><div className="vhlss-review-sheet"><p role="status">Đang mở bản tham chiếu…</p></div></main>}>{sourcePanel==='northern-locality'?<NorthernLocalityPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='haiphong'?<HaiPhongPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='caobang'?<CaoBangPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='daklak-nlts'?<DakLakNltsPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='dienbien'?<DienBienPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='lamdong'?<LamDongPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='national-rural'?<NationalRuralPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='tuyenquang'?<TuyenQuangPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='sonla'?<SonLaPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='hcmc'?<HcmcPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='quangtri'?<QuangTriPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='daklak'?<DakLakPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='cantho'?<CanThoPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:sourcePanel==='phutho'?<PhuThoPage session={session} onReturnVhlss={()=>setSourcePanel('vhlss')}/>:<ReviewPage session={session} onOpenPhuTho={()=>setSourcePanel('phutho')} onOpenCanTho={()=>setSourcePanel('cantho')} onOpenDakLak={()=>setSourcePanel('daklak')} onOpenQuangTri={()=>setSourcePanel('quangtri')} onOpenHcmc={()=>setSourcePanel('hcmc')} onOpenSonLa={()=>setSourcePanel('sonla')} onOpenTuyenQuang={()=>setSourcePanel('tuyenquang')} onOpenNationalRural={()=>setSourcePanel('national-rural')} onOpenLamDong={()=>setSourcePanel('lamdong')} onOpenDienBien={()=>setSourcePanel('dienbien')} onOpenDakLakNlts={()=>setSourcePanel('daklak-nlts')} onOpenCaoBang={()=>setSourcePanel('caobang')} onOpenHaiPhong={()=>setSourcePanel('haiphong')} onOpenNorthernLocality={()=>setSourcePanel('northern-locality')}/>}</Suspense>;
}
