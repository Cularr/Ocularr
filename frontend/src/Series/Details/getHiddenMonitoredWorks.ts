import { Collection } from 'Series/Series';
import Work, { WorkKind } from 'Work/Work';

export type WorkKindCounts = Partial<Record<WorkKind, number>>;

export interface HiddenMonitoredEntry {
  collection?: Collection;
  workIds: number[];
  counts: WorkKindCounts;
}

export interface HiddenMonitoredWorks {
  count: number;
  entries: HiddenMonitoredEntry[];
}

function getEntry(works: Work[], collection?: Collection) {
  return {
    collection,
    workIds: works.map(({ id }) => id),
    counts: works.reduce<WorkKindCounts>((acc, { kind }) => {
      acc[kind] = (acc[kind] ?? 0) + 1;

      return acc;
    }, {}),
  };
}

export default function getHiddenMonitoredWorks(
  collections: Collection[],
  works: readonly Work[]
): HiddenMonitoredWorks {
  const hidden = works.filter((work) => work.monitored && !work.inEdition);
  const hiddenById = new Map(hidden.map((work) => [work.id, work]));

  const entries = collections.flatMap((collection) => {
    const collectionWorks = collection.workIds.flatMap(
      (id) => hiddenById.get(id) ?? []
    );

    return collectionWorks.length
      ? [getEntry(collectionWorks, collection)]
      : [];
  });

  const collectionWorkIds = new Set(collections.flatMap((c) => c.workIds));
  const other = hidden.filter((work) => !collectionWorkIds.has(work.id));

  if (other.length) {
    entries.push(getEntry(other));
  }

  return { count: hidden.length, entries };
}
