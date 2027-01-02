// Pinned references only, not source observations or permission to display them.
// No imports, filesystem, transport, scheduler or application entry points.
const freeze = value => {
  if (value && typeof value === 'object') {
    Object.values(value).forEach(freeze);
    Object.freeze(value);
  }
  return value;
};

export const PUBLISHED_FACT_PILOT_REGISTRY = freeze({
  schema: "atlas.published-fact-pilot-registry/v1",
  version: 1,
  status: "HOLD_METADATA_ONLY",
  sourceManifest: {"schema":"atlas-published-fact-pilot-eligibility-manifest-v1","manifestId":"atlas-factual-registry-pilot-eligibility-20270102-hold","sha256":"80D5A1FC0FA0CD55B76914D90C1576DB0AD9A7332F9BC76E432E0FC4651632DD","asOfLocalDate":"2027-01-02","status":"SOURCE_ONLY_ELIGIBILITY_REVIEW_HOLD","evidenceKind":"IMMUTABLE_ELIGIBILITY_MANIFEST_NOT_RAW_PUBLICATION"},
  sourceCount: 4,
  factReferenceCount: 103,
  numericValuesIncluded: false,
  actualVerifiedRows: 0,
  rightsClearedFacts: 0,
  eligibilityClasses: [{"id":"CITED_PUBLISHED_FACT_CANDIDATE","definition":"Limited intrinsic factual aggregate from an official public publication, with exact source context; only eligible for manual review, not granted rights.","requiresManualApproval":true,"accessOrDisplayAllowed":false},{"id":"OPEN_LICENSE_VERIFIED","definition":"Reserved for separately verified actual dataset ID, authorized channel, version and provider licence metadata with permitted use; no such verified dataset in this manifest.","requiresManualApproval":true,"accessOrDisplayAllowed":false},{"id":"DATABASE_SUPPLIED_RESTRICTED","definition":"Data supplied from statistical database or early/specially provided data; route/authority and onward disclosure conditions assessed independently, not treated as public publication.","requiresManualApproval":true,"accessOrDisplayAllowed":false},{"id":"HOLD","definition":"Unknown or contradictory scope, source/rights/provenance, third-party/provider, personal risk or invalid data; no promotion.","requiresManualApproval":true,"accessOrDisplayAllowed":false}],
  legalReferences: [
    {
      id: "statistics-vbhn37-2026",
      instrument: "37/VBHN-VPQH",
      issued: "2026-03-13",
      underlyingAmendmentEffective: "2026-01-01",
      officialRegisterUrl: "https://vanban.chinhphu.vn/?classid=2629&docid=217208&pageid=27160",
      sourceUrl: "https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf?download=1",
      provisions: [{"article":"5(3)","url":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf?download=1#page=5","proof":"VISUAL_PRIMARY","printedPage":62,"pdfPage":5},{"article":"55(1–3),56(2),57(1a)","url":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf?download=1#page=29","proof":"VISUAL_PRIMARY","printedPage":86,"pdfPage":29},{"article":"57(1b,c),58(1–3),59(2–3)","url":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf?download=1#page=30","proof":"VISUAL_PRIMARY","printedPage":87,"pdfPage":30}],
      rawSha256: null,
      cryptographicVerification: false
    },
    {
      id: "ip-vbhn160-2026",
      instrument: "160/2026/VBHN-LQ-VPQH",
      issued: "2026-09-29",
      underlyingAmendmentEffective: "2026-04-01",
      officialRegisterUrl: "https://vanban.chinhphu.vn/?docid=219876&pageid=27160",
      sourceUrl: "https://datafiles.chinhphu.vn/cpp/files/vbpq/2026/10/160-vbhn-vpqh.signed.pdf",
      provisions: [{"article":"14(1,3),15(2,3)","url":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2026/10/160-vbhn-vpqh.signed.pdf#page=14","proof":"VISUAL_PRIMARY","printedPage":14,"pdfPage":14},{"article":"22(2)","url":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2026/10/160-vbhn-vpqh.signed.pdf#page=19","proof":"VISUAL_PRIMARY","printedPage":19,"pdfPage":19}],
      rawSha256: null,
      cryptographicVerification: false
    },
    {
      id: "electronic-transactions-vbhn185-2026",
      instrument: "185/2026/VBHN-LQ-VPQH",
      issued: "2026-12-21",
      versionCaveat: "Consolidated preamble includes amendments with future effective dates 2027-03-01 and 2027-07-01; Article43 text observed without those amendment footnotes. Do not assume all consolidated amendments already effective.",
      officialRegisterUrl: "https://vanban.chinhphu.vn/?classid=2629&docid=220780&orggroupid=1&pageid=27160",
      sourceUrl: "https://datafiles.chinhphu.vn/cpp/files/vbpq/2026/12/185-vbhn-vpqh.signed.pdf",
      provisions: [{"article":"43(1–7)","url":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2026/12/185-vbhn-vpqh.signed.pdf#page=21","proof":"VISUAL_PRIMARY","printedPage":21,"pdfPage":21}],
      rawSha256: null,
      cryptographicVerification: false
    },
    {
      id: "decree194-2025",
      instrument: "194/2025/NĐ-CP",
      issued: "2025-07-03",
      effective: "2025-08-19",
      officialRegisterUrl: "https://congbao.chinhphu.vn/van-ban/nghi-dinh-so-194-2025-nd-cp-45437/57452.htm",
      sourceUrl: "https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/7/45437/57452-1-2025923-924194-2025-nd-cp.pdf?download=1",
      provisions: [{"article":"26(1,2)","url":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/7/45437/57452-1-2025923-924194-2025-nd-cp.pdf?download=1#page=20","proof":"VISUAL_PRIMARY","printedPage":22,"pdfPage":20},{"article":"26(3,4),27(1,2)","url":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/7/45437/57452-1-2025923-924194-2025-nd-cp.pdf?download=1#page=21","proof":"VISUAL_PRIMARY","printedPage":23,"pdfPage":21},{"article":"28(1–3)","url":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/7/45437/57452-1-2025923-924194-2025-nd-cp.pdf?download=1#page=22","proof":"VISUAL_PRIMARY","printedPage":24,"pdfPage":22}],
      rawSha256: null,
      cryptographicVerification: false,
      latestAmendmentRecheckRequiredBeforeUse: true
    },
    {
      id: "nso-decision1043",
      instrument: "1043/QĐ-CTK",
      issued: "2025-08-25",
      effective: "2025-08-25",
      officialRegisterUrl: "https://www.nso.gov.vn/van-ban-phap-ly_gso/",
      sourceUrl: "https://www.nso.gov.vn/wp-content/uploads/2025/08/QD1043-danh-muc-du-lieu-mo-nso-2025.pdf",
      provisions: [{"article":"Decision 1,2","url":"https://www.nso.gov.vn/wp-content/uploads/2025/08/QD1043-danh-muc-du-lieu-mo-nso-2025.pdf#page=1","proof":"OFFICIAL_REGISTER_AND_INDEXED_PRIMARY_TEXT; DIRECT_BYTES_HOLD","pdfPage":1},{"article":"Decision 2,3","url":"https://www.nso.gov.vn/wp-content/uploads/2025/08/QD1043-danh-muc-du-lieu-mo-nso-2025.pdf#page=2","proof":"INDEXED_PRIMARY_TEXT","pdfPage":2},{"article":"Annex I.1, II.1–4","url":"https://www.nso.gov.vn/wp-content/uploads/2025/08/QD1043-danh-muc-du-lieu-mo-nso-2025.pdf#page=3","proof":"INDEXED_PRIMARY_TEXT","pdfPage":3},{"article":"Annex III.2.1,2.2","url":"https://www.nso.gov.vn/wp-content/uploads/2025/08/QD1043-danh-muc-du-lieu-mo-nso-2025.pdf#page=5","proof":"INDEXED_PRIMARY_TEXT","pdfPage":5}],
      rawSha256: null,
      cryptographicVerification: false,
      actualDatasetLicenceObserved: false
    },
    {
      id: "nso-decision963-2026",
      instrument: "963/QĐ-CTK",
      issued: "2026-12-25",
      effective: "2026-12-25",
      officialRegisterUrl: "https://www.nso.gov.vn/van-ban-phap-ly_gso/",
      sourceUrl: "https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf",
      provisions: [{"article":"Decision 2","url":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf#page=1","proof":"OFFICIAL_REGISTER_AND_INDEXED_PRIMARY_TEXT","pdfPage":1},{"article":"Decision 2(2)","url":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf#page=2","proof":"INDEXED_PRIMARY_TEXT","pdfPage":2},{"article":"Regulation 14(3)","url":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf#page=12","proof":"INDEXED_PRIMARY_TEXT","printedPage":10,"pdfPage":12},{"article":"Regulation 20,21(1–3)","url":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf#page=15","proof":"INDEXED_PRIMARY_TEXT","printedPage":13,"pdfPage":15},{"article":"Regulation 21(4,5)","url":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf#page=16","proof":"INDEXED_PRIMARY_TEXT","printedPage":14,"pdfPage":16}],
      rawSha256: null,
      cryptographicVerification: false,
      directPdfBytesAndVisualProof: "HOLD_INACCESSIBLE",
      notOpenLicence: true
    }
  ],
  websiteTermsEvidence: [{"sourceId":"nso-national","url":"https://www.nso.gov.vn/tin-tuc-thong-ke/2026/04/thong-cao-bao-chi-ve-tinh-hinh-lao-dong-viec-lam-quy-i-nam-2026/","observed":"Official footer retains copyright and requests source attribution; no dataset-specific licence identified.","notOpenLicence":true},{"sourceId":"hcmc-aug","url":"https://thongkehochiminh.nso.gov.vn/Economy/Detail/2784?slug=bao-cao-tinh-hinh-kinh-te-xa-hoi-thang-8-nam-2026","observed":"Official footer copyright notice observed; no dataset-specific licence identified.","notOpenLicence":true},{"sourceId":"hcmc-nov","url":"https://thongkehochiminh.nso.gov.vn/Economy/Detail/2848?slug=tinh-hinh-kinh-te-xa-hoi-thanh-pho-ho-chi-minh-thang-11-nam-2026","observed":"Official footer copyright notice observed; no dataset-specific licence identified.","notOpenLicence":true},{"sourceId":"ha-tinh","url":"https://thongkehatinh.nso.gov.vn/tinh-hinh-kinh-te-xa-hoi/139","observed":"No explicit copyright text match or specific dataset licence observed in the checked article; absence does not imply permission.","notOpenLicence":true}],
  sources: [
    {
      sourceId: "ha-tinh-battery",
      immutableEvidence: {"evidenceId":"vn.ha_tinh.42.industrial_battery_output.2026h1.report_176_20260630","schemaField":"schemaVersion","sha256":"EC8F6348698E294708170B6A1BC69B718D1B3E55F7595EEBA2B1B0F3370813A6","status":"SOURCE_ONLY_REVIEW_HOLD","schemaIdentifier":1},
      candidateClass: "CITED_PUBLISHED_FACT_CANDIDATE",
      actualRightsDecision: "HOLD_UNREVIEWED",
      actualOpenLicenceId: null,
      actualOpenLicenceUrl: null,
      publisherDatasetId: null,
      sourceRawPdfSha256: null,
      signatureCryptographicallyVerified: false,
      sourceAcquisitionClass: "PUBLIC_OFFICIAL_PUBLICATION_OBSERVED_NOT_DATABASE_SUPPLIED",
      publication: {"publisher":"Thống kê tỉnh Hà Tĩnh","title":"Tình hình kinh tế - xã hội Quý II và 6 tháng năm 2026 tỉnh Hà Tĩnh","reportNumber":"176/BC-TKT","issueDate":"2026-06-30","catalogueDate":"2026-08-06","catalogueDateIsIssueDate":false,"catalogueUrl":"https://thongkehatinh.nso.gov.vn/tinh-hinh-kinh-te-xa-hoi/139","attachmentUrl":"https://thongkehatinh.nso.gov.vn/storage/manager/report_ktxh/V96iVjr-d2b36168-5c84-4f5c-8ee7-3ed655c0e9a2.pdf","locators":[{"table":"12","pdfPages":[16,17],"printedPages":[43,44]},{"table":"13","pdfPages":[18,19],"printedPages":[45,46]}],"geography":{"level":"province","country":"VN","provinceCode":"42","communeCode":null,"directoryVersion":"19/2025/QĐ-TTg"},"measureScope":"Selected battery product quantity and base-100 source comparison indices; not vehicle-only data.","qualityStatusGroups":[{"sourcePointer":"/selectedTables/0/columns","statuses":["REPORTED_PERFORMED_NOT_FINAL","ESTIMATE","CUMULATIVE_WITH_ESTIMATED_JUNE_NOT_FINAL","SOURCE_REPORTED_INDEX","SOURCE_REPORTED_INDEX"]},{"sourcePointer":"/selectedTables/1/columns","statuses":["REPORTED_PERFORMED_NOT_FINAL","ESTIMATE","SOURCE_REPORTED_INDEX","SOURCE_REPORTED_INDEX"]}],"unitScope":"thousand_kwh (source 1000 Kwh) or tonnes (source Tấn) for levels; percent_ratio_base_100 for comparisons.","visualSourceProof":"OBSERVED_HEADERS_AND_SELECTED_ROWS; source raw bytes and signature not verified","titleBasis":"EVIDENCE_SOURCE_TITLE"},
      termsEvidenceSourceId: "ha-tinh",
      selectedFactCount: 18,
      selectedFactIds: [
        "ha-tinh-battery#/selectedTables/0/rows/0/cells/0",
        "ha-tinh-battery#/selectedTables/0/rows/0/cells/1",
        "ha-tinh-battery#/selectedTables/0/rows/0/cells/2",
        "ha-tinh-battery#/selectedTables/0/rows/0/cells/3",
        "ha-tinh-battery#/selectedTables/0/rows/0/cells/4",
        "ha-tinh-battery#/selectedTables/0/rows/1/cells/0",
        "ha-tinh-battery#/selectedTables/0/rows/1/cells/1",
        "ha-tinh-battery#/selectedTables/0/rows/1/cells/2",
        "ha-tinh-battery#/selectedTables/0/rows/1/cells/3",
        "ha-tinh-battery#/selectedTables/0/rows/1/cells/4",
        "ha-tinh-battery#/selectedTables/1/rows/0/cells/0",
        "ha-tinh-battery#/selectedTables/1/rows/0/cells/1",
        "ha-tinh-battery#/selectedTables/1/rows/0/cells/2",
        "ha-tinh-battery#/selectedTables/1/rows/0/cells/3",
        "ha-tinh-battery#/selectedTables/1/rows/1/cells/0",
        "ha-tinh-battery#/selectedTables/1/rows/1/cells/1",
        "ha-tinh-battery#/selectedTables/1/rows/1/cells/2",
        "ha-tinh-battery#/selectedTables/1/rows/1/cells/3"
      ],
      metadataPointerRules: ["/selectedTables/{tableIndex}/columns/{columnIndex}/{period,kind,valueStatus,unit,comparisonBase}","/selectedTables/{tableIndex}/rows/{rowIndex}/{productId,sourceProductLabel,sourceUnit,typedUnit}","/selectedTables/{tableIndex}/{tableNo,headerPdfPage,dataPdfPage,headerPrintedPage,dataPrintedPage,headerUrl,dataUrl}"],
      excludedSubtrees: ["/separateNarrative","/heldNegativeSource"],
      statusReview: "Resolve exact product/column period and unit, reported vs estimated, raw source fingerprint and prior comparability; no automotive-only inference.",
      noValuesCopied: true,
      displayApproved: false,
      redistributionApproved: false,
      ingestionApproved: false
    },
    {
      sourceId: "hcmc-retail",
      immutableEvidence: {"evidenceId":"minivehicle-hcmc-79-retail-table10-202608-hold","schemaField":"schema","sha256":"4A3362BCF4501281B0F04841FF92E83A06AD62DF922872D2C79DB4DBE3487ED8","status":"SOURCE_ONLY_HOLD","schemaIdentifier":"vn-official-factual-source-evidence-v1"},
      candidateClass: "CITED_PUBLISHED_FACT_CANDIDATE",
      actualRightsDecision: "HOLD_UNREVIEWED",
      actualOpenLicenceId: null,
      actualOpenLicenceUrl: null,
      publisherDatasetId: null,
      sourceRawPdfSha256: null,
      signatureCryptographicallyVerified: false,
      sourceAcquisitionClass: "PUBLIC_OFFICIAL_PUBLICATION_OBSERVED_NOT_DATABASE_SUPPLIED",
      publication: {"publisher":"Thống kê Thành phố Hồ Chí Minh","title":"Báo cáo tình hình kinh tế - xã hội tháng 8 năm 2026","reportNumber":null,"issueDate":null,"catalogueDate":"2026-09-04","catalogueDateIsIssueDate":false,"catalogueUrl":"https://thongkehochiminh.nso.gov.vn/Economy/Detail/2784?slug=bao-cao-tinh-hinh-kinh-te-xa-hoi-thang-8-nam-2026","attachmentUrl":"https://thongkehochiminh.nso.gov.vn/uploads/02.%20So%20lieu_bc_ktxhtphcm_T08_2026.pdf","locators":[{"table":"10","pdfPages":[10],"printedPages":[30]}],"geography":{"level":"province_level_municipality","country":"VN","provinceCode":"79","communeCode":null,"directoryVersion":"19/2025/QĐ-TTg"},"measureScope":"Selected combined retail revenue and source comparison indices; not vehicle unit sales, dealer inventory or parts-only revenue.","qualityStatusGroups":[{"sourcePointer":"/table/columns","statuses":["reported","estimated","estimated","estimated_period_index","estimated_period_index"]}],"unitScope":"billion_VND for revenue; index_base100_same_period_previous_year for comparisons.","visualSourceProof":"OBSERVED_HEADER_AND_SELECTED_ROWS; source raw bytes and signature not verified","titleBasis":"DESCRIPTIVE_CATALOGUE_LABEL"},
      termsEvidenceSourceId: "hcmc-aug",
      selectedFactCount: 15,
      selectedFactIds: [
        "hcmc-retail#/table/rows/0/values/0",
        "hcmc-retail#/table/rows/0/values/1",
        "hcmc-retail#/table/rows/0/values/2",
        "hcmc-retail#/table/rows/0/values/3",
        "hcmc-retail#/table/rows/0/values/4",
        "hcmc-retail#/table/rows/1/values/0",
        "hcmc-retail#/table/rows/1/values/1",
        "hcmc-retail#/table/rows/1/values/2",
        "hcmc-retail#/table/rows/1/values/3",
        "hcmc-retail#/table/rows/1/values/4",
        "hcmc-retail#/table/rows/2/values/0",
        "hcmc-retail#/table/rows/2/values/1",
        "hcmc-retail#/table/rows/2/values/2",
        "hcmc-retail#/table/rows/2/values/3",
        "hcmc-retail#/table/rows/2/values/4"
      ],
      metadataPointerRules: ["/table/columns/{columnIndex}/{periodKind,periodStart,periodEnd,measure,unit,sourceStatus}","/table/rows/{rowIndex}/{rowId,sourceLabel}","/source/locator"],
      excludedSubtrees: ["/negativeEvidence","/table/ocrDiscrepancy"],
      statusReview: "Retain reported July, estimated August/YTD, source units and visual proof; report issue date still HOLD, no simulated geography or historical boundary harmonization.",
      noValuesCopied: true,
      displayApproved: false,
      redistributionApproved: false,
      ingestionApproved: false
    },
    {
      sourceId: "vn-lfs",
      immutableEvidence: {"evidenceId":"minihr-atlas-vn-lfs-q1-2026-core-digital-hold","schemaField":"schema","sha256":"4A295F4329EC320CB058D2024ACD0B9A5A91BB0B713F639F72EE10C6F614CA3E","status":"SOURCE_ONLY_HOLD","schemaIdentifier":"vn-official-factual-source-evidence-v1"},
      candidateClass: "CITED_PUBLISHED_FACT_CANDIDATE",
      actualRightsDecision: "HOLD_UNREVIEWED",
      actualOpenLicenceId: null,
      actualOpenLicenceUrl: null,
      publisherDatasetId: null,
      sourceRawPdfSha256: null,
      signatureCryptographicallyVerified: false,
      sourceAcquisitionClass: "PUBLIC_OFFICIAL_PUBLICATION_OBSERVED_NOT_DATABASE_SUPPLIED",
      publication: {"publisher":"Bộ Tài chính — Cục Thống kê","title":"Thông cáo báo chí về tình hình lao động, việc làm quý I năm 2026","reportNumber":null,"issueDate":"2026-04-04","catalogueDate":null,"catalogueDateIsIssueDate":null,"catalogueUrl":"https://www.nso.gov.vn/tin-tuc-thong-ke/2026/04/thong-cao-bao-chi-ve-tinh-hinh-lao-dong-viec-lam-quy-i-nam-2026/","attachmentUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/04/Thong-cao-bao-chi-lao-dong-viec-lam-Q1.2026.pdf","locators":[{"figure":"5","pdfPages":[4],"printedPages":[4]},{"figure":"6","pdfPages":[5],"printedPages":[5]},{"context":"Q1 2026","pdfPages":[1,3,4],"printedPages":null}],"geography":{"level":"national","country":"VN","provinceCode":null,"communeCode":null,"directoryVersion":null},"measureScope":"Quarterly national labour survey broad-sector employed measures, overlapping core digital industry subset, separate Q1 context; not occupations, skills or individual movement.","qualityStatusGroups":[{"sourcePointer":"/source/publicationQualityStatus","statuses":["NOT_EXPLICITLY_SPECIFIED_FOR_SELECTED_CHARTS"]}],"unitScope":"Source rounded million persons and percent shares; do not derive exact headcounts or add overlapping subset.","visualSourceProof":"OBSERVED_PDF_PAGES_1_3_4_5; source raw bytes and signature not verified","titleBasis":"EVIDENCE_SOURCE_TITLE"},
      termsEvidenceSourceId: "nso-national",
      selectedFactCount: 38,
      selectedFactIds: [
        "vn-lfs#/broadSectorSeries/rows/0/values/0",
        "vn-lfs#/broadSectorSeries/rows/0/values/1",
        "vn-lfs#/broadSectorSeries/rows/0/values/2",
        "vn-lfs#/broadSectorSeries/rows/1/values/0",
        "vn-lfs#/broadSectorSeries/rows/1/values/1",
        "vn-lfs#/broadSectorSeries/rows/1/values/2",
        "vn-lfs#/broadSectorSeries/rows/2/values/0",
        "vn-lfs#/broadSectorSeries/rows/2/values/1",
        "vn-lfs#/broadSectorSeries/rows/2/values/2",
        "vn-lfs#/broadSectorSeries/rows/3/values/0",
        "vn-lfs#/broadSectorSeries/rows/3/values/1",
        "vn-lfs#/broadSectorSeries/rows/3/values/2",
        "vn-lfs#/broadSectorSeries/rows/4/values/0",
        "vn-lfs#/broadSectorSeries/rows/4/values/1",
        "vn-lfs#/broadSectorSeries/rows/4/values/2",
        "vn-lfs#/broadSectorSeries/rows/5/values/0",
        "vn-lfs#/broadSectorSeries/rows/5/values/1",
        "vn-lfs#/broadSectorSeries/rows/5/values/2",
        "vn-lfs#/broadSectorSeries/rows/6/values/0",
        "vn-lfs#/broadSectorSeries/rows/6/values/1",
        "vn-lfs#/broadSectorSeries/rows/6/values/2",
        "vn-lfs#/broadSectorSeries/rows/7/values/0",
        "vn-lfs#/broadSectorSeries/rows/7/values/1",
        "vn-lfs#/broadSectorSeries/rows/7/values/2",
        "vn-lfs#/broadSectorSeries/rows/8/values/0",
        "vn-lfs#/broadSectorSeries/rows/8/values/1",
        "vn-lfs#/broadSectorSeries/rows/8/values/2",
        "vn-lfs#/coreDigitalIndustries/rows/0/personsMillion",
        "vn-lfs#/coreDigitalIndustries/rows/0/sharePercent",
        "vn-lfs#/coreDigitalIndustries/rows/1/personsMillion",
        "vn-lfs#/coreDigitalIndustries/rows/1/sharePercent",
        "vn-lfs#/coreDigitalIndustries/rows/2/personsMillion",
        "vn-lfs#/coreDigitalIndustries/rows/2/sharePercent",
        "vn-lfs#/q1Context/labourForce/value",
        "vn-lfs#/q1Context/employedTotal/value",
        "vn-lfs#/q1Context/broadSectorShares/values/0",
        "vn-lfs#/q1Context/broadSectorShares/values/1",
        "vn-lfs#/q1Context/broadSectorShares/values/2"
      ],
      metadataPointerRules: ["/broadSectorSeries/{unit,sourceDisplayedDecimals,statisticType,sourceLabels}","/broadSectorSeries/rows/{rowIndex}/quarter","/coreDigitalIndustries/{countUnit,shareUnit,countSourceDisplayedDecimals,shareSourceDisplayedDecimals,denominator,grouping}","/coreDigitalIndustries/rows/{rowIndex}/quarter","/q1Context/{period,labourForce,employedTotal,broadSectorShares}"],
      excludedSubtrees: ["/negativeEvidence","/coreDigitalIndustries/sourceIndustryLabels"],
      statusReview: "Publication quality status not assigned by selected charts; independently verify if material, preserve precision, no historical Figure4 ambiguity or digital-subset addition.",
      noValuesCopied: true,
      displayApproved: false,
      redistributionApproved: false,
      ingestionApproved: false
    },
    {
      sourceId: "hcmc-iip",
      immutableEvidence: {"evidenceId":"atlas-hcmc-79-iip-nov2026-industrial-labour-context-hold","schemaField":"schema","sha256":"AD03D4E1945F28843EFEC255D529B7495B055C8CA1B96006206B8CB1FD2007CD","status":"SOURCE_ONLY_HOLD","schemaIdentifier":"vn-official-factual-source-evidence-v1"},
      candidateClass: "CITED_PUBLISHED_FACT_CANDIDATE",
      actualRightsDecision: "HOLD_UNREVIEWED",
      actualOpenLicenceId: null,
      actualOpenLicenceUrl: null,
      publisherDatasetId: null,
      sourceRawPdfSha256: null,
      signatureCryptographicallyVerified: false,
      sourceAcquisitionClass: "PUBLIC_OFFICIAL_PUBLICATION_OBSERVED_NOT_DATABASE_SUPPLIED",
      publication: {"publisher":"Thống kê Thành phố Hồ Chí Minh","title":"Tình hình kinh tế - xã hội thành phố Hồ Chí Minh tháng 11 năm 2026","reportNumber":null,"issueDate":"2026-11-30","catalogueDate":"2026-12-01","catalogueDateIsIssueDate":false,"catalogueUrl":"https://thongkehochiminh.nso.gov.vn/Economy/Detail/2848?slug=tinh-hinh-kinh-te-xa-hoi-thanh-pho-ho-chi-minh-thang-11-nam-2026","attachmentUrl":"https://thongkehochiminh.nso.gov.vn/uploads/02.%20So%20lieu_bc_ktxhtphcm_T11_2026_20261201083543_4e628ecd7a20404d8545610a43fcba15.pdf","contextDocumentUrl":"https://thongkehochiminh.nso.gov.vn/uploads/01.%20Loi%20van_bcktxh_tphcm_t11-2026_signed_20261201083543_2a64857a71f445eca47e2898dbaaf39d.pdf","locators":[{"table":"3","pdfPages":[3],"printedPages":[23]}],"geography":{"level":"province_level_municipality","country":"VN","provinceCode":"79","communeCode":null,"directoryVersion":"19/2025/QĐ-TTg"},"measureScope":"Selected industrial production indices only; companion labour changes excluded.","qualityStatusGroups":[{"sourcePointer":"/productionIndex/columns","statuses":["NOT_EXPLICIT_IN_TABLE","ESTIMATED_NOVEMBER_PER_NARRATIVE","ESTIMATED_NOVEMBER_PER_NARRATIVE","NOT_EXPLICIT_IN_TABLE"]}],"unitScope":"index_base100_compared_period; not count or increase without separate conversion.","visualSourceProof":"OBSERVED_APPENDIX_TABLE_AND_COMPANION_CONTEXT; source raw bytes and signature not verified","titleBasis":"DESCRIPTIVE_CATALOGUE_LABEL"},
      termsEvidenceSourceId: "hcmc-nov",
      selectedFactCount: 32,
      selectedFactIds: [
        "hcmc-iip#/productionIndex/rows/0/values/0",
        "hcmc-iip#/productionIndex/rows/0/values/1",
        "hcmc-iip#/productionIndex/rows/0/values/2",
        "hcmc-iip#/productionIndex/rows/0/values/3",
        "hcmc-iip#/productionIndex/rows/1/values/0",
        "hcmc-iip#/productionIndex/rows/1/values/1",
        "hcmc-iip#/productionIndex/rows/1/values/2",
        "hcmc-iip#/productionIndex/rows/1/values/3",
        "hcmc-iip#/productionIndex/rows/2/values/0",
        "hcmc-iip#/productionIndex/rows/2/values/1",
        "hcmc-iip#/productionIndex/rows/2/values/2",
        "hcmc-iip#/productionIndex/rows/2/values/3",
        "hcmc-iip#/productionIndex/rows/3/values/0",
        "hcmc-iip#/productionIndex/rows/3/values/1",
        "hcmc-iip#/productionIndex/rows/3/values/2",
        "hcmc-iip#/productionIndex/rows/3/values/3",
        "hcmc-iip#/productionIndex/rows/4/values/0",
        "hcmc-iip#/productionIndex/rows/4/values/1",
        "hcmc-iip#/productionIndex/rows/4/values/2",
        "hcmc-iip#/productionIndex/rows/4/values/3",
        "hcmc-iip#/productionIndex/rows/5/values/0",
        "hcmc-iip#/productionIndex/rows/5/values/1",
        "hcmc-iip#/productionIndex/rows/5/values/2",
        "hcmc-iip#/productionIndex/rows/5/values/3",
        "hcmc-iip#/productionIndex/rows/6/values/0",
        "hcmc-iip#/productionIndex/rows/6/values/1",
        "hcmc-iip#/productionIndex/rows/6/values/2",
        "hcmc-iip#/productionIndex/rows/6/values/3",
        "hcmc-iip#/productionIndex/rows/7/values/0",
        "hcmc-iip#/productionIndex/rows/7/values/1",
        "hcmc-iip#/productionIndex/rows/7/values/2",
        "hcmc-iip#/productionIndex/rows/7/values/3"
      ],
      metadataPointerRules: ["/productionIndex/columns/{columnIndex}/{currentPeriod,comparisonPeriod,comparison,sourceStatus}","/productionIndex/{measure,unit,sourceDisplayedDecimals}","/productionIndex/rows/{rowIndex}/{rowId,sourceLabel,level}","/productionIndex/locator"],
      excludedSubtrees: ["/industrialEnterpriseLabour","/heldDetailedLabourStatements"],
      statusReview: "November estimate from companion report, October/YTD source status not explicit; do not substitute IIP for workforce or infer growth/stock/units.",
      noValuesCopied: true,
      displayApproved: false,
      redistributionApproved: false,
      ingestionApproved: false
    }
  ],
  manualReview: {"status":"REQUIRED_NOT_RECEIVED","receiptId":null,"reviewDecision":null,"reviewedAt":null,"reviewerRole":null,"licenceProof":null,"sourceImmutableRawBytesProof":null,"approvedFactIds":[],"approvedAudience":null,"currentLawAndTermsRecheckRequired":true,"requiredEvidence":["Authorized reviewer role and signed/recorded review decision, reviewed date, exact approved selected fact IDs and immutable evidence SHA","Publisher authority, official public source route, release URL/anchor, report/catalogue/revision identity separate, actual date and exact source bytes SHA, signature proof where applicable","Scope and measure, reference/comparison period, units and decimal/currency/scale, geography/code/edition, source denominator and classification, original published completeness status as materially applicable","Exact source facts and source-level quality/revision check, explicit missing/unreadable/contradictory conditions held; no correction without official revision","Visible attribution within later display, cited publisher/document/page/version; independently designed display without copying protected source arrangement, prose, maps, charts or logos","Specific legal/rights classification and current source terms review; actual dataset open licence and authorized channel when claiming open data; separate central permission/authority for database-supplied onward use","Privacy and combination-risk review, no individual/company-specific sensitive statistical records, no cross-tenant or demographic inference, no actual movements derived from margins","Reviewed intended audience and use, independent approval of exact read-only factual display; separate written authority for bulk distribution, API collection, job, public publication, model training or DB ingestion"],"failClosed":"Missing, changed or contradictory provenance, scope/quality, rights, review receipt or audience remains HOLD; eligibility is not an approval or a source/rights conclusion."},
  gates: {"enabled":false,"rightsApproved":false,"displayApproved":false,"redistributionApproved":false,"sourceContact":false,"network":false,"write":false,"database":false,"job":false,"timer":false,"polling":false,"ingestion":false,"activation":false,"publicRelease":false,"modelTraining":false,"rawDataCopied":false,"personalDataStored":false,"forecast":false,"flowInference":false,"geographicAllocation":false},
  negativeCases: ["Publication on official site without actual dataset licence does not imply OPEN_LICENSE_VERIFIED","Catalogue family label or open API label is not actual dataset licence/endpoint authority","Third-party ads or provider reports do not inherit NSO catalogue permissions","Database-supplied or early-supplied statistics cannot be marked public-fact on that basis alone","Do not copy protected graphic/table arrangement or full source body even if numeric facts are independently reviewable","Do not use simulated geography, unknown comparison periods, contradictory rows, missing-as-zero, or source-rounded values as exact person counts","No inferred actual employment migration, hires, ward allocations or tenant operational statistics"],
  queueSummary: {"priorEvidenceFiles":78,"pilotFiles":4,"secondaryOfficialAggregateReviewFiles":25,"metadataLegalDesignQaOnlyFiles":14,"otherSourceSpecificHoldFiles":35,"rightsClearedFiles":0,"rightsClearedFacts":0,"appActivatedFacts":0}
});

// Input is an already-parsed JSON object. A different source, pointer, status, or
// receipt requires a separately reviewed revision, not an in-place promotion.
function sameJson(actual, expected) {
  if (Object.is(actual, expected)) return true;
  if (!actual || !expected || typeof actual !== 'object' || typeof expected !== 'object' ||
      Object.getPrototypeOf(actual) !== Object.getPrototypeOf(expected)) return false;
  const keys = Reflect.ownKeys(expected);
  if (Reflect.ownKeys(actual).length !== keys.length) return false;
  return keys.every(key => {
    const got = Object.getOwnPropertyDescriptor(actual, key);
    const want = Object.getOwnPropertyDescriptor(expected, key);
    return got && Object.hasOwn(got, 'value') && got.enumerable === want.enumerable &&
      sameJson(got.value, want.value);
  });
}

export function reviewPublishedFactPilotRegistry(candidate) {
  let matches = false;
  try { matches = sameJson(candidate, PUBLISHED_FACT_PILOT_REGISTRY); } catch { /* fail closed */ }
  return freeze({
    status: 'HOLD_METADATA_ONLY',
    reason: matches ? 'EXACT_PINNED_REFERENCES_MANUAL_RECEIPT_REQUIRED' : 'REGISTRY_IDENTITY_OR_SHAPE_MISMATCH',
    exactPinnedMetadata: matches,
    sourceCount: matches ? PUBLISHED_FACT_PILOT_REGISTRY.sourceCount : 0,
    factReferenceCount: matches ? PUBLISHED_FACT_PILOT_REGISTRY.factReferenceCount : 0,
    actualVerifiedRows: 0,
    rightsClearedFacts: 0,
    displayApproved: false,
    manualReceiptRequired: true,
    gates: { ...PUBLISHED_FACT_PILOT_REGISTRY.gates }
  });
}
