import { useEffect, useMemo } from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import { setWorkQueryKey } from './useWork';
import Work from './Work';
import { useWorkOptions } from './workOptionsStore';

const DEFAULT_WORKS: Work[] = [];

interface SeriesWorks {
  seriesId: number;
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

const useWorks = (params: WorkFilter) => {
  const setQueryKey = !('isSelection' in params);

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
      enabled:
        ('seriesId' in params && params.seriesId !== undefined) ||
        ('workIds' in params && params.workIds?.length > 0) ||
        ('workFileId' in params && params.workFileId !== undefined),
    },
  });

  useEffect(() => {
    if (setQueryKey && !isPlaceholderData) {
      setWorkQueryKey('works', queryKey);
    }
  }, [setQueryKey, isPlaceholderData, queryKey]);

  return {
    ...result,
    queryKey,
    data: result.data ?? DEFAULT_WORKS,
  };
};

export default useWorks;

export const useVolumeWorks = (seriesId: number, volumeNumber: number) => {
  const { data, ...result } = useWorks({ seriesId });
  const { sortKey, sortDirection } = useWorkOptions();

  const volumeWorks = useMemo(() => {
    const { data: volumeWorks } = clientSideFilterAndSort(
      data.filter((work) => work.volumeNumber === volumeNumber),
      {
        sortKey,
        sortDirection,
      }
    );

    return volumeWorks;
  }, [data, volumeNumber, sortKey, sortDirection]);

  return {
    ...result,
    data: volumeWorks,
  };
};
