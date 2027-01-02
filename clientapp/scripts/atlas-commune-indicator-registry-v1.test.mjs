import test from 'node:test';
import assert from 'node:assert/strict';
import * as registry from './atlas-commune-indicator-registry-v1.mjs';

const {
  COMMUNE_INDICATOR_REGISTRY: model,
  COMMUNE_INDICATOR_LEGAL_SOURCE: legal,
  COMMUNE_INDICATORS: indicators,
  COMMUNE_CANDIDATE_CALENDAR_SOURCES: sources,
  COMMUNE_CANDIDATE_CALENDAR: windows,
  findCommuneIndicator: indicator,
  findCommuneCalendarCandidate: candidate,
} = registry;

test('legal version and signed-text provenance (not byte/signature verification)', () => {
  assert.equal(legal.documentNumber, '148/2026/TT-BTC');
  assert.equal(legal.signedDate, '2026-10-07');
  assert.equal(legal.effectiveDate, '2026-12-01');
  assert.equal(legal.catalogueUrl, 'https://vanban.chinhphu.vn/?classid=1&docid=219905&pageid=27160');
  assert.equal(legal.publishedSignedPdfUrl, 'https://congbaocdn.chinhphu.vn/180507251028987904/2026/10/20/470779-1792403807_v1_1792458212_signed.pdf#page=183');
  assert.match(legal.locator, /189, 199–203/);
  assert.equal(legal.documentSha256, null);
  assert.equal(legal.signatureCryptographicallyVerified, false);
  assert.equal(legal.sourceRights, 'HOLD_REVIEW_REQUIRED');
});

test('only the exact four commune indicators and published frequency', () => {
  assert.deepEqual(indicators.map(row => [row.code, row.cadenceYears]), [
    ['X0201', 5], ['X0202', 5], ['X0203', 5], ['X0204', 1],
  ]);
  for (const row of indicators) {
    assert.equal(row.legalDocumentNumber, legal.documentNumber);
    assert.equal(row.geography, 'COMMUNE_LEVEL');
    assert.equal(indicator(row.code), row);
    assert.equal(row.indicatorReleaseCalendarVerified, false);
    assert.equal(row.publicationObserved, false);
    assert.equal(row.actualReleaseAt, null);
    assert.equal(row.nextCheckAt, null);
  }
});

test('official printed-page locators and measure scopes; no stock-to-movement relabeling', () => {
  assert.deepEqual(indicators.map(row => row.definitionPrintedPages), [[199,200],[200,201],[201,202],[202,203]]);
  assert.deepEqual(indicator('X0201').measurement, ['economic_establishment_count','establishment_worker_stock']);
  assert.match(indicator('X0201').interpretation, /one site in one commune and one level-3/);
  assert.match(indicator('X0201').interpretation, /stock at statistical reference time/);
  assert.deepEqual(indicator('X0202').measurement, ['administrative_establishment_count','institutional_service_establishment_count','administrative_service_worker_stock']);
  assert.match(indicator('X0202').interpretation, /separate definitions/);
  assert.match(indicator('X0202').interpretation, /not all commercial services/);
  assert.match(indicator('X0202').interpretation, /do not establish a joint table/);
  assert.deepEqual(indicator('X0203').measurement, ['participating_individual_economy_household_count','participating_household_members_age_15_plus_reporting_period_count']);
  assert.match(indicator('X0203').interpretation, /all persons aged at least 15/);
  assert.match(indicator('X0203').interpretation, /entirely or mostly/);
  assert.match(indicator('X0203').interpretation, /not a count of individual employed persons/);
  assert.deepEqual(indicator('X0204').measurement, ['enterprise_count','enterprise_worker_stock','sources_of_capital','net_revenue','pre_tax_profit']);
  assert.match(indicator('X0204').interpretation, /Sources of capital include owners’ equity and liabilities/);
  assert.match(indicator('X0204').interpretation, /net revenue is annual sales\/services and designated other revenue less deductions \(not gross turnover\)/);
  assert.match(indicator('X0204').interpretation, /Require original reference time\/period and unit/);
  for (const row of indicators) {
    for (const field of ['household_worker_stock_age_15_plus','capital','turnover','gross_revenue','hires','migration']) {
      assert.equal(row.measurement.includes(field), false);
    }
  }
});

