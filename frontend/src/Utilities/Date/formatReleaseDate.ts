import moment from 'moment-timezone';
import formatDate from './formatDate';
import formatDateTime from './formatDateTime';
import getReleaseDatePrecision from './getReleaseDatePrecision';

function formatReleaseDate(
  releaseDate: string | undefined,
  releaseDateUtc: string | undefined,
  dateFormat: string,
  timeFormat: string
) {
  if (!releaseDate) {
    return formatDate(releaseDateUtc, dateFormat);
  }

  switch (getReleaseDatePrecision(releaseDate)) {
    case 'year':
      return releaseDate;
    case 'month':
      return moment(releaseDate, 'YYYY-MM').format('MMM YYYY');
    case 'day':
      return formatDate(moment(releaseDate, 'YYYY-MM-DD'), dateFormat);
    default:
      return formatDateTime(releaseDateUtc, dateFormat, timeFormat);
  }
}

export default formatReleaseDate;
