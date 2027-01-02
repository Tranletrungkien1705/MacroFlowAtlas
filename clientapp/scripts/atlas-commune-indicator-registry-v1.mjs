// TT148 commune indicator definitions and candidate publication windows only. Nothing runs on import.
const freeze = value => {
  if (value && typeof value === 'object') {
    Object.values(value).forEach(freeze);
    Object.freeze(value);
  }
  return value;
};

export const COMMUNE_INDICATOR_LEGAL_SOURCE = freeze({
  documentNumber: '148/2026/TT-BTC',
  publisher: 'Bộ Tài chính',
  signedDate: '2026-10-07',
  effectiveDate: '2026-12-01',
  catalogueUrl: 'https://vanban.chinhphu.vn/?classid=1&docid=219905&pageid=27160',
  publishedSignedPdfUrl: 'https://congbaocdn.chinhphu.vn/180507251028987904/2026/10/20/470779-1792403807_v1_1792458212_signed.pdf#page=183',
  locator: 'Gazette 558, 2026-10-20; Appendix II, printed pages 189, 199–203 (X0201–X0204)',
  verification: 'OFFICIAL_PUBLISHED_SIGNED_TEXT_OBSERVED',
  documentSha256: null,
  signatureCryptographicallyVerified: false,
  sourceRights: 'HOLD_REVIEW_REQUIRED',
});

const indicator = (code, cadenceYears, label, definitionPrintedPages, measurement, primaryBreakdowns, interpretation, establishmentScopeExclusions = null) => ({
  code,
  legalDocumentNumber: COMMUNE_INDICATOR_LEGAL_SOURCE.documentNumber,
  geography: 'COMMUNE_LEVEL',
  cadenceYears,
  label,
  definitionPrintedPages,
  measurement,
  primaryBreakdowns,
  interpretation,
  establishmentScopeExclusions,
  indicatorReleaseCalendarVerified: false,
  publicationObserved: false,
  actualReleaseAt: null,
  nextCheckAt: null,
});

export const COMMUNE_INDICATORS = freeze([
  indicator('X0201', 5, 'Cơ sở kinh tế và lao động', [199, 200],
    ['economic_establishment_count', 'establishment_worker_stock'],
    [{ subject: 'economic_establishment_count', fields: ['establishment_type', 'economic_activity', 'economic_type'] }],
    'The defined establishment has one site in one commune and one level-3 economic activity. Workers are a stock at statistical reference time, including part-time, contractual, unpaid family, outsourced and managed waiting workers. The published primary breakdown is for establishment counts; no worker-by-industry table is implied.',
    ['agriculture', 'forestry', 'fisheries', 'communist_party_activity', 'politico_social_organizations', 'state_administration', 'security_defense', 'compulsory_social_security']),
  indicator('X0202', 5, 'Cơ sở hành chính, sự nghiệp và lao động', [200, 201],
    ['administrative_establishment_count', 'institutional_service_establishment_count', 'administrative_service_worker_stock'],
    [
      { subject: null, sourceHeading: 'Cơ sở kinh tế', fields: ['establishment_type', 'economic_activity'], status: 'HOLD_AMBIGUOUS_SOURCE_HEADING' },
      { subject: 'administrative_service_worker_stock', fields: ['worker_sex', 'worker_age_group', 'worker_education_level'] },
    ],
    'Administrative establishments and institutional service establishments have separate definitions. The former concerns the specified administrative sector; the latter concerns institutional activities such as education, science, health, culture and associations, not all commercial services. Worker stocks include staff and contract workers, including managed waiting workers. The published establishment heading is ambiguous within this indicator and remains unresolved; separate worker breakdowns do not establish a joint table.'),
  indicator('X0203', 5, 'Hộ kinh tế cá thể nông, lâm nghiệp và thủy sản; số người trong hộ', [201, 202],
    ['participating_individual_economy_household_count', 'participating_household_members_age_15_plus_reporting_period_count'],
    [{ subject: null, fields: ['size', 'economic_activity'], economicActivityCategories: ['agriculture', 'forestry', 'fisheries', 'non_agriculture_forestry_fisheries'] }],
    'The household indicator concerns individual-economy households with workers participating in agriculture, forestry or fisheries; households whose workers are entirely or mostly in those activities are separately described in the definition. The legal labor definition counts all persons aged at least 15 in those participating households in the reporting period; it is not a count of individual employed persons. Source primary breakdowns are size and economic activity including the category outside agriculture, forestry and fisheries; do not assign them to a metric or infer transitions without its actual table.'),
  indicator('X0204', 1, 'Doanh nghiệp: số lượng, lao động, nguồn vốn, doanh thu thuần và lợi nhuận trước thuế', [202, 203],
    ['enterprise_count', 'enterprise_worker_stock', 'sources_of_capital', 'net_revenue', 'pre_tax_profit'],
    [{ subject: null, fields: ['enterprise_size', 'economic_activity', 'economic_type'] }],
    'Enterprise employment is a stock at statistical reference time; it includes full-time/part-time, contractual, unpaid family, outsourced and managed waiting workers. Sources of capital include owners’ equity and liabilities; net revenue is annual sales/services and designated other revenue less deductions (not gross turnover); pre-tax profit is annual profit before corporate income tax. Require original reference time/period and unit. Enterprise attribution is not proven worksite or residence.'),
]);

