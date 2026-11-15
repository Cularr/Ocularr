import { kinds } from 'Helpers/Props';
import { SeriesStatus } from 'Series/Series';
import { getSeriesStatusGroup } from 'Series/SeriesStatus';

function getProgressBarKind(
  status: SeriesStatus,
  monitored: boolean,
  progress: number,
  isDownloading: boolean
) {
  if (isDownloading) {
    return kinds.PURPLE;
  }

  if (progress === 100) {
    const statusGroup = getSeriesStatusGroup(status);

    if (statusGroup === 'ended') {
      return kinds.SUCCESS;
    }

    return statusGroup === 'hiatus' ? kinds.HIATUS : kinds.PRIMARY;
  }

  if (monitored) {
    return kinds.DANGER;
  }

  return kinds.WARNING;
}

export default getProgressBarKind;
