import test from 'node:test';
import assert from 'node:assert/strict';
import {
  NSO_RELEASE_CALENDAR_SOURCE as source,NSO_LABOUR_RELEASES as releases,
  disabledNsoReleaseReview,planNsoReleaseReview as plan,
} from './atlas-nso-release-calendar-v1.mjs';

const enabled={enabled:true,operatorReviewCutoffIct:'17:00'};
const p=(clock)=>plan(enabled,clock), first=clock=>p(clock).rows[0];
const noExecution=result=>{
  for(const key of ['actuallyScheduled','actualTimerStarted','networkRunVerified','liveTransportPermitted',
    'officialPublicationChecked','actualArticleBodyVerified','productionActivated'])assert.equal(result[key],false,key);
  assert.equal(result.appliedChanges,0);
  assert.equal(result.observationRows,0);
  assert.equal(result.officialPublicationHour,null);
  assert.equal(Object.hasOwn(result,'lastActualCheckAtUtc'),false);
  assert.ok(result.rows.every(row=>row.publicationVerified===false));
};
test('Four exact official indexed 2027 dates, unique IDs, no official release hour or data values',()=>{
  assert.deepEqual(releases.map(row=>row.officialPublicationDate),['2027-01-03','2027-04-03','2027-07-03','2027-10-03']);
  assert.equal(new Set(releases.map(row=>row.id)).size,4);
  assert.deepEqual(releases.map(row=>row.period),['Quý IV và cả năm 2026','Quý I năm 2027','Quý II và 6 tháng đầu năm 2027','Quý III và 9 tháng năm 2027']);
  assert.equal(source.publicationHour,null);
  assert.equal(source.scheduleDocumentSha256,null);
  assert.equal(source.scheduleDocumentSignatureVerified,false);
  assert.equal(source.sourceVerification,'OFFICIAL_INDEX_METADATA_ONLY');
  assert.match(source.scheduleDocumentUrl,/#page=20$/);
  assert.match(source.sourceRights,/^HOLD_/);
  assert.ok(Object.isFrozen(source)&&Object.isFrozen(releases)&&releases.every(Object.isFrozen));
});
test('Disabled is default, still displays metadata, no clock or review implied',()=>{
  assert.deepEqual(disabledNsoReleaseReview(),{enabled:false,operatorReviewCutoffIct:null});
  const result=plan();assert.equal(result.status,'DISABLED');assert.equal(result.rows.length,4);
  assert.equal(result.nextCheckAtUtc,null);assert.equal(result.nextCheckIsPlan,false);noExecution(result);
});
test('Enabled without explicit cutoff holds rather than inventing time',()=>{
  const r=plan({enabled:true,operatorReviewCutoffIct:null},'2027-01-03T10:00:00Z');
  assert.equal(r.status,'HELD_OPERATOR_CUTOFF_REQUIRED');assert.equal(r.nextCheckAtUtc,null);noExecution(r);
});
test('Invalid or extra config inputs fail closed',()=>{
  for(const input of [null,[],{}, {enabled:'true',operatorReviewCutoffIct:'17:00'}, {...enabled,autoFetch:true},
    {...enabled,operatorReviewCutoffIct:'24:00'},{...enabled,operatorReviewCutoffIct:'17:60'},
    {...enabled,operatorReviewCutoffIct:'7:00'},{...enabled,operatorReviewCutoffIct:'17:00+07:00'}]){
    const r=plan(input,'2027-01-03T10:00:00Z');assert.equal(r.status,'HELD_INVALID_CONFIG');noExecution(r);
  }
});
test('Explicit UTC only; no silent current clock or normalized impossible date',()=>{
  for(const clock of [null,'','2027-01-03','2027-01-03T17:00:00+07:00','2027-02-30T00:00:00Z',
    '2027-01-03T24:00:00Z','1999-12-31T23:59:59Z','2101-01-01T00:00:00Z',0]){
    const r=p(clock);assert.equal(r.status,'HELD_EXPLICIT_CLOCK_REQUIRED');noExecution(r);
  }
});
test('Before Jan date first planned cutoff; no actual verification',()=>{
  const r=p('2026-12-31T05:00:00Z');
  assert.equal(r.status,'NOT_DUE');assert.equal(r.nextCheckAtUtc,'2027-01-03T10:00:00.000Z');
  assert.equal(r.nextCheckIsPlan,true);assert.equal(r.dueRows,0);assert.equal(r.overdueRows,0);noExecution(r);
});
test('ICT release date before operator cutoff is not a publication-hour claim',()=>{
  const row=first('2027-01-03T09:59:59.999Z');
  assert.equal(row.reviewState,'NOT_DUE');assert.equal(row.operatorReviewAtUtc,'2027-01-03T10:00:00.000Z');
  assert.equal(row.publicationVerified,false);
});
test('Exact cutoff becomes manual due, next planned check once next day',()=>{
  const r=p('2027-01-03T10:00:00Z');
  assert.equal(r.status,'MANUAL_REVIEW_REQUIRED');assert.equal(r.rows[0].reviewState,'DUE_FOR_MANUAL_REVIEW');
  assert.equal(r.nextCheckAtUtc,'2027-01-04T10:00:00.000Z');
  assert.equal(r.requiresHumanReview,true);assert.equal(r.dueRows,1);assert.equal(r.overdueRows,0);noExecution(r);
});
test('Midnight local does not imply official publication or shift 24h review cadence',()=>{
  const r=p('2027-01-03T17:00:00Z');
  assert.equal(r.calendarDateIct,'2027-01-04');assert.equal(r.rows[0].reviewState,'DUE_FOR_MANUAL_REVIEW');
  assert.equal(r.nextCheckAtUtc,'2027-01-04T10:00:00.000Z');
});
test('One day after cutoff is overdue unverified, not evidence publication absent',()=>{
  const r=p('2027-01-04T10:00:00Z');
  assert.equal(r.rows[0].reviewState,'OVERDUE_NO_VERIFIED_PUBLICATION');
  assert.equal(r.overdueRows,1);assert.equal(r.nextCheckAtUtc,'2027-01-05T10:00:00.000Z');noExecution(r);
});
test('Last retry is day+7, then overdue remains but planning stops for that release',()=>{
  const before=first('2027-01-10T09:59:59.999Z'),after=first('2027-01-10T10:00:00Z');
  assert.equal(before.nextCheckAtUtc,'2027-01-10T10:00:00.000Z');
  assert.equal(after.nextCheckAtUtc,null);assert.equal(after.nextCheckIsPlan,false);
  assert.equal(after.reviewState,'OVERDUE_NO_VERIFIED_PUBLICATION');
  assert.equal(p('2027-01-10T10:00:00Z').nextCheckAtUtc,'2027-04-03T10:00:00.000Z');
});
test('New quarter due remains distinguishable from old overdue',()=>{
  const r=p('2027-04-03T10:00:00.001Z');
  assert.deepEqual(r.rows.map(x=>x.reviewState),['OVERDUE_NO_VERIFIED_PUBLICATION','DUE_FOR_MANUAL_REVIEW','NOT_DUE','NOT_DUE']);
  assert.equal(r.dueRows,1);assert.equal(r.overdueRows,1);assert.equal(r.nextCheckAtUtc,'2027-04-04T10:00:00.000Z');
});
test('All dates elapsed: manual overdue stays held, no invented future publication',()=>{
  const r=p('2027-10-10T10:00:00Z');
  assert.equal(r.overdueRows,4);assert.equal(r.dueRows,0);assert.equal(r.nextCheckAtUtc,null);
  assert.equal(r.nextCheckIsPlan,false);assert.equal(r.requiresHumanReview,true);noExecution(r);
});
test('Explicit operator cutoff can be changed, no timezone dependence',()=>{
  for(const [cutoff,expected] of [['00:00','2027-01-02T17:00:00.000Z'],['23:59','2027-01-03T16:59:00.000Z']]){
    const r=plan({enabled:true,operatorReviewCutoffIct:cutoff},'2026-12-31T05:00:00Z');
    assert.equal(r.rows[0].operatorReviewAtUtc,expected);
    assert.equal(r.nextCheckAtUtc,expected);assert.equal(r.source.publicationHour,null);
  }
});
test('Planning is deterministic and caller mutation does not alter pinned rows or future output',()=>{
  const at='2027-07-03T10:00:00Z',r=p(at),a=p(at);assert.deepEqual(r,a);
  r.rows[0].officialPublicationDate='1900-01-01';r.rows[0].publicationVerified=true;
  assert.deepEqual(p(at),a);noExecution(a);
});
