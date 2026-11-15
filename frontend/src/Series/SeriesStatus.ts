import { icons } from 'Helpers/Props';
import { SeriesStatus } from 'Series/Series';
import translate from 'Utilities/String/translate';

export type SeriesStatusGroup =
  | 'continuing'
  | 'hiatus'
  | 'ended'
  | 'upcoming'
  | 'deleted';

export const CONTINUING_STATUSES: SeriesStatus[] = ['ongoing'];
export const ENDED_STATUSES: SeriesStatus[] = ['completed', 'cancelled'];

export function getSeriesStatusGroup(
  status: SeriesStatus
): SeriesStatusGroup | null {
  if (CONTINUING_STATUSES.includes(status)) {
    return 'continuing';
  }

  if (ENDED_STATUSES.includes(status)) {
    return 'ended';
  }

  if (status === 'hiatus' || status === 'upcoming' || status === 'deleted') {
    return status;
  }

  return null;
}

export function getSeriesStatusDetails(status: SeriesStatus) {
  switch (status) {
    case 'ongoing':
      return {
        icon: icons.SERIES_CONTINUING,
        title: translate('Ongoing'),
        message: translate('ContinuingSeriesDescription'),
      };
    case 'hiatus':
      return {
        icon: icons.PAUSED,
        title: translate('Hiatus'),
        message: translate('HiatusSeriesDescription'),
      };
    case 'completed':
      return {
        icon: icons.SERIES_ENDED,
        title: translate('Completed'),
        message: translate('EndedSeriesDescription'),
      };
    case 'cancelled':
      return {
        icon: icons.SERIES_ENDED,
        title: translate('Cancelled'),
        message: translate('CancelledSeriesDescription'),
      };
    case 'upcoming':
      return {
        icon: icons.SERIES_CONTINUING,
        title: translate('Upcoming'),
        message: translate('UpcomingSeriesDescription'),
      };
    case 'deleted':
      return {
        icon: icons.SERIES_DELETED,
        title: translate('Deleted'),
        message: translate('DeletedSeriesDescription'),
      };
    default:
      return {
        icon: icons.UNKNOWN,
        title: translate('Unknown'),
        message: translate('UnknownSeriesDescription'),
      };
  }
}
