import { keepPreviousData } from '@tanstack/react-query';
import { useEffect, useMemo } from 'react';
import { Filter, FilterBuilderProp } from 'Filters/Filter';
import { useCustomFiltersList } from 'Filters/useCustomFilters';
import usePage from 'Helpers/Hooks/usePage';
import usePagedApiQuery from 'Helpers/Hooks/usePagedApiQuery';
import { filterBuilderValueTypes } from 'Helpers/Props';
import findSelectedFilters from 'Utilities/Filter/findSelectedFilters';
import translate from 'Utilities/String/translate';
import { setWorkQueryKey } from 'Work/useWork';
import Work from 'Work/Work';
import { useMissingOptions } from './missingOptionsStore';

export const FILTERS: Filter[] = [
  {
    key: 'monitored',
    label: () => translate('Monitored'),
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
    label: () => translate('Unmonitored'),
    filters: [
      {
        key: 'monitored',
        value: [false],
        type: 'equal',
      },
    ],
  },
  {
    key: 'excludeSpecials',
    label: () => translate('ExcludeExtras'),
    filters: [
      {
        key: 'includeSpecials',
        value: [false],
        type: 'equal',
      },
    ],
  },
];

export const FILTER_BUILDER: FilterBuilderProp<Work>[] = [
  {
    name: 'monitored',
    label: () => translate('Monitored'),
    type: 'equal',
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'includeSpecials',
    label: () => translate('IncludeExtras'),
    type: 'equal',
    valueType: filterBuilderValueTypes.BOOL,
  },
  {
    name: 'seriesIds',
    label: () => translate('Series'),
    type: 'equal',
    valueType: filterBuilderValueTypes.SERIES,
  },
  {
    name: 'qualityProfileIds',
    label: () => translate('QualityProfile'),
    type: 'equal',
    valueType: filterBuilderValueTypes.QUALITY_PROFILE,
  },
  {
    name: 'seriesType',
    label: () => translate('SeriesType'),
    type: 'equal',
    valueType: filterBuilderValueTypes.SERIES_TYPES,
  },
  {
    name: 'ordering',
    label: () => translate('Ordering'),
    type: 'equal',
    valueType: filterBuilderValueTypes.ORDERING,
  },
  {
    name: 'kind',
    label: () => translate('Kind'),
    type: 'equal',
    valueType: filterBuilderValueTypes.WORK_KIND,
  },
  {
    name: 'seriesTags',
    label: () => translate('Tags'),
    type: 'contains',
    valueType: filterBuilderValueTypes.TAG,
  },
];

const useMissing = () => {
  const { page, goToPage } = usePage('missing');
  const { pageSize, selectedFilterKey, sortKey, sortDirection } =
    useMissingOptions();
  const customFilters = useCustomFiltersList('wanted.missing');

  const filters = useMemo(() => {
    return findSelectedFilters(selectedFilterKey, FILTERS, customFilters);
  }, [selectedFilterKey, customFilters]);

  const { isPlaceholderData, queryKey, ...query } = usePagedApiQuery<Work>({
    path: '/wanted/missing',
    page,
    pageSize,
    filters,
    sortKey,
    sortDirection,
    queryOptions: {
      placeholderData: keepPreviousData,
    },
  });

  useEffect(() => {
    if (!isPlaceholderData) {
      setWorkQueryKey('wanted.missing', queryKey);
    }
  }, [isPlaceholderData, queryKey]);

  return {
    ...query,
    goToPage,
    isPlaceholderData,
    page,
    filters,
  };
};

export default useMissing;

export const useFilters = () => {
  return FILTERS;
};
