import isBefore from 'Utilities/Date/isBefore';
import Work from './Work';

export type WorkStatusType =
  | 'downloaded'
  | 'downloading'
  | 'partial'
  | 'missing'
  | 'unreleased'
  | 'unmonitored';

function getWorkStatus(
  work: Pick<Work, 'fileState' | 'releaseDateUtc' | 'monitored'>,
  isDownloading: boolean,
  seriesMonitored: boolean,
  ignoreMonitored = false
): WorkStatusType {
  const { fileState, releaseDateUtc } = work;

  if (fileState === 'direct' || fileState === 'indirect') {
    return 'downloaded';
  }

  if (isDownloading) {
    return 'downloading';
  }

  if (!ignoreMonitored && !(work.monitored && seriesMonitored)) {
    return 'unmonitored';
  }

  if (fileState === 'partial') {
    return 'partial';
  }

  if (releaseDateUtc && !isBefore(releaseDateUtc)) {
    return 'unreleased';
  }

  return 'missing';
}

export default getWorkStatus;
