import { SeriesStatus } from 'Series/Series';
import { getSeriesStatusGroup } from 'Series/SeriesStatus';

function isSeriesEnded(status: SeriesStatus) {
  return getSeriesStatusGroup(status) === 'ended';
}

export default isSeriesEnded;
