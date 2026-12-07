/**
 * Cấu hình hệ thống bản đồ nền v4:
 * - Khi máy chủ có MAPTILER_API_KEY (hoặc người dùng dán key cá nhân), mở khóa 5 lớp MapTiler HD Retina (@2x 512px)
 * - Khi không có key, giữ nguyên Esri Dark / Satellite / Topo / Light làm fallback 0-key tức thì.
 */

export const STORAGE_BASEMAP_ID = 'macroflow_v4_basemap_id';
export const STORAGE_CUSTOM_PROVIDER = 'macroflow_map_api_provider';
export const STORAGE_CUSTOM_KEY = 'macroflow_map_api_key';

export const MAPTILER_STYLES = [
  {
    id: 'maptiler-dataviz-dark',
    styleSlug: 'dataviz-dark',
    label: 'MapTiler Dataviz Dark (@2x HD — Khuyên dùng cho Dòng chảy Kinh tế)',
    shortLabel: 'Dataviz Dark',
    badge: 'HD @2x',
    isDark: true
  },
  {
    id: 'maptiler-hybrid',
    styleSlug: 'hybrid',
    label: 'MapTiler Vệ tinh Hybrid (@2x HD)',
    shortLabel: 'Vệ tinh HD',
    badge: 'HD @2x',
    isDark: true
  },
  {
    id: 'maptiler-ocean',
    styleSlug: 'ocean',
    label: 'MapTiler Đại dương Ocean (@2x HD)',
    shortLabel: 'Đại dương',
    badge: 'HD @2x',
    isDark: false
  },
  {
    id: 'maptiler-streets-dark',
    styleSlug: 'streets-v2-dark',
    label: 'MapTiler Đêm Streets Dark (@2x HD)',
    shortLabel: 'Đêm HD',
    badge: 'HD @2x',
    isDark: true
  },
  {
    id: 'maptiler-backdrop',
    styleSlug: 'backdrop',
    label: 'MapTiler Sáng Backdrop (@2x HD)',
    shortLabel: 'Sáng HD',
    badge: 'HD @2x',
    isDark: false
  }
];

export const FREE_BASEMAPS = [
  {
    id: 'esri-dark',
    label: 'Đêm Vĩ mô Sắc nét (Esri Dark Canvas · 0 Key)',
    shortLabel: 'Đêm Vĩ mô',
    badge: '0 Key',
    isDark: true,
    layers: [
      {
        url: 'https://server.arcgisonline.com/ArcGIS/rest/services/Canvas/World_Dark_Gray_Base/MapServer/tile/{z}/{y}/{x}',
        options: {
          attribution: 'Tiles &copy; Esri &mdash; Esri, DeLorme, NAVTEQ | MacroFlow Atlas v4',
          maxZoom: 16
        }
      }
    ]
  },
  {
    id: 'esri-satellite',
    label: 'Vệ tinh Trái Đất (Esri · 0 Key)',
    shortLabel: 'Vệ tinh',
    badge: '0 Key',
    isDark: true,
    layers: [
      {
        url: 'https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}',
        options: {
          attribution: 'Tiles &copy; Esri &mdash; Source: Esri, Maxar, Earthstar Geographics',
          maxZoom: 18
        }
      },
      {
        url: 'https://services.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{z}/{y}/{x}',
        options: {
          attribution: 'Labels &copy; Esri',
          maxZoom: 18,
          opacity: 0.94
        }
      }
    ]
  },
  {
    id: 'esri-topo',
    label: 'Địa hình Relief (Esri · 0 Key)',
    shortLabel: 'Địa hình',
    badge: '0 Key',
    isDark: false,
    layers: [
      {
        url: 'https://server.arcgisonline.com/ArcGIS/rest/services/World_Topo_Map/MapServer/tile/{z}/{y}/{x}',
        options: {
          attribution: 'Tiles &copy; Esri World Topographic Map',
          maxZoom: 18
        }
      }
    ]
  },
  {
    id: 'esri-light',
    label: 'Bản đồ Sáng (Esri Streets · 0 Key)',
    shortLabel: 'Sáng',
    badge: '0 Key',
    isDark: false,
    layers: [
      {
        url: 'https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}',
        options: {
          attribution: 'Tiles &copy; Esri World Street Map',
          maxZoom: 18
        }
      }
    ]
  }
];

