import translate from 'Utilities/String/translate';

export default function formatVolumeNumbers(volumeNumbers: number[]) {
  const first = volumeNumbers[0];
  const last = volumeNumbers[volumeNumbers.length - 1];

  if (volumeNumbers.length === 1) {
    return translate('VolumeNumberToken', { volumeNumber: first });
  }

  if (last - first + 1 === volumeNumbers.length) {
    return translate('VolumeRangeToken', {
      firstVolumeNumber: first,
      lastVolumeNumber: last,
    });
  }

  return translate('VolumeListToken', {
    volumeNumbers: volumeNumbers.join(', '),
  });
}
