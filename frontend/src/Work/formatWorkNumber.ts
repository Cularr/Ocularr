import translate from 'Utilities/String/translate';
import getChapterLabel from './getChapterLabel';
import Work from './Work';

type WorkNumber = Pick<
  Work,
  'kind' | 'volumeNumber' | 'number' | 'numberLabel'
>;

function formatWorkNumber(work: WorkNumber, showVolumeNumber = true) {
  const { kind, volumeNumber } = work;
  const label = getChapterLabel(work);

  if (kind === 'volume') {
    return translate('WorkNumberVolume', {
      volumeNumber: label || (volumeNumber ?? ''),
    }).trim();
  }

  if (kind !== 'chapter') {
    return label;
  }

  const chapter = translate('WorkNumberChapter', {
    chapterNumber: label,
  }).trim();

  if (!showVolumeNumber || !volumeNumber || volumeNumber <= 0) {
    return chapter;
  }

  return `${translate('WorkNumberVolume', { volumeNumber })} ${chapter}`;
}

export default formatWorkNumber;