export const FREE_API_PROVIDERS = [
  {
    id: 'openfreemap',
    name: 'OpenFreeMap (0 Key · Không giới hạn)',
    freeQuota: 'Miễn phí vĩnh viễn, không cần đăng ký hay thẻ',
    signupUrl: 'https://openfreemap.org/',
    requiresKey: false,
    description: 'Dự án mã nguồn mở chạy tile OSM toàn cầu miễn phí không cần API key.'
  },
  {
    id: 'maptiler_dark',
    name: 'MapTiler Cloud — Dataviz Dark (@2x 512px · 100k lượt/tháng)',
    freeQuota: '100,000 map loads / tháng miễn phí',
    signupUrl: 'https://cloud.maptiler.com/account/keys/',
    requiresKey: true,
    description: 'Bản đồ Retina 512px chuyên dụng cho trực quan hóa dữ liệu tài chính và dòng chảy.'
  },
  {
    id: 'maptiler_hybrid',
    name: 'MapTiler Cloud — Satellite Hybrid (@2x 512px)',
    freeQuota: '100,000 map loads / tháng miễn phí',
    signupUrl: 'https://cloud.maptiler.com/account/keys/',
    requiresKey: true,
    description: 'Ảnh vệ tinh siêu nét kèm biên giới và nhãn hành chính đa ngôn ngữ.'
  },
  {
    id: 'stadia_dark',
    name: 'Stadia Maps — Alidade Smooth Dark (200k tiles/tháng)',
    freeQuota: '200,000 tiles / tháng miễn phí',
    signupUrl: 'https://client.stadiamaps.com/dashboard/',
    requiresKey: true,
    description: 'Nền tối Alidade Smooth Dark cho bản đồ dữ liệu tài chính.'
  },
  {
    id: 'esri_dev',
    name: 'Esri ArcGIS Developer Free (2M tiles/tháng)',
    freeQuota: '2,000,000 basemap tiles / tháng miễn phí',
    signupUrl: 'https://developers.arcgis.com/sign-up/',
    requiresKey: true,
    description: 'Hạn mức miễn phí lớn từ ArcGIS Platform với dữ liệu đường phố & vệ tinh.'
  }
];

const LEGACY_BASEMAP_ALIAS = {
  dark: 'esri-dark',
  satellite: 'esri-satellite',
  topo: 'esri-topo',
  light: 'esri-light'
};

export function getAvailableBasemaps(hasMapTilerOrKey) {
  const hasMapTiler =
    typeof hasMapTilerOrKey === 'boolean'
      ? hasMapTilerOrKey
      : Boolean((hasMapTilerOrKey || '').trim());
  if (hasMapTiler) {
    return MAPTILER_STYLES;
  }
  return FREE_BASEMAPS;
}

