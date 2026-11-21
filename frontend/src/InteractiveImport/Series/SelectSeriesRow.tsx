import React, { SyntheticEvent, useCallback } from 'react';
import IconButton from 'Components/Link/IconButton';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import { icons } from 'Helpers/Props';
import { Creator, SeriesType } from 'Series/Series';
import { SERIES_TYPE_LABELS } from 'Series/seriesTypeLabels';
import {
  formatCreatorNames,
  getMainCreatorNames,
} from 'Utilities/Series/getCreatorNames';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import styles from './SelectSeriesRow.module.css';

interface SelectSeriesRowProps {
  id: number;
  title: string;
  titleSlug: string;
  year: number;
  creators?: Creator[];
  seriesType: SeriesType;
}

function SelectSeriesRow({
  id,
  title,
  titleSlug,
  year,
  creators = [],
  seriesType,
}: SelectSeriesRowProps) {
  const creatorNames = getMainCreatorNames(creators);

  const seriesTypeLabel = SERIES_TYPE_LABELS[seriesType];

  const handleOpenPress = useCallback((event: SyntheticEvent) => {
    event.stopPropagation();
  }, []);

  return (
    <>
      <VirtualTableRowCell className={styles.title}>
        {title}
      </VirtualTableRowCell>

      <VirtualTableRowCell className={styles.year}>{year}</VirtualTableRowCell>

      <VirtualTableRowCell className={styles.creators}>
        <span title={creatorNames.join(', ')}>
          {formatCreatorNames(creatorNames)}
        </span>
      </VirtualTableRowCell>

      <VirtualTableRowCell className={styles.seriesType}>
        {translate(seriesTypeLabel ?? 'Unknown')}
      </VirtualTableRowCell>

      <VirtualTableRowCell className={styles.actions}>
        <IconButton
          name={icons.EXTERNAL_LINK}
          to={getSeriesPath({ id, titleSlug })}
          target="_blank"
          title={translate('OpenSeriesInNewTab')}
          aria-label={translate('OpenSeriesInNewTab')}
          onPress={handleOpenPress}
        />
      </VirtualTableRowCell>
    </>
  );
}

export default SelectSeriesRow;
