import { useQueryClient } from '@tanstack/react-query';
import moment from 'moment-timezone';
import { useCallback, useMemo } from 'react';
import { FilterBuilderTag } from 'Components/Filter/Builder/FilterBuilderRowValue';
import { Filter, FilterBuilderProp } from 'Filters/Filter';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import {
  filterBuilderTypes,
  filterBuilderValueTypes,
  sortDirections,
} from 'Helpers/Props';
import { FilterType } from 'Helpers/Props/filterTypes';
import getFilterTypePredicate from 'Helpers/Props/getFilterTypePredicate';
import { SortDirection } from 'Helpers/Props/sortDirections';
import sortByProp from 'Utilities/Array/sortByProp';
import dateFilterPredicate from 'Utilities/Date/dateFilterPredicate';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import getPublisher, { getPublisherNames } from 'Utilities/Series/getPublisher';
import translate from 'Utilities/String/translate';
import getSeriesMonitored, {
  withSelectedEditionMonitored,
} from './getSeriesMonitored';
import Series, { Statistics, Volume } from './Series';
import SeriesEditorPayload from './SeriesEditorPayload';
import { useSeriesOptions } from './seriesOptionsStore';
import { CONTINUING_STATUSES, ENDED_STATUSES } from './SeriesStatus';
import { SERIES_TYPE_LABELS } from './seriesTypeLabels';

export const FILTERS: Filter[] = [
  {
    key: 'all',
    label: () => translate('All'),
    filters: [],
  },
  {
    key: 'monitored',
    label: () => translate('MonitoredOnly'),
    filters: [
      {
        key: 'monitored',
        value: [true],
        type: 'equal',
      },
    ],
  },
  {
    key: 'unmonitored',
    label: () => translate('UnmonitoredOnly'),
    filters: [
      {
        key: 'monitored',
        value: [false],
        type: 'equal',
      },
    ],
  },
  {
    key: 'continuing',
    label: () => translate('ContinuingOnly'),
    filters: [
      {
        key: 'status',
        value: CONTINUING_STATUSES,
        type: 'equal',
      },
    ],
  },
  {
    key: 'hiatus',
    label: () => translate('HiatusOnly'),
    filters: [
      {
        key: 'status',
        value: 'hiatus',
        type: 'equal',
      },
    ],
  },
  {
    key: 'ended',
    label: () => translate('EndedOnly'),
    filters: [
      {
        key: 'status',
        value: ENDED_STATUSES,
        type: 'equal',
      },
    ],
  },
  {
    key: 'missing',
    label: () => translate('MissingWorks'),
    filters: [
      {
        key: 'missing',
        value: [true],
        type: 'equal',
      },
    ],
  },
  {
    key: 'hiddenEditions',
    label: () => translate('HiddenEditions'),
    filters: [
      {
        key: 'hiddenEditions',
        value: [true],
        type: 'equal',
      },
    ],
  },
];

const SORT_PREDICATES = {
  status: (item: Series, _: SortDirection) => {
    let result = 0;

    if (getSeriesMonitored(item)) {
      result += 2;
    }

    if (CONTINUING_STATUSES.includes(item.status)) {
      result++;
    }

    return result;
  },

  sizeOnDisk: (item: Series, _: SortDirection) => {
    return item.statistics?.sizeOnDisk ?? 0;
  },

  averageSizePerWork: (item: Series, _: SortDirection) => {
    const fileCount = item.statistics?.fileCount ?? 0;

    return fileCount > 0 ? (item.statistics?.sizeOnDisk ?? 0) / fileCount : 0;
  },

  publishers: (item: Series, _: SortDirection) => {
    return getPublisher(item, item.language)?.toLowerCase() ?? '';
  },

  nextReleasing: (item: Series, direction: SortDirection) => {
    const { nextReleasing } = item;

    if (nextReleasing) {
      return moment(nextReleasing).unix();
    }

    return direction === sortDirections.DESCENDING ? 0 : Number.MAX_VALUE;
  },

  previousReleasing: (item: Series, direction: SortDirection) => {
    const { previousReleasing } = item;

    if (previousReleasing) {
      return moment(previousReleasing).unix();
    }

    return direction === sortDirections.DESCENDING
      ? Number.MAX_VALUE * -1
      : Number.MAX_VALUE;
  },

  workProgress: (item: Series, _: SortDirection) => {
    const statistics = item.statistics;

    const chapterCount = statistics?.chapterCount ?? 0;
    const workFileCount = statistics?.workFileCount ?? 0;

    const progress = chapterCount ? (workFileCount / chapterCount) * 100 : 100;

    return progress + chapterCount / 1000000;
  },

  chapterCount: (item: Series, _: SortDirection) => {
    return item.statistics?.totalChapterCount ?? 0;
  },

  volumeCount: (item: Series, _: SortDirection) => {
    return item.statistics?.volumeCount ?? 0;
  },

  originalLanguage: (item: Series, _: SortDirection) => {
    const { originalLanguage } = item;

    return originalLanguage?.name ?? '';
  },

  language: (item: Series, _: SortDirection) => {
    const { language } = item;

    return language?.name ?? '';
  },

  seriesType: (item: Series, _: SortDirection) => {
    return translate(SERIES_TYPE_LABELS[item.seriesType] ?? 'Unknown');
  },

  ratings: (item: Series, _: SortDirection) => {
    const { ratings } = item;

    return ratings.value ?? 0;
  },

  monitorNewItems: (item: Series, _: SortDirection) => {
    return ['none', 'inEdition', 'all'].indexOf(item.monitorNewItems);
  },
} as const;

