import classNames from 'classnames';
import moment from 'moment-timezone';
import React, { useCallback, useState } from 'react';
import { useQueueItemForWork } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import getStatusStyle from 'Calendar/getStatusStyle';
import isFirstWork from 'Calendar/isFirstWork';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons, kinds } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatReleaseDate from 'Utilities/Date/formatReleaseDate';
import formatTime from 'Utilities/Date/formatTime';
import getReleaseDatePrecision from 'Utilities/Date/getReleaseDatePrecision';
import translate from 'Utilities/String/translate';
import formatWorkNumber from 'Work/formatWorkNumber';
import HiddenEditionIcon from 'Work/HiddenEditionIcon';
import { WorkCountType, WorkKind } from 'Work/Work';
import WorkDetailsModal from 'Work/WorkDetailsModal';
import workEntities from 'Work/workEntities';
import { useWorkFilesById } from 'WorkFile/WorkFileProvider';
import CalendarEventQueueDetails from './CalendarEventQueueDetails';
import getCalendarStatusLabel from './getCalendarStatusLabel';
import styles from './CalendarEvent.module.css';

interface CalendarEventProps {
  id: number;
  workId: number;
  seriesId: number;
  workFileIds: number[];
  kind: WorkKind;
  countType: WorkCountType;
  title?: string;
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  absoluteNumber?: number;
  releaseDate?: string;
  releaseDateUtc: string;
  monitored: boolean;
  inEdition: boolean;
  inMonitoredEdition: boolean;
  hasFile: boolean;
  grabbed?: boolean;
  onEventModalOpenToggle: (isOpen: boolean) => void;
}

function CalendarEvent(props: CalendarEventProps) {
  const {
    id,
    seriesId,
    workFileIds,
    kind,
    countType,
    title,
    volumeNumber,
    number,
    numberLabel,
    absoluteNumber,
    releaseDate,
    releaseDateUtc,
    monitored,
    inEdition,
    inMonitoredEdition,
    hasFile,
    grabbed,
    onEventModalOpenToggle,
  } = props;

  const series = useSingleSeries(seriesId);
  const workFiles = useWorkFilesById(workFileIds);
  const queueItem = useQueueItemForWork(id);

  const { longDateFormat, timeFormat } = useUiSettingsValues();

  const {
    showWorkInformation,
    showSpecialIcon,
    showCutoffUnmetIcon,
    fullColorEvents,
  } = useCalendarOptions();

  const [isDetailsModalOpen, setIsDetailsModalOpen] = useState(false);

  const handlePress = useCallback(() => {
    setIsDetailsModalOpen(true);
    onEventModalOpenToggle(true);
  }, [onEventModalOpenToggle]);

  const handleDetailsModalClose = useCallback(() => {
    setIsDetailsModalOpen(false);
    onEventModalOpenToggle(false);
  }, [onEventModalOpenToggle]);

  if (!series) {
    return null;
  }

  const startTime = moment(releaseDateUtc);
  const isDownloading = !!(queueItem || grabbed);
  const isMonitored = inMonitoredEdition && monitored;
  const statusStyle = getStatusStyle(
    hasFile,
    isDownloading,
    startTime,
    isMonitored
  );
  const missingAbsoluteNumber =
    series.ordering === 'sequential' && kind === 'chapter' && !absoluteNumber;
  const isCutoffNotMet = workFiles.some((file) => file.qualityCutoffNotMet);
  const workNumber = formatWorkNumber(
    { kind, volumeNumber, number, numberLabel },
    true,
    series.chapterTerm
  );
  const eventLabel = translate('CalendarOpenWorkDetails', {
    series: series.title,
    work: workNumber,
    title: title ?? '',
    releaseDate: formatReleaseDate(
      releaseDate,
      releaseDateUtc,
      longDateFormat,
      timeFormat
    ),
    status: getCalendarStatusLabel(statusStyle),
  });

  return (
    <div
      className={classNames(
        styles.event,
        styles[statusStyle],
        fullColorEvents && 'fullColor'
      )}
    >
      <Link
        className={styles.underlay}
        aria-label={eventLabel}
        onPress={handlePress}
      />

      <div className={styles.overlay}>
        <div className={styles.info}>
          <div className={styles.seriesTitle}>{series.title}</div>

          <div
            className={classNames(
              styles.statusContainer,
              fullColorEvents && 'fullColor'
            )}
          >
            {missingAbsoluteNumber ? (
              <Icon
                className={styles.statusIcon}
                name={icons.WARNING}
                kind={kinds.WARNING}
                title={translate('ChapterMissingAbsoluteNumber')}
              />
            ) : null}

            {queueItem ? (
              <span className={styles.statusIcon}>
                <CalendarEventQueueDetails {...queueItem} />
              </span>
            ) : null}

            {!queueItem && grabbed ? (
              <Icon
                className={styles.statusIcon}
                name={icons.DOWNLOADING}
                title={translate('WorkIsDownloading')}
              />
            ) : null}

            {showCutoffUnmetIcon && isCutoffNotMet ? (
              <Icon
                className={styles.statusIcon}
                name={icons.CUTOFF_NOT_MET}
                kind={kinds.WARNING}
                title={translate('QualityCutoffNotMet')}
              />
            ) : null}

            {isFirstWork({ volumeNumber, number, numberLabel }) ? (
              <Icon
                className={styles.statusIcon}
                name={icons.FIRST_CHAPTER}
                kind={kinds.INFO}
                title={
                  volumeNumber === 1
                    ? translate('FirstWorkInSeries')
                    : translate('FirstWorkInVolume')
                }
              />
            ) : null}

            <HiddenEditionIcon
              titleWrapperClassName={styles.statusIcon}
              works={[{ id, inEdition, inMonitoredEdition, monitored }]}
              series={series}
            />

            {showSpecialIcon && countType === 'extra' ? (
              <Icon
                className={styles.statusIcon}
                name={icons.SPECIAL}
                kind={kinds.PINK}
                title={translate('Extra')}
              />
            ) : null}
          </div>
        </div>

        {showWorkInformation ? (
          <div className={styles.chapterInfo}>
            <div className={styles.chapterTitle}>{title}</div>

            <div>{workNumber}</div>
          </div>
        ) : null}

        {getReleaseDatePrecision(releaseDate) === 'time' ? (
          <div className={styles.releaseTime}>
            {formatTime(releaseDateUtc, timeFormat)}
          </div>
        ) : null}
      </div>

      <WorkDetailsModal
        isOpen={isDetailsModalOpen}
        workId={id}
        workEntity={workEntities.CALENDAR}
        seriesId={series.id}
        chapterTitle={title}
        onModalClose={handleDetailsModalClose}
      />
    </div>
  );
}

export default CalendarEvent;
