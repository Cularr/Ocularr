import translate from 'Utilities/String/translate';

export default function formatVolumeNumbers(volumeNumbers: number[]) {
  const first = volumeNumbers[0];
  const last = volumeNumbers[volumeNumbers.length - 1];

  if (volumeNumbers.length === 1) {
    return translate('SeasonNumberToken', { volumeNumber: first });
  }

  if (last - first + 1 === volumeNumbers.length) {
    return translate('SeasonRangeToken', {
      firstVolumeNumber: first,
      lastVolumeNumber: last,
    });
  }

  return translate('SeasonListToken', {
    volumeNumbers: volumeNumbers.join(', '),
  });
}