// These are official province-level document schedules, NOT calendars for the four indicator codes.
export const COMMUNE_CANDIDATE_CALENDAR_SOURCES = freeze([
  {
    id: 'hcmc-qd136-2027', provinceCode: '79', scheduleYear: 2027,
    publisher: 'Thống kê Thành phố Hồ Chí Minh',
    decisionNumber: '136/QĐ-TKT', decisionDate: '2026-12-14',
    catalogueUpdatedDate: '2026-12-16',
    catalogueUrl: 'https://thongkehochiminh.nso.gov.vn/Blog/Detail/2849?slug=quyet-dinh-so-136qd-tkt-ngay-14-thang-12-nam-2026-ve-viec-ban-hanh-lich-pho-bien-thong-tin-thong-ke-nam-2027-cua-thong-ke-thanh-pho-ho-chi-minh',
    calendarPdfUrl: 'https://thongkehochiminh.nso.gov.vn/uploads/02.%20lich%20pho%20bien%20tttk_2027_tphcm_20261216081519_9c024c542209470a97d5dee3b1944975.pdf',
    calendarPdfSha256: '7D7EA72735597D35851D13F85BC1A6A3742D23D934D4A593D4DFC403B9AF566B',
    calendarPdfBytes: 545028,
    decisionPdfUrl: 'https://thongkehochiminh.nso.gov.vn/uploads/01.%20quyet%20dinh%20ban%20hanh%20lich%20pbtttk_2027_20261216081519_21c93fafbf12453b899a774ee24a7b37.pdf',
    decisionPdfSha256: '595DC747FDFD6279FF2FC5522DDCCC41CE1D6417AB664212A0C9B7CD6E7B7976',
    decisionPdfBytes: 1222670,
    verifiedFromPriorEvidenceOn: '2027-01-01',
  },
  {
    id: 'ninh-binh-calendar-2027', provinceCode: '37', scheduleYear: 2027,
    publisher: 'Thống kê tỉnh Ninh Bình',
    decisionNumber: null, decisionDate: null,
    cataloguePublishedAt: '2026-12-14T15:19:00+07:00',
    catalogueUrl: 'https://thongkeninhbinh.nso.gov.vn/thong-bao/34',
    calendarPdfUrl: 'https://thongkeninhbinh.nso.gov.vn/storage/manager/thong_bao/W7zjyb0-fd132550-4a5c-4691-beab-36592b78914b.pdf',
    calendarPdfSha256: '8C70AC662B8B5549B4F7744F18AD9BC26660C882FC0AA22465E8EC548AAFF763',
    calendarPdfBytes: 1868082,
    verifiedFromPriorEvidenceOn: '2027-01-01',
  },
]);

