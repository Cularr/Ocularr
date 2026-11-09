import moment, { Moment } from 'moment-timezone';
import { CalendarStatus } from 'typings/Calendar';

function getStatusStyle(
  hasFile: boolean,
  downloading: boolean,
  startTime: Moment | undefined,
  isMonitored: boolean
): CalendarStatus {
  const currentTime = moment();

  if (hasFile) {
    return 'downloaded';
  }

  if (downloading) {
    return 'downloading';
  }

  if (!isMonitored) {
    return 'unmonitored';
  }

  if (!startTime) {
    return 'unreleased';
  }

  if (startTime.isBefore(currentTime) && !hasFile) {
    return 'missing';
  }

  return 'unreleased';
}

export default getStatusStyle;
