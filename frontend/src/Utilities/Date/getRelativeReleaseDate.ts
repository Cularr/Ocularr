import formatDateTime from './formatDateTime';
import formatReleaseDate from './formatReleaseDate';
import getRelativeDate from './getRelativeDate';
import getReleaseDatePrecision from './getReleaseDatePrecision';

interface GetRelativeReleaseDateOptions {
  releaseDate?: string;
  releaseDateUtc?: string;
  shortDateFormat: string;
  showRelativeDates: boolean;
  timeFormat: string;
}

function getRelativeReleaseDate({
  releaseDate,
  releaseDateUtc,
  shortDateFormat,
  showRelativeDates,
  timeFormat,
}: GetRelativeReleaseDateOptions) {
  if (!releaseDateUtc) {
    return '';
  }

  switch (getReleaseDatePrecision(releaseDate)) {
    case 'time':
      if (!showRelativeDates) {
        return formatDateTime(releaseDateUtc, shortDateFormat, timeFormat);
      }

      return getRelativeDate({
        date: releaseDateUtc,
        shortDateFormat,
        showRelativeDates,
        timeFormat,
        includeTime: true,
      });
    case 'day':
      return getRelativeDate({
        date: releaseDate ?? releaseDateUtc,
        shortDateFormat,
        showRelativeDates,
      });
    default:
      return formatReleaseDate(
        releaseDate,
        releaseDateUtc,
        shortDateFormat,
        timeFormat
      );
  }
}

export default getRelativeReleaseDate;
