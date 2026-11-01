import React from 'react';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import Popover from 'Components/Tooltip/Popover';
import VolumeDetails from 'Series/Index/Select/VolumePass/VolumeDetails';
import { Volume } from 'Series/Series';
import translate from 'Utilities/String/translate';
import styles from './VolumesCell.module.css';

interface SeriesStatusCellProps {
  className: string;
  seriesId: number;
  volumeCount: number;
  volumes: Volume[];
  isSelectMode: boolean;
}

function VolumesCell(props: SeriesStatusCellProps) {
  const {
    className,
    seriesId,
    volumeCount,
    volumes,
    isSelectMode,
    ...otherProps
  } = props;

  return (
    <VirtualTableRowCell className={className} {...otherProps}>
      {isSelectMode ? (
        <Popover
          className={styles.volumeCount}
          anchor={volumeCount}
          title={translate('SeasonDetails')}
          body={<VolumeDetails seriesId={seriesId} volumes={volumes} />}
          position="left"
        />
      ) : (
        volumeCount
      )}
    </VirtualTableRowCell>
  );
}

export default VolumesCell;
