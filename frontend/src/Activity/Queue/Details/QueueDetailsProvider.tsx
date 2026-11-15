import React, {
  createContext,
  PropsWithChildren,
  useContext,
  useMemo,
} from 'react';
import useApiQuery from 'Helpers/Hooks/useApiQuery';
import Queue from 'typings/Queue';
import Work from 'Work/Work';

interface WorkDetails {
  workIds: number[];
}

interface SeriesDetails {
  seriesId: number;
}

interface AllDetails {
  all: boolean;
}

type QueueDetailsFilter = AllDetails | WorkDetails | SeriesDetails;

const QueueDetailsContext = createContext<ReadonlyArray<Queue> | undefined>(
  undefined
);

const HasQueueDetailsContext = createContext(false);

export default function QueueDetailsProvider({
  children,
  ...filter
}: PropsWithChildren<QueueDetailsFilter>) {
  const { data } = useApiQuery<Queue[]>({
    path: '/queue/details',
    queryParams: { ...filter },
    queryOptions: {
      enabled: Object.keys(filter).length > 0,
    },
  });

  return (
    <HasQueueDetailsContext.Provider value={true}>
      <QueueDetailsContext.Provider value={data}>
        {children}
      </QueueDetailsContext.Provider>
    </HasQueueDetailsContext.Provider>
  );
}

export function WorkQueueDetailsProvider({
  workIds,
  children,
}: PropsWithChildren<WorkDetails>) {
  const hasQueueDetails = useContext(HasQueueDetailsContext);

  if (hasQueueDetails) {
    return <>{children}</>;
  }

  return (
    <QueueDetailsProvider workIds={workIds}>{children}</QueueDetailsProvider>
  );
}

export function useIsQueueDetailsLoaded() {
  return useContext(QueueDetailsContext) !== undefined;
}

export function useQueueItemForWork(workId: number) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    return queue?.find((item) => item.workIds?.includes(workId));
  }, [workId, queue]);
}

export function useIsDownloadingWorks(workIds: number[]) {
  const queue = useContext(QueueDetailsContext);

  return useMemo(() => {
    if (!queue) {
      return false;
    }

    return queue.some((item) => item.workIds?.some((e) => workIds.includes(e)));
  }, [workIds, queue]);
}

export interface SeriesQueueDetails {
  count: number;
  worksWithFiles: number;
}

export function useQueueDetailsForSeries(
  seriesId: number,
  volumeWorkId?: number,
  volumeNumber?: number,
  works?: Work[]
) {
  const queue = useContext(QueueDetailsContext);

  return useMemo<SeriesQueueDetails>(() => {
    if (!queue) {
      return { count: 0, worksWithFiles: 0 };
    }

    return queue.reduce<SeriesQueueDetails>(
      (acc: SeriesQueueDetails, item) => {
        if (
          item.trackedDownloadState === 'imported' ||
          item.seriesId !== seriesId
        ) {
          return acc;
        }

        if (
          volumeWorkId != null &&
          !item.volumeWorkIds.includes(volumeWorkId)
        ) {
          return acc;
        }

        if (volumeNumber != null) {
          const volume = item.volumes?.find(
            (v) => v.volumeNumber === volumeNumber
          );

          acc.count += volume?.workCount ?? 0;
          acc.worksWithFiles += volume?.worksWithFilesCount ?? 0;

          return acc;
        }

        if (works) {
          const queuedWorks =
            volumeWorkId != null && item.workIds.includes(volumeWorkId)
              ? works
              : works.filter((work) => item.workIds.includes(work.id));

          acc.count += queuedWorks.length;
          acc.worksWithFiles += queuedWorks.filter(
            (work) => work.hasFile
          ).length;

          return acc;
        }

        acc.count += item.workIds.length;
        acc.worksWithFiles += item.chaptersWithFilesCount;

        return acc;
      },
      {
        count: 0,
        worksWithFiles: 0,
      }
    );
  }, [seriesId, volumeWorkId, volumeNumber, works, queue]);
}

export const useQueueDetails = () => {
  return useContext(QueueDetailsContext) ?? [];
};
