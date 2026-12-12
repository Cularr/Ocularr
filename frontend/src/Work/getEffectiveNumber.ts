import Work from './Work';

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

export default getEffectiveNumber;
