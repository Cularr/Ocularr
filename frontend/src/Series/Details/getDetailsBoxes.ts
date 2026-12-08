import Series, { Statistics } from 'Series/Series';
import * as orders from 'Utilities/Series/orders';
import translate from 'Utilities/String/translate';
import getVolumeTitle from 'Volume/getVolumeTitle';
import { hasWorkNumber } from 'Work/getChapterLabel';
import { getEditionWorks } from 'Work/getChildWorks';
import { getVolumeChapters } from 'Work/useWorks';
import Work from 'Work/Work';
import { getWorkTerm } from 'Work/workTerms';
import { WorkFile } from 'WorkFile/WorkFile';

export interface DetailsBox {
  volumeNumber: number;
  monitored: boolean;
  statistics?: Statistics;
  title?: string;
  volumeWorkId?: number;
  label: string;
  works: Work[];
  isExtras: boolean;
}

function getWorksBox(
  volumeNumber: number,
  label: string,
  works: Work[],
  isExtras: boolean,
  workFiles: readonly WorkFile[]
): DetailsBox {
  const workFileIds = new Set(works.flatMap((work) => work.workFileIds));
  const sizeOnDisk = workFiles
    .filter((workFile) => workFileIds.has(workFile.id))
    .reduce((acc, workFile) => acc + workFile.size, 0);

  return {
    volumeNumber,
    monitored: works.length > 0 && works.every((work) => work.monitored),
    statistics: { sizeOnDisk } as Statistics,
    label,
    works,
    isExtras,
  };
}

function getVolumeBoxes(
  series: Series,
  works: Work[],
  workFiles: readonly WorkFile[]
): DetailsBox[] {
  const workById = new Map(works.map((work) => [work.id, work]));
  const chapters = works.filter((work) => work.kind === 'chapter');
  const volumeIds = new Set(series.volumes.map(({ workId }) => workId));

  const boxes = series.volumes.map<DetailsBox>((volume) => {
    const children = getVolumeChapters(chapters, volume.workId);
    const volumeWork = workById.get(volume.workId);

    return {
      volumeNumber: volume.workId,
      monitored: volume.monitored,
      statistics: volume.statistics,
      title: volume.title,
      volumeWorkId: volume.workId,
      label:
        volumeWork && !hasWorkNumber(volumeWork)
          ? series.title
          : getVolumeTitle(volume),
      works: children,
      isExtras: volumeWork?.countType === 'extra',
    };
  });

  const unbound = chapters.filter(
    (work) => !work.parentWorkIds.some((id) => volumeIds.has(id))
  );

  if (unbound.length) {
    boxes.push(
      getWorksBox(
        0,
        getWorkTerm('chapter', series.chapterTerm).plural(),
        unbound,
        false,
        workFiles
      )
    );
  }

  return [
    ...boxes.filter((box) => box.isExtras),
    ...boxes.filter((box) => !box.isExtras),
  ];
}

function getYearBoxes(
  works: Work[],
  workFiles: readonly WorkFile[]
): DetailsBox[] {
  const years = new Map<number, Work[]>();

  works
    .filter((work) => work.kind === 'magazine')
    .forEach((work) => {
      const year = work.releaseDateUtc
        ? new Date(work.releaseDateUtc).getUTCFullYear()
        : 0;

      years.set(year, [...(years.get(year) ?? []), work]);
    });

  return [...years.entries()]
    .sort(([a], [b]) => a - b)
    .map(([year, yearWorks]) => {
      return getWorksBox(
        year,
        year ? `${year}` : translate('Unknown'),
        yearWorks,
        !year,
        workFiles
      );
    });
}

export default function getDetailsBoxes(
  series: Series,
  allWorks: readonly Work[],
  workFiles: readonly WorkFile[]
): DetailsBox[] {
  const works = getEditionWorks(allWorks);

  if (series.ordering === orders.CHRONOLOGICAL) {
    return getYearBoxes(works, workFiles);
  }

  if (series.ordering === orders.SEQUENTIAL) {
    const chapters = works.filter((work) => work.kind === 'chapter');

    if (!chapters.length) {
      return getVolumeBoxes(series, works, workFiles);
    }

    return [
      {
        ...getWorksBox(
          0,
          getWorkTerm('chapter', series.chapterTerm).plural(),
          chapters,
          false,
          workFiles
        ),
        statistics: series.statistics,
      },
    ];
  }

  return getVolumeBoxes(series, works, workFiles);
}
