import moment from 'moment-timezone';
import getReleaseDatePrecision from './getReleaseDatePrecision';

function getReleaseMoment(releaseDate?: string, releaseDateUtc?: string) {
  if (getReleaseDatePrecision(releaseDate) === 'time') {
    return moment(releaseDateUtc);
  }

  return moment(moment.utc(releaseDateUtc).format('YYYY-MM-DD'));
}

export default getReleaseMoment;
