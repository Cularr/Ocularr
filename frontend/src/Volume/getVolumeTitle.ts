import { Volume } from 'Series/Series';
import translate from 'Utilities/String/translate';
import formatVolume from './formatVolume';

export default function getVolumeTitle({
  volumeNumber,
  numberLabel,
}: Pick<Volume, 'volumeNumber' | 'numberLabel'>) {
  const label = numberLabel?.trim();

  if (label) {
    return translate('VolumeNumberToken', { volumeNumber: label });
  }

  return formatVolume(volumeNumber) ?? '';
}
