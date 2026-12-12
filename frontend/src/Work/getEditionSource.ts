import Series, { Collection } from 'Series/Series';
import getEffectiveNumber from './getEffectiveNumber';
import Work from './Work';

export type EditionWork = Pick<
  Work,
  | 'id'
  | 'kind'
  | 'number'
  | 'numberLabel'
  | 'countType'
  | 'fileState'
  | 'workFileIds'
  | 'parentWorkIds'
>;

export function getWorkEditions(
  {
    collections,
    selectedCollectionId,
  }: Pick<Series, 'collections' | 'selectedCollectionId'>,
  workId: number
): Collection[] {
  return collections
    .filter(({ workIds }) => workIds.includes(workId))
    .sort(
      (a, b) =>
        Number(b.id === selectedCollectionId) -
          Number(a.id === selectedCollectionId) || a.id - b.id
    );
}

interface WorkIndex {
  childrenById: Map<number, EditionWork[]>;
  volumeById: Map<number, EditionWork>;
  volumesByFileId: Map<number, EditionWork[]>;
}

const workIndexes = new WeakMap<readonly EditionWork[], WorkIndex>();

function getWorkIndex(works: readonly EditionWork[]): WorkIndex {
  const cached = workIndexes.get(works);

  if (cached) {
    return cached;
  }

  const index: WorkIndex = {
    childrenById: new Map(),
    volumeById: new Map(),
    volumesByFileId: new Map(),
  };

  works.forEach((work) => {
    work.parentWorkIds.forEach((parentId) => {
      const children = index.childrenById.get(parentId) ?? [];
      children.push(work);
      index.childrenById.set(parentId, children);
    });

    if (work.kind === 'volume') {
      index.volumeById.set(work.id, work);
      work.workFileIds.forEach((fileId) => {
        const volumes = index.volumesByFileId.get(fileId) ?? [];
        volumes.push(work);
        index.volumesByFileId.set(fileId, volumes);
      });
    }
  });

  workIndexes.set(works, index);

  return index;
}

function getChildIds(index: WorkIndex, workId: number) {
  return (index.childrenById.get(workId) ?? [])
    .map(({ id }) => id)
    .sort((a, b) => a - b)
    .join(',');
}

export interface EditionVolume {
  edition: Collection;
  volume: EditionWork;
}

export interface MoveTarget {
  edition: Collection;
  workFileIds: number[];
}

function findCounterpart(
  index: WorkIndex,
  workIds: number[],
  volume: EditionWork
): EditionWork | undefined {
  const volumes = workIds.flatMap((id) => index.volumeById.get(id) ?? []);
  const chapters = getChildIds(index, volume.id);

  return (
    volumes.find(({ id }) => id === volume.id) ??
    volumes.find(
      (v) => chapters !== '' && getChildIds(index, v.id) === chapters
    ) ??
    volumes.find(
      (v) =>
        getEffectiveNumber(volume) !== undefined &&
        getEffectiveNumber(v) === getEffectiveNumber(volume)
    )
  );
}

export function getCounterpartVolumes(
  series: Pick<Series, 'collections' | 'selectedCollectionId'>,
  works: readonly EditionWork[],
  volumeId: number
): EditionVolume[] {
  const index = getWorkIndex(works);
  const volume = index.volumeById.get(volumeId);

  if (!volume) {
    return [];
  }

  return series.collections
    .filter(({ workIds }) => !workIds.includes(volumeId))
    .flatMap((edition) => {
      const counterpart = findCounterpart(index, edition.workIds, volume);

      return counterpart ? [{ edition, volume: counterpart }] : [];
    });
}

export interface EditionChoice {
  edition: Collection;
  volumes: EditionWork[];
}

export function getEditionChoices(
  series: Pick<Series, 'collections' | 'selectedCollectionId'>,
  works: readonly EditionWork[],
  volumeIds: number[]
): EditionChoice[] {
  const index = getWorkIndex(works);
  const volumes = volumeIds.flatMap((id) => index.volumeById.get(id) ?? []);

  if (!volumes.length || volumes.length !== volumeIds.length) {
    return [];
  }

  return series.collections.flatMap((edition) => {
    const targets = volumes.map((volume) =>
      findCounterpart(index, edition.workIds, volume)
    );

    return targets.every(Boolean)
      ? [{ edition, volumes: targets as EditionWork[] }]
      : [];
  });
}

