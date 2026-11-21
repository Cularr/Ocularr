import translate from 'Utilities/String/translate';
import getChapterLabel, { hasWorkNumber } from './getChapterLabel';
import Work from './Work';
import { getWorkTerm } from './workTerms';

type WorkNumber = Pick<
  Work,
  'kind' | 'volumeNumber' | 'number' | 'numberLabel'
>;

function formatWorkNumber(
  work: WorkNumber,
  showVolumeNumber = true,
  chapterTerm?: string,
  fallback = ''
) {
  const { kind, volumeNumber } = work;

  if (!hasWorkNumber(work) && volumeNumber == null) {
    return fallback;
  }

  const label = getChapterLabel(work);

  if (kind === 'volume') {
    return getWorkTerm(kind)
      .formatNumber(label || `${volumeNumber ?? ''}`)
      .trim();
  }

  if (kind !== 'chapter') {
    return label;
  }

  const chapter = getWorkTerm(kind, chapterTerm).formatNumber(label).trim();

  if (!showVolumeNumber || !volumeNumber || volumeNumber <= 0) {
    return chapter;
  }

  return `${translate('WorkNumberVolume', { volumeNumber })} ${chapter}`;
}

export default formatWorkNumber;
