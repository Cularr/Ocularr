import ReleaseType from 'InteractiveImport/ReleaseType';
import translate from 'Utilities/String/translate';

export default function getReleaseTypeName(
  releaseType?: ReleaseType
): string | null {
  switch (releaseType) {
    case 'singleChapter':
      return translate('SingleEpisode');
    case 'multiChapter':
      return translate('MultiEpisode');
    case 'volumePack':
      return translate('SeasonPack');
    case 'multiVolumePack':
      return translate('MultiSeasonPack');
    default:
      return translate('Unknown');
  }
}