export function pickEditionChoice(
  { selectedCollectionId }: Pick<Series, 'selectedCollectionId'>,
  choices: EditionChoice[]
): EditionChoice | undefined {
  const isSelected = ({ edition }: EditionChoice) =>
    Number(edition.id === selectedCollectionId);

  return [...choices].sort(
    (a, b) =>
      Number(b.edition.monitored) - Number(a.edition.monitored) ||
      isSelected(b) - isSelected(a) ||
      a.edition.id - b.edition.id
  )[0];
}

export function getMoveTargets(
  series: Pick<Series, 'collections' | 'selectedCollectionId'>,
  works: readonly EditionWork[],
  workFileId: number
): MoveTarget[] {
  const index = getWorkIndex(works);
  const fileVolumes = index.volumesByFileId.get(workFileId) ?? [];
  const fileVolumeIds = new Set(fileVolumes.map(({ id }) => id));

  if (!fileVolumes.length) {
    return [];
  }

  return series.collections.flatMap((edition) => {
    if (edition.workIds.some((id) => fileVolumeIds.has(id))) {
      return [];
    }

    const targets = fileVolumes.map((fileVolume) =>
      findCounterpart(index, edition.workIds, fileVolume)
    );

    if (targets.some((target) => !target)) {
      return [];
    }

    const workFileIds = [
      ...new Set(targets.flatMap((target) => target?.workFileIds ?? [])),
    ].filter((id) => id !== workFileId);

    return [{ edition, workFileIds }];
  });
}

export default function getEditionSource(
  series: Pick<Series, 'collections' | 'selectedCollectionId'>,
  works: readonly EditionWork[],
  volume: EditionWork | undefined
): Collection | undefined {
  if (
    !volume ||
    volume.kind !== 'volume' ||
    volume.fileState !== 'indirect' ||
    volume.workFileIds.length
  ) {
    return undefined;
  }

  const { childrenById, volumeById, volumesByFileId } = getWorkIndex(works);
  const editionIds = getWorkEditions(series, volume.id).map(({ id }) => id);
  const sharedChapters = new Map<number, number>();

  const getOtherVolumes = (fileId: number) =>
    (volumesByFileId.get(fileId) ?? []).filter(({ id }) => id !== volume.id);

  const isOwnFile = (fileId: number) => {
    const fileVolumes = getOtherVolumes(fileId);

    return (
      !fileVolumes.length ||
      fileVolumes.some(({ id }) =>
        getWorkEditions(series, id).some((edition) =>
          editionIds.includes(edition.id)
        )
      )
    );
  };

  const getVolumeFileIds = (work: EditionWork) =>
    work.parentWorkIds
      .map((parentId) => volumeById.get(parentId))
      .filter((parent) => parent && parent.id !== volume.id)
      .flatMap((parent) => parent?.workFileIds ?? []);

  (childrenById.get(volume.id) ?? []).forEach((chapter) => {
    const parts = (childrenById.get(chapter.id) ?? []).filter(
      ({ kind }) => kind === 'partialChapter'
    );
    const chapterFileIds = [
      ...chapter.workFileIds,
      ...getVolumeFileIds(chapter),
    ];
    const units = parts.length
      ? parts.map((part) => [
          ...chapterFileIds,
          ...part.workFileIds,
          ...getVolumeFileIds(part),
        ])
      : [chapterFileIds];

    units.forEach((unitFileIds) => {
      const fileIds = new Set(unitFileIds);

      if ([...fileIds].some(isOwnFile)) {
        return;
      }

      fileIds.forEach((fileId) =>
        sharedChapters.set(fileId, (sharedChapters.get(fileId) ?? 0) + 1)
      );
    });
  });

  return [...sharedChapters.entries()]
    .sort(([a, aCount], [b, bCount]) => bCount - aCount || a - b)
    .map(([fileId]) => [
      ...new Map(
        getOtherVolumes(fileId)
          .flatMap(({ id }) => getWorkEditions(series, id))
          .map((edition) => [edition.id, edition])
      ).values(),
    ])
    .filter(
      (editions) =>
        editions.length &&
        !editions.some(({ id }) => editionIds.includes(id)) &&
        !editions.some(({ monitored }) => monitored)
    )
    .map((editions) => editions[0])
    .find(Boolean);
}