const FILTER_PREDICATES = {
  monitored: (item: Series, filterValue: boolean, type: FilterType) =>
    getFilterTypePredicate(type)(getSeriesMonitored(item), filterValue),

  workProgress: (item: Series, filterValue: number, type: FilterType) => {
    const { statistics } = item;
    const chapterCount = statistics?.chapterCount ?? 0;
    const workFileCount = statistics?.workFileCount ?? 0;

    const progress = chapterCount ? (workFileCount / chapterCount) * 100 : 100;

    const predicate = getFilterTypePredicate(type);
    return predicate(progress, filterValue);
  },

  missing: (item: Series, _filterValue: boolean, _: FilterType) => {
    const { statistics } = item;
    const chapterCount = statistics?.chapterCount ?? 0;
    const workFileCount = statistics?.workFileCount ?? 0;
    return chapterCount - workFileCount > 0;
  },

  hiddenEditions: (item: Series, filterValue: boolean, type: FilterType) =>
    getFilterTypePredicate(type)(
      (item.statistics?.hiddenEditionsMonitored ?? 0) > 0,
      filterValue
    ),

  nextReleasing: (
    item: Series,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.nextReleasing, filterValue, type);
  },

  previousReleasing: (
    item: Series,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.previousReleasing, filterValue, type);
  },

  added: (
    item: Series,
    filterValue: string | { time: string; value: number },
    type: FilterType
  ) => {
    return dateFilterPredicate(item.added, filterValue, type);
  },

  ratings: (item: Series, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const value = item.ratings.value ?? 0;
    return predicate(value * 10, filterValue);
  },

  ratingVotes: (item: Series, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const votes = item.ratings.votes ?? 0;
    return predicate(votes, filterValue);
  },

  originalLanguage: (item: Series, filterValue: string, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const languageName = item.originalLanguage?.name ?? '';
    return predicate(languageName, filterValue);
  },

  publishers: (item: Series, filterValue: string[], type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    return predicate(getPublisherNames(item), filterValue);
  },

  releaseGroups: (item: Series, filterValue: string[], type: FilterType) => {
    const releaseGroups = item.statistics?.releaseGroups ?? [];
    const predicate = getFilterTypePredicate(type);
    return predicate(releaseGroups, filterValue);
  },

  releaseTypes: (item: Series, filterValue: string[], type: FilterType) => {
    const releaseTypes = item.statistics?.releaseTypes ?? [];
    const predicate = getFilterTypePredicate(type);
    return predicate(releaseTypes, filterValue);
  },

  workFileQualities: (
    item: Series,
    filterValue: number[],
    type: FilterType
  ) => {
    const workFileQualities = (item.statistics?.workFileQualities ?? []).map(
      (q) => q.id
    );
    const predicate = getFilterTypePredicate(type);
    return predicate(workFileQualities, filterValue);
  },

  volumeCount: (item: Series, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const volumeCount = item.statistics?.volumeCount ?? 0;
    return predicate(volumeCount, filterValue);
  },

  sizeOnDisk: (item: Series, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const sizeOnDisk = item.statistics?.sizeOnDisk ?? 0;
    return predicate(sizeOnDisk, filterValue);
  },

  averageSizePerWork: (item: Series, filterValue: number, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const fileCount = item.statistics?.fileCount ?? 0;
    const averageSize =
      fileCount > 0 ? (item.statistics?.sizeOnDisk ?? 0) / fileCount : 0;
    return predicate(averageSize, filterValue);
  },

  hasMissingVolume: (item: Series, filterValue: boolean, type: FilterType) => {
    const predicate = getFilterTypePredicate(type);
    const { volumes = [] } = item;

    const hasMissingVolume = volumes.some((volume) => {
      const { volumeNumber } = volume;
      const statistics = volume.statistics;
      const workFileCount = statistics?.workFileCount ?? 0;
      const chapterCount = statistics?.chapterCount ?? 0;
      const totalChapterCount = statistics?.totalChapterCount ?? 0;

      return (
        volumeNumber > 0 &&
        totalChapterCount > 0 &&
        chapterCount === totalChapterCount &&
        workFileCount === 0
      );
    });

    return predicate(hasMissingVolume, filterValue);
  },

  volumesMonitoredStatus: (
    item: Series,
    filterValue: string,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const { volumes = [] } = item;

    const { monitoredCount, unmonitoredCount } = volumes.reduce(
      (acc, { volumeNumber, monitored }) => {
        if (volumeNumber <= 0) {
          return acc;
        }

        if (monitored) {
          acc.monitoredCount++;
        } else {
          acc.unmonitoredCount++;
        }

        return acc;
      },
      { monitoredCount: 0, unmonitoredCount: 0 }
    );

    let volumesMonitoredStatus = 'partial';

    if (monitoredCount === 0) {
      volumesMonitoredStatus = 'none';
    } else if (unmonitoredCount === 0) {
      volumesMonitoredStatus = 'all';
    }

    return predicate(volumesMonitoredStatus, filterValue);
  },

  worksMonitoredStatus: (
    item: Series,
    filterValue: string,
    type: FilterType
  ) => {
    const predicate = getFilterTypePredicate(type);
    const { volumes, statistics = {} as Statistics } = item;
    const { monitoredChapterCount = 0, totalChapterCount = 0 } = statistics;
    const specials = volumes?.find((s) => s.volumeNumber === 0);

    // The monitored count and total count include specials, but those areskipped
    // for volumes monitored status so we should to exclude them here too.

    const monitoredCount =
      monitoredChapterCount -
      (specials?.statistics?.monitoredChapterCount ?? 0);

    const totalCount =
      totalChapterCount - (specials?.statistics?.totalChapterCount ?? 0);

    let worksMonitoredStatus = 'partial';

    if (monitoredCount === 0) {
      worksMonitoredStatus = 'none';
    } else if (totalCount - monitoredCount === 0) {
      worksMonitoredStatus = 'all';
    }

    return predicate(worksMonitoredStatus, filterValue);
  },
} as const;

