import { Collection } from 'Series/Series';
import Work from 'Work/Work';

export interface HiddenEdition {
  collection: Collection;
  have: number;
  total: number;
}

export function getMonitoredHiddenEditionIds(
  collections: Collection[],
  selectedCollectionId?: number
) {
  return collections
    .filter(({ id, monitored }) => monitored && id !== selectedCollectionId)
    .map(({ id }) => id);
}

export default function getHiddenEditions(
  collections: Collection[],
  collectionIds: number[],
  works: readonly Work[],
  selectedCollectionId?: number
): HiddenEdition[] {
  const hiddenById = new Map(
    works.filter((work) => !work.inEdition).map((work) => [work.id, work])
  );

  return collections
    .filter(
      ({ id }) => id !== selectedCollectionId && collectionIds.includes(id)
    )
    .map((collection) => {
      const collectionWorks = collection.workIds.flatMap(
        (id) => hiddenById.get(id) ?? []
      );

      return {
        collection,
        have: collectionWorks.filter(({ hasFile }) => hasFile).length,
        total: collectionWorks.length,
      };
    });
}