test('X0201 exact establishment-only breakdown and exclusions', () => {
  const row = indicator('X0201');
  assert.deepEqual(row.primaryBreakdowns, [
    { subject: 'economic_establishment_count', fields: ['establishment_type','economic_activity','economic_type'] },
  ]);
  assert.deepEqual(row.establishmentScopeExclusions, [
    'agriculture','forestry','fisheries','communist_party_activity','politico_social_organizations','state_administration','security_defense','compulsory_social_security',
  ]);
  assert.match(row.interpretation, /no worker-by-industry table is implied/);
  for (const code of ['X0202','X0203','X0204']) assert.equal(indicator(code).establishmentScopeExclusions, null);
});

test('primary classification is scoped; X0202 source ambiguity retained, no inferred metric joins', () => {
  assert.deepEqual(indicator('X0202').primaryBreakdowns, [
    { subject: null, sourceHeading: 'Cơ sở kinh tế', fields: ['establishment_type','economic_activity'], status: 'HOLD_AMBIGUOUS_SOURCE_HEADING' },
    { subject: 'administrative_service_worker_stock', fields: ['worker_sex','worker_age_group','worker_education_level'] },
  ]);
  assert.match(indicator('X0202').interpretation, /ambiguous within this indicator and remains unresolved/);
  assert.deepEqual(indicator('X0203').primaryBreakdowns, [
    { subject: null, fields: ['size','economic_activity'], economicActivityCategories: ['agriculture','forestry','fisheries','non_agriculture_forestry_fisheries'] },
  ]);
  assert.deepEqual(indicator('X0204').primaryBreakdowns, [
    { subject: null, fields: ['enterprise_size','economic_activity','economic_type'] },
  ]);
  for (const row of indicators) {
    const fields = row.primaryBreakdowns.flatMap(group => group.fields);
    assert.equal(fields.includes('ownership'), false);
    assert.equal(fields.includes('household_activity'), false);
  }
});

test('exact lookup without aliases, object coercion, or unknown fallback', () => {
  const bad = [null, undefined, 201, '0201', 'x0201', ' X0201', 'X0201 ', 'X0205', 'X02', 'constructor', '__proto__', [], {}, Symbol('X0201'), {toString(){throw new Error('must not coerce')}}];
  for (const key of bad) assert.equal(indicator(key), null);
  for (const key of [...bad, 'X0204', 'nb-annual-17 ', 'HCM-YEARBOOK2026-WEB']) assert.equal(candidate(key), null);
  for (const row of windows) assert.equal(candidate(row.id), row);
});

test('two distinct province calendar documents retain exact source identities and hashes', () => {
  assert.deepEqual(sources.map(row => [row.id,row.provinceCode,row.scheduleYear,row.calendarPdfBytes,row.calendarPdfSha256]), [
    ['hcmc-qd136-2027','79',2027,545028,'7D7EA72735597D35851D13F85BC1A6A3742D23D934D4A593D4DFC403B9AF566B'],
    ['ninh-binh-calendar-2027','37',2027,1868082,'8C70AC662B8B5549B4F7744F18AD9BC26660C882FC0AA22465E8EC548AAFF763'],
  ]);
  assert.equal(sources[0].decisionNumber, '136/QĐ-TKT');
  assert.equal(sources[0].decisionPdfSha256, '595DC747FDFD6279FF2FC5522DDCCC41CE1D6417AB664212A0C9B7CD6E7B7976');
  assert.equal(sources[0].decisionPdfBytes, 1222670);
  assert.equal(sources[1].decisionNumber, null);
  assert.equal(sources[1].decisionDate, null);
  assert.equal(sources[0].calendarPdfUrl,'https://thongkehochiminh.nso.gov.vn/uploads/02.%20lich%20pho%20bien%20tttk_2027_tphcm_20261216081519_9c024c542209470a97d5dee3b1944975.pdf');
  assert.equal(sources[1].calendarPdfUrl,'https://thongkeninhbinh.nso.gov.vn/storage/manager/thong_bao/W7zjyb0-fd132550-4a5c-4691-beab-36592b78914b.pdf');
});