export const FILTER_BUILDER: FilterBuilderProp<Series>[] = [
  {
    name: 'monitored',
    label: () => translate('Monitored'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'hiddenEditions',
    label: () => translate('HiddenEditions'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'status',
    label: () => translate('Status'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.SERIES_STATUS,
  },
  {
    name: 'ordering',
    label: () => translate('Ordering'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.ORDERING,
  },
  {
    name: 'seriesType',
    label: () => translate('Type'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.SERIES_TYPES,
  },
  {
    name: 'title',
    label: () => translate('Title'),
    type: filterBuilderTypes.STRING,
  },
  {
    name: 'publishers',
    label: () => translate('Publishers'),
    type: filterBuilderTypes.ARRAY,
    optionsSelector: function (items: ReadonlyArray<Series>) {
      const tagList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, series) => {
          getPublisherNames(series).forEach((publisher) => {
            if (!acc.some((tag) => tag.id === publisher)) {
              acc.push({
                id: publisher,
                name: publisher,
              });
            }
          });

          return acc;
        },
        []
      );

      return tagList.sort(sortByProp('name'));
    },
  },
  {
    name: 'qualityProfileId',
    label: () => translate('QualityProfile'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.QUALITY_PROFILE,
  },
  {
    name: 'editionProfileId',
    label: () => translate('EditionProfile'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.EDITION_PROFILE,
  },
  {
    name: 'nextReleasing',
    label: () => translate('NextRelease'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'previousReleasing',
    label: () => translate('PreviousRelease'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'added',
    label: () => translate('Added'),
    type: filterBuilderTypes.DATE,
    valueType: filterBuilderValueTypes.DATE,
  },
  {
    name: 'volumeCount',
    label: () => translate('VolumeCount'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'workProgress',
    label: () => translate('WorkProgress'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'path',
    label: () => translate('Path'),
    type: filterBuilderTypes.STRING,
  },
  {
    name: 'rootFolderPath',
    label: () => translate('RootFolderPath'),
    type: filterBuilderTypes.EXACT,
  },
  {
    name: 'sizeOnDisk',
    label: () => translate('SizeOnDisk'),
    type: filterBuilderTypes.NUMBER,
    valueType: filterBuilderValueTypes.BYTES,
  },
  {
    name: 'averageSizePerWork',
    label: () => translate('AverageSizePerWork'),
    type: filterBuilderTypes.NUMBER,
    valueType: filterBuilderValueTypes.BYTES,
  },
  {
    name: 'genres',
    label: () => translate('Genres'),
    type: filterBuilderTypes.ARRAY,
    optionsSelector: function (items: ReadonlyArray<Series>) {
      const tagList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, series) => {
          series.genres.forEach((genre) => {
            acc.push({
              id: genre,
              name: genre,
            });
          });

          return acc;
        },
        []
      );

      return tagList.sort(sortByProp('name'));
    },
  },
  {
    name: 'originalLanguage',
    label: () => translate('OriginalLanguage'),
    type: filterBuilderTypes.EXACT,
    optionsSelector: function (items: ReadonlyArray<Series>) {
      const languageList = items.reduce<FilterBuilderTag<string, string>[]>(
        (acc, series) => {
          if (series.originalLanguage) {
            acc.push({
              id: series.originalLanguage.name,
              name: series.originalLanguage.name,
            });
          }

          return acc;
        },
        []
      );

      return languageList.sort(sortByProp('name'));
    },
  },
  {
    name: 'releaseGroups',
    label: () => translate('ReleaseGroups'),
    type: filterBuilderTypes.ARRAY,
  },
  {
    name: 'releaseTypes',
    label: () => translate('ReleaseTypes'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.RELEASE_TYPES,
  },
  {
    name: 'workFileQualities',
    label: () => translate('WorkFileQualities'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.QUALITY,
  },
  {
    name: 'ratings',
    label: () => translate('Rating'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'ratingVotes',
    label: () => translate('RatingVotes'),
    type: filterBuilderTypes.NUMBER,
  },
  {
    name: 'contentRating',
    label: () => translate('Certification'),
    type: filterBuilderTypes.EXACT,
  },
  {
    name: 'tags',
    label: () => translate('Tags'),
    type: filterBuilderTypes.ARRAY,
    valueType: filterBuilderValueTypes.TAG,
  },
  {
    name: 'hasMissingVolume',
    label: () => translate('HasMissingVolume'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'volumesMonitoredStatus',
    label: () => translate('VolumesMonitoredStatus'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.MONITORED_STATUS,
  },
  {
    name: 'worksMonitoredStatus',
    label: () => translate('WorksMonitoredStatus'),
    type: filterBuilderTypes.EXACT,
    valueType: filterBuilderValueTypes.MONITORED_STATUS,
  },
  {
    name: 'year',
    label: () => translate('Year'),
    type: filterBuilderTypes.NUMBER,
  },
];

const DEFAULT_SERIES: Series[] = [];

const useSeries = () => {
  const { data, ...result } = useApiQuery<Series[]>({
    path: '/series',
    queryOptions: {
      staleTime: 5 * 60 * 1000,
      gcTime: Infinity,
    },
  });

  const seriesMap = useMemo(() => {
    if (!data) {
      return new Map<number, Series>();
    }

    return new Map<number, Series>(data.map((series) => [series.id, series]));
  }, [data]);

  return {
    ...result,
    data: data ?? DEFAULT_SERIES,
    seriesMap,
  };
};

export default useSeries;

export const useSeriesIndex = () => {
  const { selectedFilterKey, sortKey, sortDirection } = useSeriesOptions();
  const { data: seriesData = [], ...queryResult } = useSeries();
  const customFilters = useCustomFiltersList('series');

  const data = useMemo(() => {
    return clientSideFilterAndSort<
      Series,
      typeof FILTER_PREDICATES,
      typeof SORT_PREDICATES
    >(seriesData, {
      selectedFilterKey,
      filters: FILTERS,
      filterPredicates: FILTER_PREDICATES,
      customFilters,
      sortKey: sortKey as keyof Series,
      sortDirection,
      secondarySortKey: 'sortTitle',
      secondarySortDirection: 'ascending',
      sortPredicates: SORT_PREDICATES,
    });
  }, [customFilters, seriesData, selectedFilterKey, sortKey, sortDirection]);

  return {
    ...queryResult,
    data: data.data,
    totalItems: data.totalItems,
  };
};

export const useHasSeries = () => {
  const { data: seriesData = [] } = useSeries();

  return useMemo(() => {
    return seriesData.length > 0;
  }, [seriesData]);
};

export const useSingleSeries = (seriesId?: number) => {
  const { seriesMap } = useSeries();

  return useMemo(() => {
    if (!seriesId) {
      return undefined;
    }

    return seriesMap.get(seriesId);
  }, [seriesMap, seriesId]);
};

export const useMultipleSeries = (seriesIds: number[]) => {
  const { seriesMap } = useSeries();

  return useMemo(() => {
    if (seriesIds.length === 0) {
      return DEFAULT_SERIES;
    }

    return seriesIds.reduce((acc: Series[], seriesId) => {
      const series = seriesMap.get(seriesId);

      if (series) {
        acc.push(series);
      }

      return acc;
    }, []);
  }, [seriesMap, seriesIds]);
};

interface SaveSeriesPayload extends Partial<Series> {
  id: number;
}

interface SaveSeriesRequest extends Omit<SaveSeriesPayload, 'volumes'> {
  volumes?: Omit<Volume, 'statistics'>[];
}

interface DeleteSeriesPayload {
  deleteFiles?: boolean;
  addImportListExclusion?: boolean;
}

interface ToggleVolumeMonitoredPayload {
  workId: number;
  monitored: boolean;
}

interface UpdateSeriesMonitorPayload {
  series: {
    id: number;
    monitored?: boolean;
    volumes?: {
      workId: number;
      monitored: boolean;
    }[];
  }[];
  monitoringOptions?: {
    monitor: string;
  };
}

interface BulkDeleteSeriesPayload {
  seriesIds: number[];
  deleteFiles?: boolean;
  addImportListExclusion?: boolean;
}

interface SaveSeriesEditorPayload extends SeriesEditorPayload {
  seriesIds: number[];
  tags?: number[];
  applyTags?: string;
}

export const useSaveSeries = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Series,
    SaveSeriesRequest,
    {
      data: SaveSeriesRequest;
      moveFiles: boolean;
      afterSave?: (updatedSeries: Series) => void;
    }
  >({
    path: '/series',
    method: 'PUT',
    getRequest: ({ data, moveFiles }) => ({
      body: data,
      queryParams: { moveFiles },
    }),
    mutationOptions: {
      onSuccess: (updatedSeries, { afterSave }) => {
        afterSave?.(updatedSeries);

        const previousSeries = queryClient
          .getQueryData<Series[]>(['/series'])
          ?.find((series) => series.id === updatedSeries.id);

        if (
          previousSeries &&
          (previousSeries.selectedCollectionId !==
            updatedSeries.selectedCollectionId ||
            previousSeries.editionProfileId !== updatedSeries.editionProfileId)
        ) {
          queryClient.invalidateQueries({ queryKey: ['/work'] });
        }

        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) => {
          if (!oldSeries) {
            return oldSeries;
          }

          return oldSeries.map((series) => {
            if (series.id === updatedSeries.id) {
              return {
                ...series,
                ...updatedSeries,
              };
            }

            return series;
          });
        });
      },
    },
  });

  const saveSeries = useCallback(
    (
      {
        alternateTitles,
        images,
        volumes,
        statistics,
        translations,
        ...payload
      }: SaveSeriesPayload,
      moveFiles = false,
      afterSave?: (updatedSeries: Series) => void
    ) => {
      mutate({
        data: {
          ...payload,
          volumes: volumes?.map(({ statistics, ...volume }) => volume),
        },
        moveFiles,
        afterSave,
      });
    },
    [mutate]
  );

  return {
    saveSeries,
    isSaving: isPending,
    saveError: error,
  };
};

export const useDeleteSeries = (
  seriesId: number,
  options: DeleteSeriesPayload
) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<unknown, void>({
    path: `/series/${seriesId}`,
    queryParams: {
      ...options,
    },
    method: 'DELETE',
    mutationOptions: {
      onSuccess: () => {
        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) => {
          if (!oldSeries) {
            return oldSeries;
          }

          return oldSeries.filter((series) => series.id !== seriesId);
        });
      },
    },
  });

  return {
    deleteSeries: mutate,
    isDeleting: isPending,
    deleteError: error,
  };
};

export { default as useToggleSeriesMonitored } from './useToggleSeriesMonitored';

export const useToggleVolumeMonitored = (seriesId: number) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Volume,
    ToggleVolumeMonitoredPayload
  >({
    path: `/series/${seriesId}/volume`,
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedVolume) => {
        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) => {
          if (!oldSeries) {
            return oldSeries;
          }

          return oldSeries.map((series) => {
            if (series.id === seriesId) {
              return {
                ...series,
                volumes: series.volumes.map((volume) => {
                  if (volume.workId === updatedVolume.workId) {
                    return {
                      ...volume,
                      monitored: updatedVolume.monitored,
                    };
                  }

                  return volume;
                }),
              };
            }

            return series;
          });
        });

        queryClient.invalidateQueries({
          queryKey: ['/work', { seriesId }],
        });
      },
    },
  });

  return {
    toggleVolumeMonitored: mutate,
    isTogglingVolumeMonitored: isPending,
    toggleVolumeMonitoredError: error,
  };
};

export const useUpdateSeriesMonitor = (shouldFetchWorksAfterUpdate = false) => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    void,
    UpdateSeriesMonitorPayload
  >({
    path: '/volumePass',
    method: 'POST',
    mutationOptions: {
      onSuccess: (_, variables) => {
        queryClient.invalidateQueries({ queryKey: ['/calendar'] });

        if (shouldFetchWorksAfterUpdate) {
          variables.series.forEach((s) => {
            queryClient.invalidateQueries({
              queryKey: ['/work', { seriesId: s.id }],
            });
          });
        }

        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) => {
          if (!oldSeries) {
            return oldSeries;
          }

          const updatedSeriesById = new Map(
            variables.series.map((s) => [s.id, s])
          );

          return oldSeries.map((series) => {
            const updatedSeries = updatedSeriesById.get(series.id);
            const monitored =
              variables.monitoringOptions?.monitor === 'none'
                ? false
                : updatedSeries?.monitored;

            if (!updatedSeries) {
              return series;
            }

            return {
              ...series,
              collections: withSelectedEditionMonitored(series, monitored),
              volumes: series.volumes.map((volume) => {
                const updatedVolume = updatedSeries.volumes?.find(
                  (s) => s.workId === volume.workId
                );

                if (updatedVolume) {
                  return {
                    ...volume,
                    monitored: updatedVolume.monitored,
                  };
                }

                return volume;
              }),
            };
          });
        });
      },
    },
  });

  return {
    updateSeriesMonitor: mutate,
    isUpdatingSeriesMonitor: isPending,
    updateSeriesMonitorError: error,
  };
};