export function resolveBasemapLayers(
  basemapId,
  customProvider,
  customApiKey,
  hasServerMapTiler = false,
  tileProxyPrefix = '/api/v1/map/tiles'
) {
  const normalizedId = LEGACY_BASEMAP_ALIAS[basemapId] || basemapId;
  const serverActive = typeof hasServerMapTiler === 'boolean'
    ? hasServerMapTiler
    : Boolean((hasServerMapTiler || '').trim());
  const cleanPrefix = (tileProxyPrefix || '/api/v1/map/tiles').replace(/\/+$/, '');
  const personalMapTilerKey =
    (customProvider === 'maptiler_dark' || customProvider === 'maptiler_hybrid')
      ? (customApiKey || '').trim()
      : '';

  const mtStyle = MAPTILER_STYLES.find((s) => s.id === normalizedId);
  if (mtStyle) {
    if (serverActive) {
      return {
        isDark: mtStyle.isDark,
        isRetinaHd: true,
        layers: [
          {
            url: `${cleanPrefix}/${mtStyle.styleSlug}/{z}/{x}/{y}`,
            options: {
              attribution: '&copy; MapTiler &copy; OpenStreetMap contributors | MacroFlow Atlas v4',
              maxZoom: 18,
              tileSize: 256
            }
          }
        ]
      };
    }
    if (personalMapTilerKey) {
      return {
        isDark: mtStyle.isDark,
        isRetinaHd: true,
        layers: [
          {
            url: `https://api.maptiler.com/maps/${mtStyle.styleSlug}/256/{z}/{x}/{y}@2x.png?key=${encodeURIComponent(personalMapTilerKey)}`,
            options: {
              attribution: '&copy; MapTiler &copy; OpenStreetMap contributors | MacroFlow Atlas v4',
              maxZoom: 19,
              tileSize: 256
            }
          }
        ]
      };
    }
    // Fallback an toàn nếu không có key máy chủ hay key cá nhân
    const fb = mtStyle.isDark ? FREE_BASEMAPS[0] : FREE_BASEMAPS[3];
    return { isDark: fb.isDark, isRetinaHd: false, layers: fb.layers };
  }

  if (normalizedId === 'custom') {
    const key = (customApiKey || '').trim();
    if (customProvider === 'maptiler_dark' && key) {
      return {
        isDark: true,
        isRetinaHd: true,
        layers: [
          {
            url: `https://api.maptiler.com/maps/dataviz-dark/256/{z}/{x}/{y}@2x.png?key=${encodeURIComponent(key)}`,
            options: { attribution: '&copy; MapTiler &copy; OpenStreetMap', maxZoom: 19 }
          }
        ]
      };
    }
    if (customProvider === 'maptiler_hybrid' && key) {
      return {
        isDark: true,
        isRetinaHd: true,
        layers: [
          {
            url: `https://api.maptiler.com/maps/hybrid/256/{z}/{x}/{y}@2x.png?key=${encodeURIComponent(key)}`,
            options: { attribution: '&copy; MapTiler &copy; OpenStreetMap', maxZoom: 19 }
          }
        ]
      };
    }
    if (customProvider === 'stadia_dark' && key) {
      return {
        isDark: true,
        isRetinaHd: false,
        layers: [
          {
            url: `https://tiles.stadiamaps.com/tiles/alidade_smooth_dark/{z}/{x}/{y}{r}.png?api_key=${encodeURIComponent(key)}`,
            options: { attribution: '&copy; Stadia Maps &copy; OpenMapTiles &copy; OSM', maxZoom: 19 }
          }
        ]
      };
    }
    if (customProvider === 'esri_dev' && key) {
      return {
        isDark: true,
        isRetinaHd: false,
        layers: [
          {
            url: 'https://server.arcgisonline.com/ArcGIS/rest/services/Canvas/World_Dark_Gray_Base/MapServer/tile/{z}/{y}/{x}',
            options: { attribution: '&copy; Esri ArcGIS', maxZoom: 16 }
          },
          {
            url: 'https://server.arcgisonline.com/ArcGIS/rest/services/Canvas/World_Dark_Gray_Reference/MapServer/tile/{z}/{y}/{x}',
            options: { attribution: '&copy; Esri', maxZoom: 16 }
          }
        ]
      };
    }
    return {
      isDark: false,
      isRetinaHd: false,
      layers: [
        {
          url: 'https://tile.openstreetmap.org/{z}/{x}/{y}.png',
          options: { attribution: '&copy; OpenStreetMap / OpenFreeMap', maxZoom: 19 }
        }
      ]
    };
  }

  const found = FREE_BASEMAPS.find((b) => b.id === normalizedId) || FREE_BASEMAPS[0];
  return { isDark: found.isDark, isRetinaHd: false, layers: found.layers };
}