test('all calendar candidate dates preserve published precision, revision and channels only', () => {
  assert.deepEqual(windows.map(row => [row.id,row.sourceId,row.pdfPage,row.section,row.period,row.planned,row.precision,row.channels,row.plannedEditionStatus]), [
    ['hcm-local-final-economic-census2026','hcmc-qd136-2027',35,'D.1','2026','2027-Q1','quarter',['website','print'],'official'],
    ['hcm-enterprise-coop-whitebook2027','hcmc-qd136-2027',35,'D.2','2027 edition','2027-Q1','quarter',['website','print'],'official'],
    ['hcm-yearbook2026-web','hcmc-qd136-2027',21,'C.I.1','2026 edition','2027-06-30','day',['website'],'varies_by_indicator_and_year'],
    ['hcm-yearbook2026-print','hcmc-qd136-2027',21,'C.I.1','2026 edition','2027-Q3','quarter',['print'],'varies_by_indicator_and_year'],
    ['nb-yearbook2026-prelim','ninh-binh-calendar-2027',9,'C.I.1','2026 edition','2027-06','month',['website'],'preliminary'],
    ['nb-yearbook2026-final','ninh-binh-calendar-2027',9,'C.I.1','2026 edition','2027-10','month',['website','print'],'official'],
    ['nb-annual-17','ninh-binh-calendar-2027',10,'C.II.17','2025','2027-06','month',['website','print'],'official'],
  ]);
  // Do not turn legal frequency, day/month/quarter metadata or a planned "official" edition into a release.
  for (const row of windows) {
    assert.deepEqual(row.confirmedIndicatorCodes, []);
    assert.equal(row.communeCoverage, null);
    assert.equal(row.communeIndustryCoverage, null);
    assert.equal(row.publicationObserved, false);
    assert.equal(row.actualReleaseAt, null);
    assert.equal(row.actualPublicationVersion, null);
    assert.equal(row.nextCheckAt, null);
  }
  assert.equal(candidate('nb-local-final-economic-census2026'), null);
});

test('default HOLD, zero observations, no activation, inferred joins or scheduling exports', () => {
  assert.equal(model.schema, 'atlas.commune-indicator-registry/v1');
  assert.equal(model.version, 1);
  assert.equal(model.correctionRevision, 2);
  assert.equal(model.timezone, 'Asia/Ho_Chi_Minh');
  assert.equal(model.status, 'HELD_METADATA_ONLY');
  assert.equal(model.legalSource, legal);
  assert.equal(model.indicators, indicators);
  assert.equal(model.candidateCalendarSources, sources);
  assert.equal(model.candidateCalendar, windows);
  for (const flag of ['enabled','networkAllowed','timerAllowed','databaseAllowed','ingestionAllowed','publicationAllowed','activationAllowed','sourceRightsApproved','inferredJoinsAllowed','inferredMigrationAllowed']) {
    assert.equal(model[flag], false, flag);
  }
  assert.deepEqual(model.observations, []);
  assert.equal(model.nextCheckAt, null);
  assert.deepEqual(Object.keys(registry).sort(), [
    'COMMUNE_CANDIDATE_CALENDAR','COMMUNE_CANDIDATE_CALENDAR_SOURCES','COMMUNE_INDICATOR_LEGAL_SOURCE','COMMUNE_INDICATOR_REGISTRY','COMMUNE_INDICATORS','findCommuneCalendarCandidate','findCommuneIndicator',
  ].sort());
});

test('deep immutable - no in-place grant, observation, mapping, or invalid schedule', () => {
  const verifyFrozen = value => {
    if (value && typeof value === 'object') {
      assert.equal(Object.isFrozen(value), true);
      Object.values(value).forEach(verifyFrozen);
    }
  };
  verifyFrozen(model);
  assert.throws(() => { model.enabled = true; }, TypeError);
  assert.throws(() => { legal.sourceRights = 'APPROVED'; }, TypeError);
  assert.throws(() => model.observations.push({}), TypeError);
  assert.throws(() => { indicator('X0204').cadenceYears = 0; }, TypeError);
  assert.throws(() => { indicator('X0202').primaryBreakdowns[0].subject = 'administrative_establishment_count'; }, TypeError);
  assert.throws(() => indicator('X0201').establishmentScopeExclusions.pop(), TypeError);
  assert.throws(() => { candidate('nb-annual-17').confirmedIndicatorCodes.push('X0204'); }, TypeError);
  assert.throws(() => { candidate('nb-annual-17').actualReleaseAt = '2027-06-01'; }, TypeError);
});
