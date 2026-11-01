import { QueryKey, useQueryClient } from '@tanstack/react-query';
import { useCallback, useState } from 'react';
import { create } from 'zustand';
import useApiMutation from 'Helpers/Hooks/useApiMutation';
import { PagedQueryResponse } from 'Helpers/Hooks/usePagedApiQuery';
import { CalendarItem } from 'typings/Calendar';
import selectUniqueIds from 'Utilities/Object/selectUniqueIds';
import Work from './Work';

export type WorkEntity =
  | 'calendar'
  | 'works'
  | 'interactiveImport.works'
  | 'wanted.cutoffUnmet'
  | 'wanted.missing';

interface WorkQueryKeyStore {
  calendar: QueryKey | null;
  works: QueryKey | null;
  cutoffUnmet: QueryKey | null;
  missing: QueryKey | null;
}

const workQueryKeyStore = create<WorkQueryKeyStore>(() => ({
  calendar: null,
  works: null,
  cutoffUnmet: null,
  missing: null,
}));

export const getQueryKey = (workEntity: WorkEntity) => {
  switch (workEntity) {
    case 'calendar':
      return workQueryKeyStore.getState().calendar;
    case 'works':
      return workQueryKeyStore.getState().works;
    case 'wanted.cutoffUnmet':
      return workQueryKeyStore.getState().cutoffUnmet;
    case 'wanted.missing':
      return workQueryKeyStore.getState().missing;
    default:
      return null;
  }
};

export const setWorkQueryKey = (
  workEntity: WorkEntity,
  queryKey: QueryKey | null
) => {
  switch (workEntity) {
    case 'calendar':
      workQueryKeyStore.setState({ calendar: queryKey });
      break;
    case 'works':
      workQueryKeyStore.setState({ works: queryKey });
      break;
    case 'wanted.cutoffUnmet':
      workQueryKeyStore.setState({ cutoffUnmet: queryKey });
      break;
    case 'wanted.missing':
      workQueryKeyStore.setState({ missing: queryKey });
      break;
    default:
      break;
  }
};

const useWork = (workId: number | undefined, workEntity: WorkEntity) => {
  const queryClient = useQueryClient();
  const queryKey = getQueryKey(workEntity);

  if (workEntity === 'calendar') {
    return queryKey
      ? queryClient
          .getQueryData<CalendarItem[]>(queryKey)
          ?.find((e) => e.id === workId)
      : undefined;
  }

  if (workEntity === 'works') {
    return queryKey
      ? queryClient.getQueryData<Work[]>(queryKey)?.find((e) => e.id === workId)
      : undefined;
  }

  if (workEntity === 'wanted.cutoffUnmet' || workEntity === 'wanted.missing') {
    return queryKey
      ? queryClient
          .getQueryData<PagedQueryResponse<Work>>(queryKey)
          ?.records?.find((e) => e.id === workId)
      : undefined;
  }

  return undefined;
};

export default useWork;

interface ToggleWorksMonitored {
  seriesId: number;
  workIds: number[];
  monitored: boolean;
  includeBoundWorks?: boolean;
}

export const useToggleWorksMonitored = (queryKey: QueryKey) => {
  const queryClient = useQueryClient();

  const { mutate, mutateAsync, isPending, variables } = useApiMutation<
    unknown,
    ToggleWorksMonitored
  >({
    path: '/work/monitor',
    method: 'PUT',
    mutationOptions: {
      onSuccess: (_data, variables) => {
        const updateWork = (oldWork: Work) =>
          variables.workIds.includes(oldWork.id) &&
          oldWork.seriesId === variables.seriesId
            ? { ...oldWork, monitored: variables.monitored }
            : oldWork;

        queryClient.setQueryData<Work[] | PagedQueryResponse<Work> | undefined>(
          queryKey,
          (oldWorks) => {
            if (!oldWorks) {
              return oldWorks;
            }

            if (Array.isArray(oldWorks)) {
              return oldWorks.map(updateWork);
            }

            return { ...oldWorks, records: oldWorks.records.map(updateWork) };
          }
        );

        queryClient.invalidateQueries({ queryKey });
      },
    },
  });

  return {
    toggleWorksMonitored: mutate,
    toggleWorksMonitoredAsync: mutateAsync,
    isToggling: isPending,
    togglingWorkIds: variables?.workIds ?? [],
    togglingMonitored: variables?.monitored,
  };
};

export const useToggleWorksMonitoredBySeries = (queryKey: QueryKey) => {
  const { toggleWorksMonitoredAsync } = useToggleWorksMonitored(queryKey);
  const [isToggling, setIsToggling] = useState(false);

  const toggleWorksMonitored = useCallback(
    (works: Work[], monitored: boolean) => {
      const seriesIds = selectUniqueIds<Work, number>(works, 'seriesId');

      setIsToggling(true);

      Promise.allSettled(
        seriesIds.map((seriesId) =>
          toggleWorksMonitoredAsync({
            seriesId,
            workIds: works
              .filter((work) => work.seriesId === seriesId)
              .map(({ id }) => id),
            monitored,
          })
        )
      ).finally(() => setIsToggling(false));
    },
    [toggleWorksMonitoredAsync]
  );

  return { toggleWorksMonitored, isToggling };
};

const DEFAULT_WORKS: Work[] = [];

export const useWorksWithIds = (workIds: number[]) => {
  const queryClient = useQueryClient();
  const queryKey = workQueryKeyStore((state) => state.works);

  return queryKey
    ? queryClient
        .getQueryData<Work[]>(queryKey)
        ?.filter((e) => workIds.includes(e.id)) ?? DEFAULT_WORKS
    : DEFAULT_WORKS;
};
