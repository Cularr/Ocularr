import Series from 'Series/Series';
import { getCoveredWorks } from 'Work/getChildWorks';
import { EditionWork, getCounterpartVolumes } from 'Work/getEditionSource';

export default function hasCounterpartFiles(
  series: Pick<Series, 'collections' | 'selectedCollectionId'>,
  works: readonly EditionWork[],
  volumeWorkId: number | undefined
) {
  return (
    volumeWorkId != null &&
    getCounterpartVolumes(series, works, volumeWorkId).some(
      ({ volume }) =>
        volume.workFileIds.length > 0 ||
        getCoveredWorks(works, [volume.id]).some(
          ({ workFileIds }) => workFileIds.length > 0
        )
    )
  );
}
