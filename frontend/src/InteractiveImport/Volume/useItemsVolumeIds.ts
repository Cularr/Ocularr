import { useMemo } from 'react';
import InteractiveImport from 'InteractiveImport/InteractiveImport';
import { useSingleSeries } from 'Series/useSeries';
import useWorks from 'Work/useWorks';
import {
  getChapterVolumeIds,
  getItemEditionId,
  getVolumeWorks,
} from './getVolumeSelection';

const NO_VOLUME_IDS: number[] = [];

export default function useItemsVolumeIds(
  items: InteractiveImport[],
  isEnabled: boolean
) {
  const seriesIds = [
    ...new Set(items.flatMap(({ series }) => (series ? [series.id] : []))),
  ];
  const seriesId = seriesIds.length === 1 ? seriesIds[0] : undefined;
  const series = useSingleSeries(seriesId);
  const { data: allWorks } = useWorks({ seriesId }, { isShared: false });

  return useMemo(() => {
    if (!isEnabled) {
      return NO_VOLUME_IDS;
    }

    return [
      ...new Set(
        items.flatMap(({ works, editionId }) => {
          const volumes = getVolumeWorks(works);

          return volumes.length
            ? volumes.map(({ id }) => id)
            : getChapterVolumeIds(
                series,
                allWorks,
                works.map(({ id }) => id),
                getItemEditionId(series, works, editionId)
              );
        })
      ),
    ];
  }, [isEnabled, items, series, allWorks]);
}
