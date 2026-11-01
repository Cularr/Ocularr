import classNames from 'classnames';
import moment from 'moment-timezone';
import React, { useCallback, useState } from 'react';
import { useQueueItemForWork } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import getStatusStyle from 'Calendar/getStatusStyle';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons, kinds } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatTime from 'Utilities/Date/formatTime';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import getLastChapterTypeName from 'Work/getLastChapterTypeName';
import WorkDetailsModal from 'Work/WorkDetailsModal';
import workEntities from 'Work/workEntities';
import { useWorkFile } from 'WorkFile/WorkFileProvider';
import CalendarEventQueueDetails from './CalendarEventQueueDetails';
import getCalendarStatusLabel from './getCalendarStatusLabel';
import styles from './CalendarEvent.module.css';

interface CalendarEventProps {
  id: number;
  workId: number;
  seriesId: number;
  workFileId?: number;
  title: string;
  volumeNumber: number;
  chapterNumber: number;
  absoluteChapterNumber?: number;
  releaseDateUtc: string;
  monitored: boolean;
  unverifiedSceneNumbering?: boolean;
  lastChapterType?: string;
  hasFile: boolean;
  grabbed?: boolean;
  onEventModalOpenToggle: (isOpen: boolean) => void;
}

function CalendarEvent(props: CalendarEventProps) {
  const {
    id,
    seriesId,
    workFileId,
    title,
    volumeNumber,
    chapterNumber,
    absoluteChapterNumber,
    releaseDateUtc,
    monitored,
    unverifiedSceneNumbering,
    lastChapterType,
    hasFile,
    grabbed,
    onEventModalOpenToggle,
  } = props;

  const series = useSingleSeries(seriesId);
  const workFile = useWorkFile(workFileId);
  const queueItem = useQueueItemForWork(id);

  const { longDateFormat, timeFormat } = useUiSettingsValues();

  const {
    showChapterInformation,
    showLastChapterIcon,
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
  const endTime = moment(releaseDateUtc).add(series.runtime, 'minutes');
  const isDownloading = !!(queueItem || grabbed);
  const isMonitored = series.monitored && monitored;
  const statusStyle = getStatusStyle(
    hasFile,
    isDownloading,
    startTime,
    endTime,
    isMonitored
  );
  const missingAbsoluteNumber =
    series.ordering === 'sequential' &&
    volumeNumber > 0 &&
    !absoluteChapterNumber;
  const eventLabel = translate('CalendarOpenEpisodeDetails', {
    series: series.title,
    work: `${volumeNumber}x${padNumber(chapterNumber, 2)}`,
    title,
    releaseDate: formatDateTime(releaseDateUtc, longDateFormat, timeFormat),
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
                title={translate('EpisodeMissingAbsoluteNumber')}
              />
            ) : null}

            {unverifiedSceneNumbering && !missingAbsoluteNumber ? (
              <Icon
                className={styles.statusIcon}
                name={icons.WARNING}
                kind={kinds.WARNING}
                title={translate('SceneNumberNotVerified')}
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
                title={translate('EpisodeIsDownloading')}
              />
            ) : null}

            {showCutoffUnmetIcon &&
            !!workFile &&
            workFile.qualityCutoffNotMet ? (
              <Icon
                className={styles.statusIcon}
                name={icons.CUTOFF_NOT_MET}
                kind={kinds.WARNING}
                title={translate('QualityCutoffNotMet')}
              />
            ) : null}

            {chapterNumber === 1 && volumeNumber > 0 ? (
              <Icon
                className={styles.statusIcon}
                name={icons.FIRST_CHAPTER}
                kind={kinds.INFO}
                title={
                  volumeNumber === 1
                    ? translate('SeriesPremiere')
                    : translate('SeasonPremiere')
                }
              />
            ) : null}

            {showLastChapterIcon && lastChapterType ? (
              <Icon
                className={styles.statusIcon}
                name={
                  lastChapterType === 'series'
                    ? icons.LAST_CHAPTER_SERIES
                    : icons.LAST_CHAPTER_VOLUME
                }
                kind={
                  lastChapterType === 'series' ? kinds.DANGER : kinds.WARNING
                }
                title={getLastChapterTypeName(lastChapterType)}
              />
            ) : null}

            {showSpecialIcon && (chapterNumber === 0 || volumeNumber === 0) ? (
              <Icon
                className={styles.statusIcon}
                name={icons.SPECIAL}
                kind={kinds.PINK}
                title={translate('Special')}
              />
            ) : null}
          </div>
        </div>

        {showChapterInformation ? (
          <div className={styles.chapterInfo}>
            <div className={styles.chapterTitle}>{title}</div>

            <div>
              {volumeNumber}x{padNumber(chapterNumber, 2)}
              {series.ordering === 'sequential' && absoluteChapterNumber ? (
                <span className={styles.absoluteChapterNumber}>
                  ({absoluteChapterNumber})
                </span>
              ) : null}
            </div>
          </div>
        ) : null}

        <div className={styles.releaseTime}>
          {formatTime(releaseDateUtc, timeFormat)} -{' '}
          {formatTime(endTime.toISOString(), timeFormat, {
            includeMinuteZero: true,
          })}
        </div>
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
