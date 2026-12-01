import { keepPreviousData } from '@tanstack/react-query';
import { useEffect, useMemo } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import { Image, Order } from 'Series/Series';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import { setWorkQueryKey } from './useWork';
import Work from './Work';
import { useWorkOptions } from './workOptionsStore';

const DEFAULT_WORKS: Work[] = [];
const DEFAULT_COVERS: Image[] = [];

interface SeriesWorks {
  seriesId: number | undefined;
}

interface VolumeWorks {
  seriesId: number | undefined;
  volumeNumber: number | undefined;
  isSelection: boolean;
}

interface WorkIds {
  workIds: number[];
}

interface WorkFileId {
  workFileId: number;
}

export type WorkFilter = SeriesWorks | VolumeWorks | WorkIds | WorkFileId;

interface UseWorksOptions {
  isShared?: boolean;
  keepPreviousData?: boolean;
}

const useWorks = (params: WorkFilter, options: UseWorksOptions = {}) => {
  const { isShared = true } = options;
  const enabled =
    ('seriesId' in params && params.seriesId !== undefined) ||
    ('workIds' in params && params.workIds?.length > 0) ||
    ('workFileId' in params && params.workFileId !== undefined);
  const setQueryKey = enabled && isShared && !('isSelection' in params);

  const { isPlaceholderData, queryKey, ...result } = useApiQuery<Work[]>({
    path: '/work',
    queryParams:
      'isSelection' in params
        ? {
            seriesId: params.seriesId,
            volumeNumber: params.volumeNumber,
          }
        : { ...params },
    queryOptions: {
      enabled,
      refetchOnMount: isShared,
      placeholderData: options.keepPreviousData ? keepPreviousData : undefined,
    },
  });

  useEffect(() => {
    if (setQueryKey && !isPlaceholderData) {
      setWorkQueryKey('works', queryKey);
    }
  }, [setQueryKey, isPlaceholderData, queryKey]);

  return {
    ...result,
    isPlaceholderData,
    queryKey,
    data: result.data ?? DEFAULT_WORKS,
  };
};

export default useWorks;

export const getVolumeChapters = (
  works: readonly Work[],
  volumeWorkId: number
) => {
  return works.filter(
    (work) =>
      work.kind === 'chapter' && work.parentWorkIds.includes(volumeWorkId)
  );
};

export const useWorkCovers = (workId: number) => {
  const { data } = useApiQuery<Work[]>({
    path: '/work',
    queryParams: { workIds: [workId], includeSubresources: ['images'] },
  });

  return data?.[0]?.images ?? DEFAULT_COVERS;
};

export const useVolumeChapters = (
  seriesId: number | undefined,
  volumeWorkId: number
) => {
  const { data } = useWorks({ seriesId }, { isShared: false });

  return useMemo(
    () => getVolumeChapters(data, volumeWorkId),
    [data, volumeWorkId]
  );
};

export const useSortedWorks = (works: Work[], ordering: Order) => {
  const { sortKey, sortDirection } = useWorkOptions();

  return useMemo(() => {
    return clientSideFilterAndSort(works, {
      sortKey:
        sortKey === 'number' && ordering === 'sequential'
          ? 'absoluteNumber'
          : sortKey,
      sortDirection,
    }).data;
  }, [works, ordering, sortKey, sortDirection]);
};
