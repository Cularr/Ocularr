import { useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import InteractiveImport from 'InteractiveImport/InteractiveImport';
import {
  getVolumeWorks,
  getWorksEditionId,
} from 'InteractiveImport/Volume/getVolumeSelection';
import Series from 'Series/Series';
import { getCoveredWorks } from 'Work/getChildWorks';
import { getEditionChoices } from 'Work/getEditionSource';
import Work from 'Work/Work';
import getListedOccupants from './getListedOccupants';

type EditionItem = Pick<
  InteractiveImport,
  'id' | 'works' | 'workFileId' | 'editionId'
>;

function getEditionWorks(
  series: Series,
  allWorks: readonly Work[],
  works: Work[],
  editionId: number
) {
  const worksById = new Map(allWorks.map((work) => [work.id, work]));
  const choice = getEditionChoices(
    series,
    allWorks,
    getVolumeWorks(works).map(({ id }) => id)
  ).find(({ edition }) => edition.id === editionId);

  if (!choice) {
    return undefined;
  }

  const volumeIds = choice.volumes.map(({ id }) => id);
  const coveredIds = new Set(
    getCoveredWorks(allWorks, volumeIds).map(({ id }) => id)
  );

  return [
    ...volumeIds.flatMap((id) => worksById.get(id) ?? []),
    ...works.filter(({ id, kind }) => kind !== 'volume' && !coveredIds.has(id)),
  ];
}

export default function useChangeEdition() {
  const queryClient = useQueryClient();

  return useCallback(
    (
      items: EditionItem[],
      series: Series,
      allWorks: readonly Work[],
      editionId: number
    ) => {
      const listed = queryClient
        .getQueriesData<InteractiveImport[]>({ queryKey: ['/manualimport'] })
        .flatMap(([, data]) => data ?? []);
      const involved = new Set(items.map(({ id }) => id));
      const updates = new Map<number, { works: Work[]; editionId: number }>();
      const queue: { row: InteractiveImport; toEditionId: number }[] = [];

      const enqueueOccupants = (
        workIds: number[],
        toEditionId: number | undefined
      ) => {
        if (toEditionId === undefined) {
          return;
        }

        getListedOccupants(listed, workIds, [...involved]).forEach((row) => {
          involved.add(row.id);
          queue.push({ row, toEditionId });
        });
      };

      items.forEach((item) => {
        const target = getEditionWorks(series, allWorks, item.works, editionId);
        const sourceEditionId = getWorksEditionId(
          series,
          item.works,
          item.editionId
        );

        if (!target) {
          return;
        }

        updates.set(item.id, { works: target, editionId });

        if (item.workFileId) {
          enqueueOccupants(
            target.map(({ id }) => id),
            sourceEditionId
          );
        }
      });

      for (let next = queue.shift(); next; next = queue.shift()) {
        const { row, toEditionId } = next;
        const fromEditionId = getWorksEditionId(
          series,
          row.works,
          row.editionId
        );
        const moved = getEditionWorks(series, allWorks, row.works, toEditionId);

        if (moved) {
          updates.set(row.id, { works: moved, editionId: toEditionId });
          enqueueOccupants(
            moved.map(({ id }) => id),
            fromEditionId
          );
        }
      }

      queryClient.setQueriesData(
        { queryKey: ['/manualimport'] },
        (oldData: InteractiveImport[] | undefined) =>
          oldData?.map((item) => {
            const update = updates.get(item.id);

            return update ? { ...item, ...update } : item;
          })
      );

      return [...updates.keys()];
    },
    [queryClient]
  );
}
