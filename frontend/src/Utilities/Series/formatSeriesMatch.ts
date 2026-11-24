export type SeriesMatchDecision = 'unknown' | 'needsReview' | 'automatic';

export interface SeriesMatch {
  decision: SeriesMatchDecision;
  distance: number;
  reasons: string[];
}

function formatSeriesMatch(distance?: number, reasons: string[] = []) {
  const parts =
    distance == null
      ? reasons
      : [`${Math.round((1 - distance) * 100)}%`, ...reasons];

  return parts.join(' · ');
}

export default formatSeriesMatch;
