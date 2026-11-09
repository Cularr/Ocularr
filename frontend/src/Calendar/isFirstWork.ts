import Work from 'Work/Work';

function getEffectiveNumber({
  number,
  numberLabel,
}: Pick<Work, 'number' | 'numberLabel'>) {
  const label = numberLabel?.trim();

  if (!label) {
    return number;
  }

  return /^[+-]?(\d+\.?\d*|\.\d+)$/.test(label) ? Number(label) : undefined;
}

function isFirstWork({
  volumeNumber,
  number,
  numberLabel,
}: Pick<Work, 'volumeNumber' | 'number' | 'numberLabel'>) {
  return (
    volumeNumber !== 0 && getEffectiveNumber({ number, numberLabel }) === 1
  );
}

export default isFirstWork;
