// NSO 2027 publication-calendar metadata only. No timer, fetch, persistence, or ingestion.
const HOUR_MS=3600000,DAY_MS=24*HOUR_MS,ICT_OFFSET_MS=7*HOUR_MS;
const iso=ms=>new Date(ms).toISOString();
export const NSO_RELEASE_CALENDAR_SOURCE=Object.freeze({
  publisher:'Cục Thống kê - Bộ Tài chính',
  scheduleDecision:'802/QĐ-CTK ngày 30/10/2026',
  correctionDocument:'3952/QĐ-CTK ngày 18/12/2026',
  calendarUrl:'https://www.nso.gov.vn/lich-pho-bien-thong-tin/',
  scheduleDocumentUrl:'https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-802_Ban-hanh-Lich-PBTTTK-2027-CTK.pdf#page=20',
  correctionDocumentUrl:'https://www.nso.gov.vn/wp-content/uploads/2026/12/2.-CTK.-CV-Dinh-chinh-QD802-da-ky.pdf',
  scheduleLocator:'B/I/2, thông cáo báo chí tình hình lao động, việc làm',
  publicationHour:null,
  sourceVerification:'OFFICIAL_INDEX_METADATA_ONLY',
  scheduleDocumentSha256:null,
  scheduleDocumentSignatureVerified:false,
  sourceRights:'HOLD_AUTOMATED_ACCESS_PERMISSION_AND_PARSER_UNVERIFIED',
});
const release=(id,date,period)=>Object.freeze({id,officialPublicationDate:date,period});
export const NSO_LABOUR_RELEASES=Object.freeze([
  release('nso-employment-2026-q4','2027-01-03','Quý IV và cả năm 2026'),
  release('nso-employment-2027-q1','2027-04-03','Quý I năm 2027'),
  release('nso-employment-2027-q2','2027-07-03','Quý II và 6 tháng đầu năm 2027'),
  release('nso-employment-2027-q3','2027-10-03','Quý III và 9 tháng năm 2027'),
]);
export const NSO_MANUAL_WINDOW_DAYS=7;
const shape=(x,keys)=>x!==null&&typeof x==='object'&&!Array.isArray(x)
  &&Object.keys(x).length===keys.length&&keys.every(k=>Object.hasOwn(x,k));
export function disabledNsoReleaseReview(){
  return {enabled:false,operatorReviewCutoffIct:null};
}
function parseUtc(value){
  if(typeof value!=='string'||!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{3})?Z$/.test(value))return null;
  const ms=Date.parse(value);if(!Number.isFinite(ms))return null;
  const canonical=iso(ms),year=Number(canonical.slice(0,4));
  return year>=2000&&year<=2100&&(value===canonical||value===canonical.slice(0,19)+'Z')?ms:null;
}
function validCutoff(value){return typeof value==='string'&&/^(?:[01]\d|2[0-3]):[0-5]\d$/.test(value)}
function outcome(status,plan={}){
  return {
    schema:'atlas.nso-release-calendar-plan/v1',
    status,scope:'PUBLICATION_CALENDAR_METADATA_REVIEW_ONLY',
    source:NSO_RELEASE_CALENDAR_SOURCE,officialPublicationHour:null,
    actuallyScheduled:false,actualTimerStarted:false,
    networkRunVerified:false,liveTransportPermitted:false,
    officialPublicationChecked:false,actualArticleBodyVerified:false,
    appliedChanges:0,observationRows:0,productionActivated:false,
    nextCheckAtUtc:null,nextCheckIsPlan:false,requiresHumanReview:false,
    ...plan,
  };
}
function unavailableRows(reviewState){
  return NSO_LABOUR_RELEASES.map(row=>({...row,publicationVerified:false,reviewState,
    operatorReviewAtUtc:null,nextCheckAtUtc:null,nextCheckIsPlan:false}));
}
/** A calculation from an explicit clock and operator cutoff, not an execution of a source review. */
export function planNsoReleaseReview(config=disabledNsoReleaseReview(),atUtc=null){
  if(!shape(config,['enabled','operatorReviewCutoffIct'])||typeof config.enabled!=='boolean'||
      (config.operatorReviewCutoffIct!==null&&!validCutoff(config.operatorReviewCutoffIct))){
    return outcome('HELD_INVALID_CONFIG',{rows:unavailableRows('HELD_INVALID_CONFIG')});
  }
  if(!config.enabled){
    return outcome('DISABLED',{rows:unavailableRows('DISABLED')});
  }
  if(!validCutoff(config.operatorReviewCutoffIct)){
    return outcome('HELD_OPERATOR_CUTOFF_REQUIRED',{rows:unavailableRows('HELD_OPERATOR_CUTOFF_REQUIRED')});
  }
  const at=parseUtc(atUtc);
  if(at===null)return outcome('HELD_EXPLICIT_CLOCK_REQUIRED',{rows:unavailableRows('HELD_EXPLICIT_CLOCK_REQUIRED')});
  const localDay=iso(at+ICT_OFFSET_MS).slice(0,10);
  const rows=NSO_LABOUR_RELEASES.map(row=>{
    const cutoff=Date.parse(row.officialPublicationDate+'T'+config.operatorReviewCutoffIct+':00+07:00');
    const elapsedDays=Math.floor((at-cutoff)/DAY_MS);
    const reviewState=at<cutoff?'NOT_DUE':elapsedDays===0?'DUE_FOR_MANUAL_REVIEW':'OVERDUE_NO_VERIFIED_PUBLICATION';
    // After the release cutoff, suggest at most one manual review per day through day +7.
    // Expiry of the plan is not completion and cannot establish a publication result.
    let next=null;
    if(at<cutoff)next=cutoff;
    else if(elapsedDays<NSO_MANUAL_WINDOW_DAYS)next=cutoff+(elapsedDays+1)*DAY_MS;
    return {...row,publicationVerified:false,reviewState,operatorReviewAtUtc:iso(cutoff),
      nextCheckAtUtc:next===null?null:iso(next),nextCheckIsPlan:next!==null};
  });
  const dueRows=rows.filter(row=>row.reviewState==='DUE_FOR_MANUAL_REVIEW').length;
  const overdueRows=rows.filter(row=>row.reviewState==='OVERDUE_NO_VERIFIED_PUBLICATION').length;
  const checks=rows.map(row=>row.nextCheckAtUtc).filter(value=>value!==null).sort();
  return outcome(dueRows||overdueRows?'MANUAL_REVIEW_REQUIRED':'NOT_DUE',{
    calculatedAtUtc:iso(at),calendarDateIct:localDay,
    operatorReviewCutoffIct:config.operatorReviewCutoffIct,manualWindowDays:NSO_MANUAL_WINDOW_DAYS,
    rows,dueRows,overdueRows,nextCheckAtUtc:checks[0]??null,nextCheckIsPlan:checks.length>0,
    requiresHumanReview:dueRows+overdueRows>0,
  });
}
