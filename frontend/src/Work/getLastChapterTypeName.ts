import translate from 'Utilities/String/translate';

export default function getLastChapterTypeName(
  lastChapterType?: string
): string | null {
  switch (lastChapterType) {
    case 'series':
      return translate('SeriesFinale');
    case 'volume':
      return translate('SeasonFinale');
    case 'midvolume':
      return translate('MidseasonFinale');
    default:
      return null;
  }
}
