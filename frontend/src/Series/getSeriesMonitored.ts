import translate from 'Utilities/String/translate';
import Series from './Series';

type SeriesEdition = Pick<Series, 'collections' | 'selectedCollectionId'>;

export function getSelectedEdition({
  collections,
  selectedCollectionId,
}: SeriesEdition) {
  return collections?.find(({ id }) => id === selectedCollectionId);
}

export function hasSelectedEdition(series: SeriesEdition) {
  return getSelectedEdition(series) != null;
}

export default function getSeriesMonitored(series: SeriesEdition) {
  return getSelectedEdition(series)?.monitored ?? false;
}

export function getSeriesMonitoredLabel(series: SeriesEdition) {
  if (!hasSelectedEdition(series)) {
    return translate('Unavailable');
  }

  return getSeriesMonitored(series)
    ? translate('Monitored')
    : translate('Unmonitored');
}

export function withSelectedEditionMonitored<T extends SeriesEdition>(
  series: T,
  monitored?: boolean
): T['collections'] {
  return series.collections.map((c) =>
    c.id === series.selectedCollectionId && monitored != null
      ? { ...c, monitored }
      : c
  );
}