const candidate = (id, sourceId, pdfPage, section, title, period, planned, precision, channels, plannedEditionStatus) => ({
  id, sourceId, pdfPage, section, title, period,
  planned, precision, channels, plannedEditionStatus,
  confirmedIndicatorCodes: [],
  communeCoverage: null,
  communeIndustryCoverage: null,
  publicationObserved: false,
  actualReleaseAt: null,
  actualPublicationVersion: null,
  nextCheckAt: null,
});

export const COMMUNE_CANDIDATE_CALENDAR = freeze([
  candidate('hcm-local-final-economic-census2026','hcmc-qd136-2027',35,'D.1','Tổng điều tra kinh tế 2026: kết quả chính thức',
    '2026','2027-Q1','quarter',['website','print'],'official'),
  candidate('hcm-enterprise-coop-whitebook2027','hcmc-qd136-2027',35,'D.2','Sách trắng Doanh nghiệp và Hợp tác xã 2027',
    '2027 edition','2027-Q1','quarter',['website','print'],'official'),
  candidate('hcm-yearbook2026-web','hcmc-qd136-2027',21,'C.I.1','Niên giám thống kê 2026',
    '2026 edition','2027-06-30','day',['website'],'varies_by_indicator_and_year'),
  candidate('hcm-yearbook2026-print','hcmc-qd136-2027',21,'C.I.1','Niên giám thống kê 2026',
    '2026 edition','2027-Q3','quarter',['print'],'varies_by_indicator_and_year'),
  candidate('nb-yearbook2026-prelim','ninh-binh-calendar-2027',9,'C.I.1','Niên giám thống kê Ninh Bình 2026',
    '2026 edition','2027-06','month',['website'],'preliminary'),
  candidate('nb-yearbook2026-final','ninh-binh-calendar-2027',9,'C.I.1','Niên giám thống kê Ninh Bình 2026',
    '2026 edition','2027-10','month',['website','print'],'official'),
  candidate('nb-annual-17','ninh-binh-calendar-2027',10,'C.II.17','Thống kê doanh nghiệp',
    '2025','2027-06','month',['website','print'],'official'),
]);

export const COMMUNE_INDICATOR_REGISTRY = freeze({
  schema: 'atlas.commune-indicator-registry/v1',
  version: 1,
  status: 'HELD_METADATA_ONLY',
  correctionRevision: 2,
  legalSource: COMMUNE_INDICATOR_LEGAL_SOURCE,
  indicators: COMMUNE_INDICATORS,
  candidateCalendarSources: COMMUNE_CANDIDATE_CALENDAR_SOURCES,
  candidateCalendar: COMMUNE_CANDIDATE_CALENDAR,
  timezone: 'Asia/Ho_Chi_Minh',
  enabled: false,
  networkAllowed: false,
  timerAllowed: false,
  databaseAllowed: false,
  ingestionAllowed: false,
  publicationAllowed: false,
  activationAllowed: false,
  sourceRightsApproved: false,
  inferredJoinsAllowed: false,
  inferredMigrationAllowed: false,
  observations: [],
  nextCheckAt: null,
  reviewNotes: [
    'Cadence defines statistical frequency, not a due date; the document schedule is not an indicator-level release calendar.',
    'Do not convert a month or quarter to a specific day/hour. Even a day-precision planned date is not an observed release; calendar holiday rules may shift it.',
    'Ninh Bình calendar PDF page 16 (printed 14), section D, has no named item for the local economic census report. Its release date remains unknown.',
    'No geographic boundary recast, missing-value substitution, addition across potentially overlapping universes, or joint classification without an exact source table. Do not fill an absent metric-to-breakdown mapping or silently correct the ambiguous X0202 source heading.',
    'Do not treat a late or revised schedule as actual publication, or infer migration, new hires, job offers or origin-destination flows from stocks.',
  ],
});

export const findCommuneIndicator = code =>
  typeof code === 'string' ? COMMUNE_INDICATORS.find(row => row.code === code) ?? null : null;

export const findCommuneCalendarCandidate = id =>
  typeof id === 'string' ? COMMUNE_CANDIDATE_CALENDAR.find(row => row.id === id) ?? null : null;
