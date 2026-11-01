import React from 'react';
import { useQueueItemForWork } from 'Activity/Queue/Details/QueueDetailsProvider';
import QueueDetails from 'Activity/Queue/QueueDetails';
import Icon from 'Components/Icon';
import ProgressBar from 'Components/ProgressBar';
import StatusIndicator from 'Components/StatusIndicator';
import { icons, kinds, sizes } from 'Helpers/Props';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import useWork, { WorkEntity } from 'Work/useWork';
import { useWorkFile } from 'WorkFile/WorkFileProvider';
import WorkQuality from './WorkQuality';
import styles from './WorkStatus.module.css';

interface WorkStatusProps {
  workId: number;
  workEntity?: WorkEntity;
  workFileId: number | undefined;
}

function WorkStatus({
  workId,
  workEntity = 'works',
  workFileId,
}: WorkStatusProps) {
  const work = useWork(workId, workEntity);
  const queueItem = useQueueItemForWork(workId);
  const workFile = useWorkFile(workFileId);

  const { releaseDateUtc, grabbed, monitored } = work || {};
  const hasWorkFile = !!workFile;
  const isQueued = !!queueItem;
  const hasReleased = isBefore(releaseDateUtc);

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

  if (grabbed) {
    const label = translate('EpisodeIsDownloading');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.DOWNLOADING} />
      </StatusIndicator>
    );
  }

  if (hasWorkFile) {
    const quality = workFile.quality;
    const isCutoffNotMet = workFile.qualityCutoffNotMet;
    const label = translate('EpisodeDownloaded');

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

  if (!releaseDateUtc) {
    const label = translate('Tba');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.TBA} />
      </StatusIndicator>
    );
  }

  if (!monitored) {
    const label = translate('EpisodeIsNotMonitored');

    return (
      <StatusIndicator className={styles.center} label={label} title={label}>
        <Icon name={icons.MONITORED} kind={kinds.DISABLED} />
      </StatusIndicator>
    );
  }

  if (hasReleased) {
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
