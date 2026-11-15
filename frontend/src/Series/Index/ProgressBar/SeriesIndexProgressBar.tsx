import React, { useMemo } from 'react';
import { useQueueDetailsForSeries } from 'Activity/Queue/Details/QueueDetailsProvider';
import ProgressBar from 'Components/ProgressBar';
import { sizes } from 'Helpers/Props';
import { SeriesStatus } from 'Series/Series';
import getProgressBarKind from 'Utilities/Series/getProgressBarKind';
import translate from 'Utilities/String/translate';
import styles from './SeriesIndexProgressBar.module.css';

interface SeriesIndexProgressBarProps {
  seriesId: number;
  volumeWorkId?: number;
  monitored: boolean;
  status: SeriesStatus;
  chapterCount: number;
  workFileCount: number;
  totalChapterCount: number;
  width: number;
  detailedProgressBar: boolean;
  isStandalone: boolean;
}

function SeriesIndexProgressBar(props: SeriesIndexProgressBarProps) {
  const {
    seriesId,
    volumeWorkId,
    monitored,
    status,
    chapterCount,
    workFileCount,
    totalChapterCount,
    width,
    detailedProgressBar,
    isStandalone,
  } = props;

  const queueDetails = useQueueDetailsForSeries(seriesId, volumeWorkId);

  const containerClassName = useMemo(() => {
    if (isStandalone) {
      return undefined;
    }

    if (detailedProgressBar) {
      return styles.progressDetailed;
    }

    return styles.progress;
  }, [isStandalone, detailedProgressBar]);

  const newDownloads = queueDetails.count - queueDetails.worksWithFiles;
  const progress = chapterCount ? (workFileCount / chapterCount) * 100 : 100;
  const text = newDownloads
    ? `${workFileCount} + ${newDownloads} / ${chapterCount}`
    : `${workFileCount} / ${chapterCount}`;

  return (
    <ProgressBar
      className={
        detailedProgressBar ? styles.progressBarDetailed : styles.progressBar
      }
      containerClassName={containerClassName}
      progress={progress}
      kind={getProgressBarKind(
        status,
        monitored,
        progress,
        queueDetails.count > 0
      )}
      size={detailedProgressBar ? sizes.MEDIUM : sizes.SMALL}
      showText={detailedProgressBar}
      text={text}
      title={translate('SeriesProgressBarText', {
        workFileCount,
        chapterCount,
        totalChapterCount,
        downloadingCount: queueDetails.count,
      })}
      width={width}
    />
  );
}

export default SeriesIndexProgressBar;
