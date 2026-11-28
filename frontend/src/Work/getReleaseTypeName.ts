import ReleaseType from 'InteractiveImport/ReleaseType';
import translate from 'Utilities/String/translate';

export default function getReleaseTypeName(
  releaseType?: ReleaseType
): string | null {
  switch (releaseType) {
    case 'singleChapter':
      return translate('SingleChapter');
    case 'multiChapter':
      return translate('MultiChapter');
    case 'volumePack':
      return translate('VolumePack');
    case 'multiVolumePack':
      return translate('MultiVolumePack');
    default:
      return translate('Unknown');
  }
}
