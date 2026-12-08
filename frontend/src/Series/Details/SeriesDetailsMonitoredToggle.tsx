import React, { useCallback } from 'react';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import { icons, sizes } from 'Helpers/Props';
import getSeriesMonitored, {
  getSeriesMonitoredLabel,
  hasSelectedEdition,
} from 'Series/getSeriesMonitored';
import Series from 'Series/Series';
import { useToggleSeriesMonitored } from 'Series/useSeries';
import styles from './SeriesDetails.module.css';

interface SeriesDetailsMonitoredToggleProps {
  series: Series;
}

function SeriesDetailsMonitoredToggle({
  series,
}: SeriesDetailsMonitoredToggleProps) {
  const { toggleSeriesMonitored, isTogglingSeriesMonitored } =
    useToggleSeriesMonitored(series.id);

  const monitored = getSeriesMonitored(series);

  const handleMonitorToggle = useCallback(() => {
    toggleSeriesMonitored({
      monitored: !monitored,
    });
  }, [toggleSeriesMonitored, monitored]);

  const isAvailable = hasSelectedEdition(series);

  const label = (
    <Label
      className={styles.detailsLabel}
      size={sizes.LARGE}
      icon={icons.MONITORED}
      iconFilled={monitored}
      interactive={isAvailable}
    >
      <span className={styles.monitoredText}>
        {getSeriesMonitoredLabel(series)}
      </span>
    </Label>
  );

  if (!isAvailable) {
    return label;
  }

  return (
    <Link
      className={styles.monitoredToggle}
      isDisabled={isTogglingSeriesMonitored}
      aria-pressed={monitored}
      onPress={handleMonitorToggle}
    >
      {label}
    </Link>
  );
}

export default SeriesDetailsMonitoredToggle;
