import { useMemo } from 'react';
import { getChapterVolumeIds } from 'InteractiveImport/Volume/getVolumeSelection';
import Series from 'Series/Series';
import { getEditionChoices } from 'Work/getEditionSource';
import Work from 'Work/Work';

export default function useEditionSelection(
  series: Series | undefined,
  allWorks: readonly Work[],
  volumeWorks: Pick<Work, 'id'>[],
  chapterWorks: Pick<Work, 'id'>[],
  editionId: number | undefined
) {
  const choices = useMemo(
    () =>
      series && volumeWorks.length
        ? getEditionChoices(
            series,
            allWorks,
            volumeWorks.map(({ id }) => id)
          )
        : [],
    [series, allWorks, volumeWorks]
  );
  const edition = choices.find((choice) => choice.edition.id === editionId);
  const selectedVolumeIds = useMemo(
    () =>
      volumeWorks.length
        ? volumeWorks.map(({ id }) => id)
        : getChapterVolumeIds(
            series,
            allWorks,
            chapterWorks.map(({ id }) => id),
            editionId
          ),
    [series, allWorks, volumeWorks, chapterWorks, editionId]
  );

  return { choices, edition, selectedVolumeIds };
}
