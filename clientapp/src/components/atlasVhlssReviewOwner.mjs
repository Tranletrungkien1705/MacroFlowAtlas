// Explicit review owner only. The existing session gate remains the sole session request.
export const VHLSS_REVIEW_PATH='/country/VN?tab=vhlss-source-review';
const tab='vhlss-source-review';
export function classifyVhlssReviewOwner(loc){
 if(loc?.pathname==='/country/VN'&&loc.search==='?tab='+tab&&loc.hash==='')return 'EXACT';
 let marked=false;
 try {
  const queries=[loc?.search??'',String(loc?.hash??'').split('?').slice(1).join('?')];
  marked=queries.some(q=>new URLSearchParams(q).getAll('tab').some(x=>x===tab));
 }catch{}
 return marked?'HOLD':'LEGACY';
}
const id=x=>typeof x==='string'&&x.length>0&&x.length<=512&&x.trim()===x&&!/[\u0000-\u001f\u007f]/.test(x);
const stringArray=x=>Array.isArray(x)&&x.every(id);
export function vhlssSessionOwner(session){
 if(session?.authenticated!==true||session.revoked!==false||!id(session.userId)||!stringArray(session.roles)||!stringArray(session.appAccess))return null;
 const roles=session.roles.map(x=>x.toLowerCase()).sort(), apps=session.appAccess.map(x=>x.toUpperCase()).sort();
 if(!apps.some(x=>x==='MACROFLOWATLAS'||x==='ALL')&&!roles.some(x=>['admin','superadmin','systemadmin'].includes(x)))return null;
 return JSON.stringify([session.userId,roles,apps]);
}
export const canReadVhlssReview=s=>vhlssSessionOwner(s)!==null;
export function createVhlssReviewEpoch(){
 let generation=0,current=null;
 return {
  begin(session,loc){const owner=vhlssSessionOwner(session);current=null;++generation;if(!owner||classifyVhlssReviewOwner(loc)!=='EXACT')return null;current=Object.freeze({generation,owner});return current;},
  invalidate(){++generation;current=null;},
  isCurrent(lease,session,loc){return lease!==null&&lease===current&&lease.generation===generation&&lease.owner===vhlssSessionOwner(session)&&classifyVhlssReviewOwner(loc)==='EXACT';}
 };
}
