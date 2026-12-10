import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import StatusIndicator from 'Components/StatusIndicator';
import VirtualTableRowCell from 'Components/Table/Cells/TableRowCell';
import { icons } from 'Helpers/Props';
import { hasSelectedEdition } from 'Series/getSeriesMonitored';
import { SeriesStatus } from 'Series/Series';
import { getSeriesStatusDetails } from 'Series/SeriesStatus';
import { useSingleSeries, useToggleSeriesMonitored } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import styles from './SeriesStatusCell.module.css';

function getMonitoredTitle(isAvailable: boolean, monitored: boolean) {
  if (!isAvailable) {
    return translate('Unavailable');
  }

  return monitored
    ? translate('SeriesIsMonitored')
    : translate('SeriesIsUnmonitored');
}

interface SeriesStatusCellProps {
  className: string;
  seriesId: number;
  monitored: boolean;
  status: SeriesStatus;
  isSelectMode: boolean;
  component?: React.ElementType;
}

function SeriesStatusCell({
  className,
  seriesId,
  monitored,
  status,
  isSelectMode,
  component: Component = VirtualTableRowCell,
  ...otherProps
}: SeriesStatusCellProps) {
  const statusDetails = getSeriesStatusDetails(status);
  const series = useSingleSeries(seriesId);
  const isAvailable = !!series && hasSelectedEdition(series);
  const monitoredTitle = getMonitoredTitle(isAvailable, monitored);
  const { toggleSeriesMonitored, isTogglingSeriesMonitored } =
    useToggleSeriesMonitored(seriesId);

  const onMonitoredPress = useCallback(() => {
    toggleSeriesMonitored({ monitored: !monitored });
  }, [monitored, toggleSeriesMonitored]);

  return (
    <Component className={className} {...otherProps}>
      {isSelectMode ? (
        <MonitorToggleButton
          className={styles.statusIcon}
          monitored={monitored}
          title={isAvailable ? undefined : monitoredTitle}
          isDisabled={!isAvailable}
          isSaving={isTogglingSeriesMonitored}
          onPress={onMonitoredPress}
        />
      ) : (
        <StatusIndicator
          className={styles.statusIcon}
          label={monitoredTitle}
          title={monitoredTitle}
        >
          <Icon name={icons.MONITORED} filled={monitored} />
        </StatusIndicator>
      )}

      <StatusIndicator
        className={styles.statusIcon}
        label={statusDetails.message}
        title={`${statusDetails.title}: ${statusDetails.message}`}
      >
        <Icon name={statusDetails.icon} />
      </StatusIndicator>

      {series?.statistics?.hiddenEditionsMonitored ? (
        <StatusIndicator
          className={styles.statusIcon}
          label={translate('HiddenEditions')}
          title={translate('HiddenEditions')}
        >
          <Icon name={icons.EDITIONS} />
        </StatusIndicator>
      ) : null}
    </Component>
  );
}

export default SeriesStatusCell;
