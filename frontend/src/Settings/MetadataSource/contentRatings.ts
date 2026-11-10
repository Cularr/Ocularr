export type ContentRatingLevel =
  | 'safe'
  | 'suggestive'
  | 'erotica'
  | 'pornographic';

export const CONTENT_RATING_LEVELS: ContentRatingLevel[] = [
  'safe',
  'suggestive',
  'erotica',
  'pornographic',
];

export function getContentRatings(level: ContentRatingLevel) {
  if (level === 'pornographic') {
    return undefined;
  }

  return CONTENT_RATING_LEVELS.slice(
    0,
    CONTENT_RATING_LEVELS.indexOf(level) + 1
  );
}
