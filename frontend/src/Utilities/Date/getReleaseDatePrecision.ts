export type ReleaseDatePrecision = 'year' | 'month' | 'day' | 'time';

function getReleaseDatePrecision(releaseDate?: string): ReleaseDatePrecision {
  switch (releaseDate?.length) {
    case 4:
      return 'year';
    case 7:
      return 'month';
    case 10:
    case undefined:
      return 'day';
    default:
      return 'time';
  }
}

export default getReleaseDatePrecision;
