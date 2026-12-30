import { getEditionName } from 'Series/Edit/getEditionOptions';
import Series from 'Series/Series';
import getChapterLabel from 'Work/getChapterLabel';
import {
  getEditionChoices,
  getWorkEditions,
  pickEditionChoice,
} from 'Work/getEditionSource';
import Work from 'Work/Work';

export interface VolumeSelection {
  volumeNumbers: number[];
  editionId?: number;
  works: Work[];
}

type EditionSeries = Pick<Series, 'collections' | 'selectedCollectionId'>;

export function getVolumeFallbackLabel(
  series: (EditionSeries & Pick<Series, 'chapterTerm'>) | undefined,
  volume: Work
) {
  const edition = series ? getWorkEditions(series, volume.id)[0] : undefined;

  return (
    volume.title ||
    (edition ? getEditionName(edition, series?.chapterTerm) : '')
  );
}

export function getVolumeLabel(
  series: (EditionSeries & Pick<Series, 'chapterTerm'>) | undefined,
  volume: Work
) {
  return getChapterLabel(volume) || getVolumeFallbackLabel(series, volume);
}

export function getVolumeWorks(works: Work[]) {
  return works.filter(({ kind }) => kind === 'volume');
}

export function getWorksEditionId(
  series: EditionSeries,
  works: Work[],
  editionId?: number
) {
  const volumes = getVolumeWorks(works);

  if (!volumes.length) {
    return undefined;
  }

  const editions = getWorkEditions(series, volumes[0].id).filter(
    ({ workIds }) => volumes.every(({ id }) => workIds.includes(id))
  );

  return (editions.find(({ id }) => id === editionId) ?? editions[0])?.id;
}

export function getItemEditionId(
  series: EditionSeries | undefined,
  works: Work[],
  editionId?: number
) {
  return (
    (series ? getWorksEditionId(series, works, editionId) : undefined) ??
    editionId
  );
}

export function getChapterVolumeIds(
  series: EditionSeries | undefined,
  allWorks: readonly Work[],
  chapterIds: number[],
  editionId?: number
) {
  const collectionId = editionId ?? series?.selectedCollectionId;
  const editionWorkIds = new Set(
    series?.collections.find(({ id }) => id === collectionId)?.workIds ?? []
  );

  const worksById = new Map(allWorks.map((work) => [work.id, work]));
  const volumeIds = new Set<number>();
  const seen = new Set<number>();
  const isEditionVolume = (id: number) =>
    editionWorkIds.has(id) && worksById.get(id)?.kind === 'volume';
  let pending = chapterIds;

  while (pending.length) {
    const parentIds = pending
      .flatMap((id) => worksById.get(id)?.parentWorkIds ?? [])
      .filter((id) => !seen.has(id));

    parentIds.forEach((id) => {
      seen.add(id);

      if (isEditionVolume(id)) {
        volumeIds.add(id);
      }
    });

    pending = parentIds.filter((id) => !isEditionVolume(id));
  }

  return [...volumeIds];
}

export function getWorkVolumeNumbers(works: Work[], volumeNumber?: number) {
  const numbers = [
    ...new Set(
      works.flatMap(
        (work) =>
          work.volumeNumber ??
          (work.kind === 'volume' ? work.number : undefined) ??
          []
      )
    ),
  ];

  if (numbers.length) {
    return numbers;
  }

  return volumeNumber == null ? [] : [volumeNumber];
}

export function pickEditionVolumes(
  series: EditionSeries,
  works: readonly Work[],
  volumes: Work[],
  editionId?: number
): Work[] {
  const choices = getEditionChoices(
    series,
    works,
    volumes.map(({ id }) => id)
  );
  const choice =
    choices.find(({ edition }) => edition.id === editionId) ??
    pickEditionChoice(series, choices);

  if (!choice) {
    return volumes;
  }

  const worksById = new Map(works.map((work) => [work.id, work]));

  return [...new Set(choice.volumes.map(({ id }) => id))].flatMap(
    (id) => worksById.get(id) ?? []
  );
}

export default function getVolumeSelection(
  series: EditionSeries,
  works: readonly Work[],
  volumes: Work[],
  editionId?: number
): VolumeSelection {
  const picked = pickEditionVolumes(series, works, volumes, editionId);

  return {
    volumeNumbers: picked.flatMap(({ volumeNumber, number }) => {
      const value = volumeNumber ?? number;

      return value === undefined ? [] : [value];
    }),
    editionId: getWorksEditionId(series, picked, editionId),
    works: picked,
  };
}
