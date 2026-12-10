import { useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import Series from './Series';
import { useSingleSeries } from './useSeries';

interface ToggleSeriesMonitoredPayload {
  monitored: boolean;
  collectionIds?: number[];
}

interface ToggleEditionsMonitoredPayload {
  seriesId: number;
  collectionIds: number[];
  monitored: boolean;
}

const useToggleSeriesMonitored = (seriesId: number) => {
  const queryClient = useQueryClient();
  const series = useSingleSeries(seriesId);

  const { mutate, mutateAsync, isPending, error } = useApiMutation<
    void,
    ToggleEditionsMonitoredPayload
  >({
    path: '/collection/monitor',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (_, { collectionIds, monitored }) => {
        queryClient.invalidateQueries({ queryKey: ['/work', { seriesId }] });
        queryClient.invalidateQueries({ queryKey: ['/calendar'] });
        queryClient.setQueryData<Series[]>(['/series'], (oldSeries) =>
          oldSeries?.map((s) => {
            const collections = s.collections.map((c) =>
              collectionIds.includes(c.id) ? { ...c, monitored } : c
            );

            return s.id === seriesId ? { ...s, collections } : s;
          })
        );
      },
    },
  });
  const getPayload = useCallback(
    ({ monitored, collectionIds }: ToggleSeriesMonitoredPayload) => ({
      seriesId,
      collectionIds: collectionIds ?? [series?.selectedCollectionId ?? 0],
      monitored,
    }),
    [series, seriesId]
  );

  const toggleSeriesMonitored = useCallback(
    (payload: ToggleSeriesMonitoredPayload) => mutate(getPayload(payload)),
    [getPayload, mutate]
  );

  const toggleSeriesMonitoredAsync = useCallback(
    (payload: ToggleSeriesMonitoredPayload) => mutateAsync(getPayload(payload)),
    [getPayload, mutateAsync]
  );

  return {
    toggleSeriesMonitored,
    toggleSeriesMonitoredAsync,
    isTogglingSeriesMonitored: isPending,
    toggleSeriesMonitoredError: error,
  };
};

export default useToggleSeriesMonitored;
