import getEffectiveNumber from 'Work/getEffectiveNumber';
import Work from 'Work/Work';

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
