import getChapterLabel from './getChapterLabel';
import Work from './Work';
import { getWorkTerm } from './workTerms';

type WorkFields = Pick<
  Work,
  'kind' | 'volumeNumber' | 'number' | 'numberLabel' | 'releaseDate'
>;

function getWorkTitleFallback(
  work: WorkFields,
  chapterTerm?: string,
  seriesTitle?: string
) {
  if (work.kind === 'magazine' && work.releaseDate) {
    return work.releaseDate;
  }

  const label = getChapterLabel(work);

  if (label) {
    return `${getWorkTerm(work.kind, chapterTerm).name()} ${label}`;
  }

  if (work.volumeNumber != null) {
    return `${getWorkTerm('volume').name()} ${work.volumeNumber}`;
  }

  return seriesTitle ?? '';
}

export default getWorkTitleFallback;
