import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';

export default function formatVolume(
  volumeNumber: number,
  shortFormat?: boolean
) {
  if (volumeNumber === 0) {
    return translate('Specials');
  }

  if (volumeNumber > 0) {
    return shortFormat
      ? `S${padNumber(volumeNumber, 2)}`
      : translate('VolumeNumberToken', { volumeNumber });
  }

  return null;
}
