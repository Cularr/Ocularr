import classNames from 'classnames';
import React, { useCallback } from 'react';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import { Statistics } from 'Series/Series';
import { useToggleVolumeMonitored } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import formatVolume from 'Volume/formatVolume';
import styles from './VolumePassVolume.module.css';

interface VolumePassVolumeProps {
  seriesId: number;
  workId: number;
  volumeNumber: number;
  monitored: boolean;
  statistics: Statistics;
}

function VolumePassVolume(props: VolumePassVolumeProps) {
  const {
    seriesId,
    workId,
    volumeNumber,
    monitored,
    statistics = {
      workFileCount: 0,
      totalChapterCount: 0,
      percentOfChapters: 0,
    },
  } = props;

  const { workFileCount, totalChapterCount, percentOfChapters } = statistics;

  const { toggleVolumeMonitored, isTogglingVolumeMonitored } =
    useToggleVolumeMonitored(seriesId);
  const onVolumeMonitoredPress = useCallback(() => {
    toggleVolumeMonitored({ workId, monitored: !monitored });
  }, [workId, monitored, toggleVolumeMonitored]);

  return (
    <div className={styles.volume}>
      <div className={styles.info}>
        <MonitorToggleButton
          monitored={monitored}
          isSaving={isTogglingVolumeMonitored}
          onPress={onVolumeMonitoredPress}
        />

        <span>{formatVolume(volumeNumber, true)}</span>
      </div>

      <div
        className={classNames(
          styles.works,
          percentOfChapters === 100 && styles.allWorks
        )}
        title={translate('SeasonPassEpisodesDownloaded', {
          workFileCount,
          totalChapterCount,
        })}
      >
        {totalChapterCount === 0
          ? '0/0'
          : `${workFileCount}/${totalChapterCount}`}
      </div>
    </div>
  );
}

export default VolumePassVolume;
