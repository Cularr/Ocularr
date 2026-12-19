import Column from 'Components/Table/Column';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { SeriesStatusGroup } from 'Series/SeriesStatus';
import translate from 'Utilities/String/translate';

export type ShowStatusMode = SeriesStatusGroup;

export interface SeriesOptions {
  selectedFilterKey: string | number;
  sortKey: string;
  sortDirection: 'ascending' | 'descending';
  view: string;
  columns: Column[];
  posterOptions: {
    detailedProgressBar: boolean;
    size: 'small' | 'medium' | 'large';
    showTitle: boolean;
    showMonitored: boolean;
    showQualityProfile: boolean;
    showTags: boolean;
    showSearchAction: boolean;
    showStatuses: ShowStatusMode[];
  };
  overviewOptions: {
    detailedProgressBar: boolean;
    size: 'small' | 'medium' | 'large';
    showMonitored: boolean;
    showPublisher: boolean;
    showQualityProfile: boolean;
    showPreviousReleasing: boolean;
    showAdded: boolean;
    showVolumeCount: boolean;
    showPath: boolean;
    showSizeOnDisk: boolean;
    showTags: boolean;
    showSearchAction: boolean;
  };
  tableOptions: {
    showBanners: boolean;
    showSearchAction: boolean;
  };
  deleteOptions: {
    addImportListExclusion: boolean;
  };
}

const { useOptions, useOption, setOptions, setOption, setSort, getOptions } =
  createOptionsStore<SeriesOptions>('series_options', () => {
    return {
      selectedFilterKey: 'all',
      sortKey: 'sortTitle',
      sortDirection: 'ascending',
      secondarySortKey: 'sortTitle',
      secondarySortDirection: 'ascending',
      view: 'posters',
      posterOptions: {
        detailedProgressBar: true,
        size: 'large',
        showTitle: false,
        showMonitored: true,
        showQualityProfile: true,
        showTags: false,
        showSearchAction: false,
        showStatuses: ['deleted'],
      },
      overviewOptions: {
        detailedProgressBar: true,
        size: 'medium',
        showMonitored: true,
        showPublisher: true,
        showQualityProfile: true,
        showPreviousReleasing: false,
        showAdded: false,
        showVolumeCount: true,
        showPath: false,
        showSizeOnDisk: false,
        showTags: false,
        showSearchAction: false,
      },
      tableOptions: {
        showBanners: false,
        showSearchAction: false,
      },
      deleteOptions: {
        addImportListExclusion: false,
      },
      columns: [
        {
          name: 'status',
          label: '',
          columnLabel: () => translate('Status'),
          isSortable: true,
          isVisible: true,
          isModifiable: 'disabled',
        },
        {
          name: 'sortTitle',
          label: () => translate('SeriesTitle'),
          isSortable: true,
          isVisible: true,
          isModifiable: 'disabled',
        },
        {
          name: 'ordering',
          label: () => translate('Ordering'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'seriesType',
          label: () => translate('Type'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'publishers',
          label: () => translate('Publisher'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'qualityProfileId',
          label: () => translate('QualityProfile'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'editionProfileId',
          label: () => translate('EditionProfile'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'nextReleasing',
          label: () => translate('NextRelease'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'previousReleasing',
          label: () => translate('PreviousRelease'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'originalCountry',
          label: () => translate('OriginalCountry'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'originalLanguage',
          label: () => translate('OriginalLanguage'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'added',
          label: () => translate('Added'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'volumeCount',
          label: () => translate('Volumes'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'volumeFolder',
          label: () => translate('VolumeFolder'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'workProgress',
          label: () => translate('Works'),
          isSortable: true,
          isVisible: true,
        },
        {
          name: 'chapterCount',
          label: () => translate('WorkCount'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'latestVolume',
          label: () => translate('LatestVolume'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'year',
          label: () => translate('Year'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'path',
          label: () => translate('Path'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'sizeOnDisk',
          label: () => translate('SizeOnDisk'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'averageSizePerWork',
          label: () => translate('AverageSize'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'genres',
          label: () => translate('Genres'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'ratings',
          label: () => translate('Rating'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'contentRating',
          label: () => translate('Certification'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'releaseGroups',
          label: () => translate('ReleaseGroups'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'releaseTypes',
          label: () => translate('ReleaseTypes'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'workFileQualities',
          label: () => translate('WorkFileQualities'),
          isSortable: false,
          isVisible: false,
        },
        {
          name: 'tags',
          label: () => translate('Tags'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'monitorNewItems',
          label: () => translate('MonitorNewVolumes'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'language',
          label: () => translate('Language'),
          isSortable: true,
          isVisible: false,
        },
        {
          name: 'actions',
          label: '',
          columnLabel: () => translate('Actions'),
          isVisible: true,
          isModifiable: 'disabled',
        },
      ],
    };
  });

export const useSeriesOptions = useOptions;
export const setSeriesOptions = setOptions;
export const useSeriesOption = useOption;
export const setSeriesOption = setOption;
export const setSeriesSort = setSort;

export const useSeriesPosterOptions = () => useOption('posterOptions');

export const setSeriesPosterOptions = (
  options: Partial<SeriesOptions['posterOptions']>
) => {
  const currentOptions = getOptions().posterOptions;
  setSeriesOption('posterOptions', { ...currentOptions, ...options });
};

export const useSeriesOverviewOptions = () => useOption('overviewOptions');

export const setSeriesOverviewOptions = (
  options: Partial<SeriesOptions['overviewOptions']>
) => {
  const currentOptions = getOptions().overviewOptions;
  setSeriesOption('overviewOptions', { ...currentOptions, ...options });
};

export const useSeriesTableOptions = () => useOption('tableOptions');

export const setSeriesTableOptions = (
  options: Partial<SeriesOptions['tableOptions']>
) => {
  const currentOptions = getOptions().tableOptions;
  setSeriesOption('tableOptions', { ...currentOptions, ...options });
};

export const useSeriesDeleteOptions = () => useOption('deleteOptions');

export const setSeriesDeleteOptions = (
  options: Partial<SeriesOptions['deleteOptions']>
) => {
  const currentOptions = getOptions().deleteOptions;
  setSeriesOption('deleteOptions', { ...currentOptions, ...options });
};
