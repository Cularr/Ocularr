import React from 'react';
import { useQueueItemForWork } from 'Activity/Queue/Details/QueueDetailsProvider';
import QueueDetails from 'Activity/Queue/QueueDetails';
import Icon from 'Components/Icon';
import ProgressBar from 'Components/ProgressBar';
import StatusIndicator from 'Components/StatusIndicator';
import { icons, kinds, sizes } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import getSplitProgress from 'Work/getSplitProgress';
import getWorkStatus from 'Work/getWorkStatus';
import useWork, { WorkEntity } from 'Work/useWork';
import { useWorkFilesById } from 'WorkFile/WorkFileProvider';
import WorkQuality from './WorkQuality';
import styles from './WorkStatus.module.css';

interface WorkStatusProps {
  workId: number;
  workEntity?: WorkEntity;
  workFileIds: number[];
}

function WorkStatus({
  workId,
  workEntity = 'works',
  workFileIds,
}: WorkStatusProps) {
  const work = useWork(workId, workEntity);
  const series = useSingleSeries(work?.seriesId);
  const queueItem = useQueueItemForWork(workId);
  const workFiles = useWorkFilesById(workFileIds);
  const workFile =
    workFiles.find((file) => file.qualityCutoffNotMet) ?? workFiles[0];
  const isQueued = !!queueItem;

  if (!work) {
    return null;
  }

  if (isQueued) {
    const { sizeLeft, size } = queueItem;

    const progress = size ? 100 - (sizeLeft / size) * 100 : 0;

    return (
      <StatusIndicator
        className={styles.center}
        label={translate('EpisodeIsDownloading')}
      >
        <QueueDetails
          {...queueItem}
          progressBar={
            <ProgressBar
              progress={progress}
              kind={kinds.PURPLE}
              size={sizes.MEDIUM}
            />
          }
        />
      </StatusIndicator>
    );
  }

  if (work.grabbed) {
    const label = translate('EpisodeIsDownloading');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.DOWNLOADING} />
      </StatusIndicator>
    );
  }

  const status = getWorkStatus(work, false, series?.monitored ?? true);

  if (status === 'downloaded') {
    const label = translate('EpisodeDownloaded');

    if (!workFile) {
      return (
        <StatusIndicator className={styles.center} label={label} title={label}>
          <Icon name={icons.DOWNLOADED} />
        </StatusIndicator>
      );
    }

    const quality = workFile.quality;
    const isCutoffNotMet = workFile.qualityCutoffNotMet;

    return (
      <StatusIndicator className={styles.center} label={label}>
        <WorkQuality
          quality={quality}
          size={workFile.size}
          isCutoffNotMet={isCutoffNotMet}
          title={label}
        />
      </StatusIndicator>
    );
  }

  if (status === 'unmonitored') {
    const label = translate('EpisodeIsNotMonitored');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MONITORED} kind={kinds.DISABLED} />
      </StatusIndicator>
    );
  }

  if (status === 'partial') {
    const { imported, total } = getSplitProgress(work, workFiles);

    const label = total
      ? translate('PartiallyImportedParts', { imported, total })
      : translate('PartiallyImported');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MISSING} kind={kinds.WARNING} />
      </StatusIndicator>
    );
  }

  if (status === 'missing') {
    const label = translate('EpisodeMissingFromDisk');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MISSING} />
      </StatusIndicator>
    );
  }

  const label = translate('EpisodeHasNotAired');

  return (
    <StatusIndicator className={styles.center} label={label} title={label}>
      <Icon name={icons.NOT_RELEASED} />
    </StatusIndicator>
  );
}

export default WorkStatus;
