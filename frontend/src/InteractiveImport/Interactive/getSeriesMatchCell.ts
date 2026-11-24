import formatSeriesMatch, {
  SeriesMatch,
} from 'Utilities/Series/formatSeriesMatch';
import translate from 'Utilities/String/translate';

interface SeriesMatchCellProps {
  seriesMatch?: SeriesMatch;
  allowSeriesChange: boolean;
}

function getSeriesMatchCell({
  seriesMatch,
  allowSeriesChange,
}: SeriesMatchCellProps) {
  if (!seriesMatch) {
    return {
      title: allowSeriesChange ? translate('ClickToChangeSeries') : undefined,
      suffix: '',
    };
  }

  return {
    title: formatSeriesMatch(seriesMatch.distance, seriesMatch.reasons),
    suffix:
      seriesMatch.decision === 'automatic'
        ? ''
        : ` (${formatSeriesMatch(seriesMatch.distance)})`,
  };
}

export default getSeriesMatchCell;
