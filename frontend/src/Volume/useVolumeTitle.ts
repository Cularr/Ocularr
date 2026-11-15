import { useSingleSeries } from 'Series/useSeries';
import getVolumeTitle from './getVolumeTitle';

export default function useVolumeTitle(
  seriesId: number,
  volumeWorkId?: number
) {
  const series = useSingleSeries(seriesId);
  const volume = series?.volumes.find(({ workId }) => workId === volumeWorkId);

  return volume ? getVolumeTitle(volume) : '';
}
