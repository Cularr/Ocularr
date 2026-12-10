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
import isFirstWork from 'Calendar/isFirstWork';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons, kinds } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import { CalendarItem } from 'typings/Calendar';
import formatTime from 'Utilities/Date/formatTime';
import getReleaseDatePrecision from 'Utilities/Date/getReleaseDatePrecision';
import translate from 'Utilities/String/translate';
import formatWorkNumber from 'Work/formatWorkNumber';
import HiddenEditionIcon from 'Work/HiddenEditionIcon';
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

  const { showWorkInformation, fullColorEvents } = useCalendarOptions();

  const [isExpanded, setIsExpanded] = useState(false);
  const expandedContentId = useId();
  const toggleButtonId = useId();
  const restoreToggleFocus = useRef(false);

  const firstChapter = events[0];
  const lastWork = events[events.length - 1];
  const { releaseDate, releaseDateUtc } = firstChapter;
  const startTime = moment(releaseDateUtc);
  const volumeNumber = firstChapter.volumeNumber;

  const { allDownloaded, anyGrabbed, anyMonitored, allAbsoluteNumbers } =
    useMemo(() => {
      let files = 0;
      let grabbed = 0;
      let monitored = 0;
      let absoluteNumbers = 0;

      events.forEach((event) => {
        if (event.hasFile) {
          files++;
        }

        if (event.grabbed) {
          grabbed++;
        }

        if (event.inMonitoredEdition && event.monitored) {
          monitored++;
        }

        if (event.absoluteNumber) {
          absoluteNumbers++;
        }
      });

      return {
        allDownloaded: files === events.length,
        anyGrabbed: grabbed > 0,
        anyMonitored: monitored > 0,
        allAbsoluteNumbers: absoluteNumbers === events.length,
      };
    }, [events]);

  const anyDownloading = isDownloading || anyGrabbed;

  const statusStyle = getStatusStyle(
    allDownloaded,
    anyDownloading,
    startTime,
    anyMonitored
  );
  const isSequentialChapter =
    series.ordering === 'sequential' && firstChapter.kind === 'chapter';
  const isMissingAbsoluteNumber = isSequentialChapter && !allAbsoluteNumbers;
  const expandLabel = translate('CalendarExpandWorkGroup', {
    count: events.length,
    series: series.title,
    volume: volumeNumber ?? '',
    status: getCalendarStatusLabel(statusStyle),
  });
  const collapseLabel = translate('CalendarCollapseWorkGroup', {
    series: series.title,
    volume: volumeNumber ?? '',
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
              title={translate('ChapterMissingAbsoluteNumber')}
            />
          ) : null}

          {anyDownloading ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.DOWNLOADING}
              title={translate('AWorkIsDownloading')}
            />
          ) : null}

          <HiddenEditionIcon
            titleWrapperClassName={styles.statusIcon}
            works={events}
            series={series}
          />

          {isFirstWork(firstChapter) ? (
            <Icon
              titleWrapperClassName={styles.statusIcon}
              name={icons.FIRST_CHAPTER}
              kind={kinds.INFO}
              title={
                volumeNumber === 1
                  ? translate('FirstWorkInSeries')
                  : translate('FirstWorkInVolume')
              }
            />
          ) : null}
        </div>
      </div>

      <div className={styles.releasingInfo}>
        {getReleaseDatePrecision(releaseDate) === 'time' ? (
          <div className={styles.releaseTime}>
            {formatTime(releaseDateUtc, timeFormat)}
          </div>
        ) : null}

        {showWorkInformation ? (
          <div className={styles.chapterInfo}>
            {formatWorkNumber(firstChapter, true, series.chapterTerm)}-
            {formatWorkNumber(lastWork, false, series.chapterTerm)}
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

      {showWorkInformation ? (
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
