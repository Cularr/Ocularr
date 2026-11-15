import { useSingleSeries } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import getVolumeTitle from './getVolumeTitle';

export default function useVolumeTitle(
  seriesId: number,
  volumeWorkId?: number,
  volumeNumber?: number
) {
  const series = useSingleSeries(seriesId);
  const volume = series?.volumes.find(({ workId }) => workId === volumeWorkId);

  if (volume) {
    return getVolumeTitle(volume);
  }

  if (volumeNumber != null) {
    return volumeNumber ? `${volumeNumber}` : translate('Unknown');
  }

  return '';
}
