import moment from 'moment-timezone';
import React from 'react';
import {
  useIsQueueDetailsLoaded,
  useQueueItemForWork,
} from 'Activity/Queue/Details/QueueDetailsProvider';
import getQueueStatus from 'Activity/Queue/getQueueStatus';
import QueueStatusMessages from 'Activity/Queue/QueueStatusMessages';
import getStatusStyle from 'Calendar/getStatusStyle';
import CircularProgressBar from 'Components/CircularProgressBar';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import Popover from 'Components/Tooltip/Popover';
import { sizes, tooltipPositions } from 'Helpers/Props';
import { CalendarStatus } from 'typings/Calendar';
import Queue from 'typings/Queue';
import translate from 'Utilities/String/translate';
import Work from 'Work/Work';
import styles from './WorkStatusLabel.module.css';

interface WorkStatusLabelProps {
  work: Work;
  hasFile: boolean;
  seriesMonitored: boolean;
  seriesRuntime: number;
}

function getStatus(
  hasFile: boolean,
  isDownloading: boolean,
  releaseDateUtc: string | undefined,
  runtime: number,
  monitored: boolean
): CalendarStatus {
  return getStatusStyle(
    hasFile,
    isDownloading,
    releaseDateUtc ? moment(releaseDateUtc) : undefined,
    releaseDateUtc ? moment(releaseDateUtc).add(runtime, 'minutes') : undefined,
    monitored
  );
}

function getStatusText(status: CalendarStatus, releaseDateUtc?: string) {
  switch (status) {
    case 'downloaded':
      return translate('Downloaded');
    case 'downloading':
      return translate('Downloading');
    case 'onRelease':
      return translate('OnAir');
    case 'missing':
      return translate('Missing');
    default:
      return releaseDateUtc ? translate('Unaired') : translate('Tba');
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

function WorkStatusLabel({
  work,
  hasFile,
  seriesMonitored,
  seriesRuntime,
}: WorkStatusLabelProps) {
  const queueItemForWork = useQueueItemForWork(work.id);
  const isQueueLoaded = useIsQueueDetailsLoaded();
  const { releaseDateUtc, grabbed, runtime: workRuntime } = work;

  const queueItem =
    queueItemForWork?.trackedDownloadState === 'imported'
      ? undefined
      : queueItemForWork;

  if (grabbed && !hasFile && !isQueueLoaded) {
    return null;
  }

  const monitored = work.monitored && seriesMonitored;
  const runtime = workRuntime || seriesRuntime;
  const isDownloading = !!grabbed && !queueItem;

  const status = getStatus(
    hasFile,
    isDownloading,
    releaseDateUtc,
    runtime,
    monitored
  );

  const textStatus =
    status === 'unmonitored'
      ? getStatus(hasFile, isDownloading, releaseDateUtc, runtime, true)
      : status;

  return (
    <>
      {hasFile || !queueItem ? (
        <Label className={styles[status]} size={sizes.MEDIUM}>
          {getStatusText(textStatus, releaseDateUtc)}
        </Label>
      ) : null}

      {queueItem ? <QueueLabel {...queueItem} /> : null}
    </>
  );
}

export default WorkStatusLabel;
