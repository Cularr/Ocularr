import Work from './Work';

function getChapterLabel({
  number,
  numberLabel,
}: Pick<Work, 'number' | 'numberLabel'>) {
  if (numberLabel?.trim()) {
    return numberLabel.trim();
  }

  return number == null ? '' : `${number}`;
}

export default getChapterLabel;
