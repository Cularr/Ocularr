import Work from './Work';

type WorkNumber = Pick<Work, 'number' | 'numberLabel'>;

export function hasWorkNumber({ number, numberLabel }: WorkNumber) {
  return number != null || !!numberLabel?.trim();
}

export function isWithoutWorkNumber(
  works: Pick<Work, 'number' | 'numberLabel' | 'volumeNumber'>[]
) {
  return (
    works.length > 0 &&
    works.every((work) => !hasWorkNumber(work) && work.volumeNumber == null)
  );
}

function getChapterLabel({ number, numberLabel }: WorkNumber) {
  if (numberLabel?.trim()) {
    return numberLabel.trim();
  }

  return number == null ? '' : `${number}`;
}

export default getChapterLabel;
