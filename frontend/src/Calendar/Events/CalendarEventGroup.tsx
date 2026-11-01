import classNames from 'classnames';
import moment from 'moment-timezone';
import React, {
  useCallback,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useIsDownloadingWorks } from 'Activity/Queue/Details/QueueDetailsProvider';
import { useCalendarOptions } from 'Calendar/calendarOptionsStore';
import getStatusStyle from 'Calendar/getStatusStyle';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons, kinds } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import { CalendarItem } from 'typings/Calendar';
import formatTime from 'Utilities/Date/formatTime';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import getLastChapterTypeName from 'Work/getLastChapterTypeName';
import CalendarEvent from './CalendarEvent';
import getCalendarStatusLabel from './getCalendarStatusLabel';
import styles from './CalendarEventGroup.module.css';

interface CalendarEventGroupProps {
  workIds: number[];
  seriesId: number;
  events: CalendarItem[];
  onEventModalOpenToggle: (isOpen: boolean) => void;
}

function CalendarEventGroup({
  workIds,
  seriesId,
  events,
  onEventModalOpenToggle,
}: CalendarEventGroupProps) {
  const isDownloading = useIsDownloadingWorks(workIds);
  const series = useSingleSeries(seriesId)!;

  const { timeFormat } = useUiSettingsValues();

  const { showChapterInformation, showLastChapterIcon, fullColorEvents } =
    useCalendarOptions();

  const [isExpanded, setIsExpanded] = useState(false);
  const expandedContentId = useId();
  const toggleButtonId = useId();
  const restoreToggleFocus = useRef(false);

  const firstChapter = events[0];
  const lastWork = events[events.length - 1];
  const releaseDateUtc = firstChapter.releaseDateUtc;
  const startTime = moment(releaseDateUtc);
  const endTime = moment(lastWork.releaseDateUtc).add(
    series.runtime,
    'minutes'
  );
  const volumeNumber = firstChapter.volumeNumber;

  const { allDownloaded, anyGrabbed, anyMonitored, allAbsoluteChapterNumbers } =
    useMemo(() => {
      let files = 0;
      let grabbed = 0;
      let monitored = 0;
      let absoluteChapterNumbers = 0;

      events.forEach((event) => {
        if (event.workFileId) {
          files++;
        }

        if (event.grabbed) {
          grabbed++;
        }

        if (series.monitored && event.monitored) {
          monitored++;
        }

        if (event.absoluteChapterNumber) {
          absoluteChapterNumbers++;
        }
      });

      return {
        allDownloaded: files === events.length,
        anyGrabbed: grabbed > 0,
        anyMonitored: monitored > 0,
        allAbsoluteChapterNumbers: absoluteChapterNumbers === events.length,
      };
    }, [series, events]);

  const anyDownloading = isDownloading || anyGrabbed;

  const statusStyle = getStatusStyle(
    allDownloaded,
    anyDownloading,
    startTime,
    endTime,
    anyMonitored
  );
  const isMissingAbsoluteNumber =
    series.ordering === 'sequential' &&
    volumeNumber > 0 &&
    !allAbsoluteChapterNumbers;
  const expandLabel = translate('CalendarExpandEpisodeGroup', {
    count: events.length,
    series: series.title,
    volume: volumeNumber,
    status: getCalendarStatusLabel(statusStyle),
  });
  const collapseLabel = translate('CalendarCollapseEpisodeGroup', {
    series: series.title,
    volume: volumeNumber,
  });

  const handleExpandPress = useCallback(() => {
    restoreToggleFocus.current = true;
    setIsExpanded((state) => !state);
  }, []);

  useEffect(() => {
    if (restoreToggleFocus.current) {
      document.getElementById(toggleButtonId)?.focus();
      restoreToggleFocus.current = false;
    }
  }, [isExpanded, toggleButtonId]);

  if (isExpanded) {
    return (
      <div>
        <div id={expandedContentId}>
          <ul className={styles.expandedEventList}>
            {events.map((event) => {
              return (
                <li key={event.id}>
                  <CalendarEvent
                    workId={event.id}
                    {...event}
                    onEventModalOpenToggle={onEventModalOpenToggle}
                  />
                </li>
              );
            })}
          </ul>
        </div>

        <Link
          id={toggleButtonId}
          className={styles.collapseContainer}
          aria-label={collapseLabel}
          aria-expanded={true}
          aria-controls={expandedContentId}
          onPress={handleExpandPress}
        >
          <Icon name={icons.COLLAPSE} aria-hidden={true} />
        </Link>
      </div>
    );
  }

  return (
    <div
      className={classNames(
        styles.eventGroup,
        styles[statusStyle],
        fullColorEvents && 'fullColor'
      )}
    >
      <div id={expandedContentId} hidden={true} />

      <div className={styles.info}>
        <div className={styles.seriesTitle}>{series.title}</div>

        <div
          className={classNames(
            styles.statusContainer,
            fullColorEvents && 'fullColor'
          )}
        >
          {isMissingAbsoluteNumber ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.WARNING}
              kind={kinds.WARNING}
              title={translate('EpisodeMissingAbsoluteNumber')}
            />
          ) : null}

          {anyDownloading ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.DOWNLOADING}
              title={translate('AnEpisodeIsDownloading')}
            />
          ) : null}

          {firstChapter.chapterNumber === 1 && volumeNumber > 0 ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.FIRST_CHAPTER}
              kind={kinds.INFO}
              title={
                volumeNumber === 1
                  ? translate('SeriesPremiere')
                  : translate('SeasonPremiere')
              }
            />
          ) : null}

          {showLastChapterIcon && lastWork.lastChapterType ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={
                lastWork.lastChapterType === 'series'
                  ? icons.LAST_CHAPTER_SERIES
                  : icons.LAST_CHAPTER_VOLUME
              }
              kind={
                lastWork.lastChapterType === 'series'
                  ? kinds.DANGER
                  : kinds.WARNING
              }
              title={getLastChapterTypeName(lastWork.lastChapterType)}
            />
          ) : null}
        </div>
      </div>

      <div className={styles.releasingInfo}>
        <div className={styles.releaseTime}>
          {formatTime(releaseDateUtc, timeFormat)} -{' '}
          {formatTime(endTime.toISOString(), timeFormat, {
            includeMinuteZero: true,
          })}
        </div>

        {showChapterInformation ? (
          <div className={styles.chapterInfo}>
            {volumeNumber}x{padNumber(firstChapter.chapterNumber, 2)}-
            {padNumber(lastWork.chapterNumber, 2)}
            {series.ordering === 'sequential' &&
            firstChapter.absoluteChapterNumber &&
            lastWork.absoluteChapterNumber ? (
              <span className={styles.absoluteChapterNumber}>
                ({firstChapter.absoluteChapterNumber}-
                {lastWork.absoluteChapterNumber})
              </span>
            ) : null}
          </div>
        ) : (
          <Link
            id={toggleButtonId}
            className={styles.expandContainerInline}
            aria-label={expandLabel}
            aria-expanded={false}
            aria-controls={expandedContentId}
            onPress={handleExpandPress}
          >
            <Icon name={icons.EXPAND} aria-hidden={true} />
          </Link>
        )}
      </div>

      {showChapterInformation ? (
        <Link
          id={toggleButtonId}
          className={styles.expandContainer}
          aria-label={expandLabel}
          aria-expanded={false}
          aria-controls={expandedContentId}
          onPress={handleExpandPress}
        >
          &nbsp;
          <Icon name={icons.EXPAND} aria-hidden={true} />
          &nbsp;
        </Link>
      ) : null}
    </div>
  );
}

export default CalendarEventGroup;