export const useSaveSeriesEditor = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    Series[],
    SaveSeriesEditorPayload
  >({
    path: '/series/editor',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (updatedSeries, { monitored, editionProfileId }) => {
        queryClient.invalidateQueries({ queryKey: ['/calendar'] });

        if (editionProfileId !== undefined) {
          queryClient.invalidateQueries({ queryKey: ['/series'] });
          queryClient.invalidateQueries({ queryKey: ['/work'] });

          return;
        }

        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) => {
          if (!oldSeries) {
            return oldSeries;
          }

          const updatedSeriesById = new Map(
            updatedSeries.map((updated) => [updated.id, updated])
          );

          return oldSeries.map((series) => {
            const updatedSeriesData = updatedSeriesById.get(series.id);

            if (updatedSeriesData) {
              const {
                alternateTitles,
                images,
                rootFolderPath,
                statistics,
                volumes,
                collections,
                ...propsToUpdate
              } = updatedSeriesData;
              return {
                ...series,
                ...propsToUpdate,
                collections: withSelectedEditionMonitored(series, monitored),
              };
            }

            return series;
          });
        });
      },
    },
  });

  return {
    saveSeriesEditor: mutate,
    isSavingSeriesEditor: isPending,
    saveSeriesEditorError: error,
  };
};

export const useBulkDeleteSeries = () => {
  const queryClient = useQueryClient();

  const { mutate, isPending, error } = useApiMutation<
    void,
    BulkDeleteSeriesPayload
  >({
    path: '/series/editor',
    method: 'DELETE',
    mutationOptions: {
      onSuccess: (_, variables) => {
        const seriesIds = new Set(variables.seriesIds);

        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) => {
          if (!oldSeries) {
            return oldSeries;
          }

          return oldSeries.filter((series) => !seriesIds.has(series.id));
        });
      },
    },
  });

  return {
    bulkDeleteSeries: mutate,
    isBulkDeleting: isPending,
    bulkDeleteError: error,
  };
};
