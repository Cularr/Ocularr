import React from 'react';
import {
  useIsQueueDetailsLoaded,
  useQueueItemForWork,
} from 'Activity/Queue/Details/QueueDetailsProvider';
import getQueueStatus from 'Activity/Queue/getQueueStatus';
import QueueStatusMessages from 'Activity/Queue/QueueStatusMessages';
import CircularProgressBar from 'Components/CircularProgressBar';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import Popover from 'Components/Tooltip/Popover';
import { sizes, tooltipPositions } from 'Helpers/Props';
import Queue from 'typings/Queue';
import translate from 'Utilities/String/translate';
import getChapterPartProgress from 'Work/getChapterPartProgress';
import getWorkStatus, { WorkStatusType } from 'Work/getWorkStatus';
import Work from 'Work/Work';
import { useWorkFilesById } from 'WorkFile/WorkFileProvider';
import styles from './WorkStatusLabel.module.css';

interface WorkStatusLabelProps {
  work: Work;
  seriesMonitored: boolean;
}

function getStatusText(
  status: WorkStatusType,
  chapterPartProgress: ReturnType<typeof getChapterPartProgress>
) {
  switch (status) {
    case 'downloaded':
      return translate('Downloaded');
    case 'downloading':
      return translate('Downloading');
    case 'partial':
      return chapterPartProgress.total
        ? translate('PartiallyImportedParts', {
            imported: chapterPartProgress.imported,
            total: chapterPartProgress.total,
          })
        : translate('PartiallyImported');
    case 'missing':
      return translate('Missing');
    default:
      return translate('Unreleased');
  }
}

function QueueLabel({
  title,
  size,
  sizeLeft,
  status,
  trackedDownloadStatus,
  trackedDownloadState,
  statusMessages = [],
  errorMessage,
}: Queue) {
  const {
    iconName,
    title: statusTitle,
    hasWarning,
    hasError,
  } = getQueueStatus({
    sourceTitle: title,
    status,
    trackedDownloadStatus,
    trackedDownloadState,
    errorMessage,
  });

  const showProgress =
    (status === 'downloading' || status === 'paused') &&
    !hasWarning &&
    !hasError &&
    size > 0;

  const progress = showProgress
    ? Math.min(100, Math.max(0, Math.floor(100 - (sizeLeft / size) * 100)))
    : null;

  return (
    <Popover
      anchor={
        <Label className={styles.downloading} size={sizes.MEDIUM} dot={false}>
          {progress == null ? (
            <Icon name={iconName} size={12} />
          ) : (
            <CircularProgressBar
              containerClassName={styles.progress}
              progress={progress}
              size={12}
              strokeWidth={2}
              strokeColor="var(--labelKindColor)"
            />
          )}

          {progress == null ? statusTitle : `${statusTitle} ${progress}%`}
        </Label>
      }
      title={statusTitle}
      body={
        hasWarning || hasError ? (
          <QueueStatusMessages statusMessages={statusMessages} />
        ) : (
          title
        )
      }
      position={tooltipPositions.BOTTOM}
    />
  );
}

function WorkStatusLabel({ work, seriesMonitored }: WorkStatusLabelProps) {
  const queueItemForWork = useQueueItemForWork(work.id);
  const workFiles = useWorkFilesById(work.workFileIds);
  const isQueueLoaded = useIsQueueDetailsLoaded();
  const { grabbed, hasFile } = work;

  const queueItem =
    queueItemForWork?.trackedDownloadState === 'imported'
      ? undefined
      : queueItemForWork;

  if (grabbed && !hasFile && !isQueueLoaded) {
    return null;
  }

  const isDownloading = !!grabbed && !queueItem;
  const status = getWorkStatus(work, isDownloading, seriesMonitored);

  const textStatus =
    status === 'unmonitored'
      ? getWorkStatus(work, isDownloading, seriesMonitored, true)
      : status;

  return (
    <>
      {hasFile || !queueItem ? (
        <Label className={styles[status]} size={sizes.MEDIUM}>
          {getStatusText(textStatus, getChapterPartProgress(work, workFiles))}
        </Label>
      ) : null}

      {queueItem ? <QueueLabel {...queueItem} /> : null}
    </>
  );
}

export default WorkStatusLabel;
