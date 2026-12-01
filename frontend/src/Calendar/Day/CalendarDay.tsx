import classNames from 'classnames';
import moment from 'moment-timezone';
import React from 'react';
import { useCalendarOption } from 'Calendar/calendarOptionsStore';
import * as calendarViews from 'Calendar/calendarViews';
import CalendarEvent from 'Calendar/Events/CalendarEvent';
import CalendarEventGroup from 'Calendar/Events/CalendarEventGroup';
import useCalendar, { useCalendarTime } from 'Calendar/useCalendar';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import {
  CalendarEvent as CalendarEventModel,
  CalendarEventGroup as CalendarEventGroupModel,
  CalendarItem,
} from 'typings/Calendar';
import getReleaseMoment from 'Utilities/Date/getReleaseMoment';
import translate from 'Utilities/String/translate';
import styles from './CalendarDay.module.css';

function sort(items: (CalendarEventModel | CalendarEventGroupModel)[]) {
  return items.sort((a, b) => {
    const aEvent = a.isGroup ? a.events[0] : a;
    const bEvent = b.isGroup ? b.events[0] : b;
    const aDate = getReleaseMoment(
      aEvent.releaseDate,
      aEvent.releaseDateUtc
    ).unix();
    const bDate = getReleaseMoment(
      bEvent.releaseDate,
      bEvent.releaseDateUtc
    ).unix();

    return aDate - bDate;
  });
}

const useCalendarEvents = (date: string) => {
  const { data } = useCalendar();
  const collapseMultipleWorks = useCalendarOption('collapseMultipleWorks');

  const momentDate = moment(date);

  const filtered = data.filter((item) => {
    return momentDate.isSame(
      getReleaseMoment(item.releaseDate, item.releaseDateUtc),
      'day'
    );
  });

  if (!collapseMultipleWorks) {
    return sort(
      filtered.map((item) => ({
        isGroup: false,
        ...item,
      }))
    );
  }

  const groupedObject = Object.groupBy(
    filtered,
    (item: CalendarItem) => `${item.seriesId}-${item.kind}-${item.volumeNumber}`
  );

  const grouped = Object.entries(groupedObject).reduce<
    (CalendarEventModel | CalendarEventGroupModel)[]
  >((acc, [, events]) => {
    if (!events) {
      return acc;
    }

    if (events.length === 1) {
      acc.push({
        isGroup: false,
        ...events[0],
      });
    } else {
      acc.push({
        isGroup: true,
        seriesId: events[0].seriesId,
        volumeNumber: events[0].volumeNumber,
        workIds: events.map((event) => event.id),
        events: events.sort(
          (a, b) =>
            getReleaseMoment(a.releaseDate, a.releaseDateUtc).unix() -
            getReleaseMoment(b.releaseDate, b.releaseDateUtc).unix()
        ),
      });
    }

    return acc;
  }, []);

  return sort(grouped);
};

interface CalendarDayProps {
  date: string;
  isTodaysDate: boolean;
  onEventModalOpenToggle(isOpen: boolean): unknown;
}

function CalendarDay({
  date,
  isTodaysDate,
  onEventModalOpenToggle,
}: CalendarDayProps) {
  const view = useCalendarOption('view');
  const time = useCalendarTime();
  const events = useCalendarEvents(date);
  const { longDateFormat } = useUiSettingsValues();
  const momentDate = moment(date);

  const ref = React.useRef<HTMLTableCellElement>(null);

  React.useEffect(() => {
    if (isTodaysDate && view === calendarViews.MONTH && ref.current) {
      ref.current.scrollIntoView();
    }
  }, [time, isTodaysDate, view]);

  return (
    <td
      ref={ref}
      className={classNames(
        styles.day,
        view === calendarViews.DAY && styles.isSingleDay,
        isTodaysDate && styles.isTodayCell
      )}
    >
      {view === calendarViews.MONTH && (
        <div
          className={classNames(
            styles.dayOfMonth,
            isTodaysDate && styles.isToday,
            !moment(date).isSame(moment(time), 'month') &&
              styles.isDifferentMonth
          )}
        >
          <time
            dateTime={momentDate.format('YYYY-MM-DD')}
            aria-current={isTodaysDate ? 'date' : undefined}
          >
            <span className={styles.fullDate}>
              {momentDate.format(longDateFormat)}
            </span>
            <span aria-hidden={true}>{momentDate.date()}</span>
          </time>
        </div>
      )}
      {!events.length && view === calendarViews.DAY ? (
        <div className={styles.noEvents}>{translate('NoWorksReleasing')}</div>
      ) : null}
      <div>
        {events.map((event) => {
          if (event.isGroup) {
            return (
              <CalendarEventGroup
                key={`${event.seriesId}-${event.events[0].kind}-${event.volumeNumber}`}
                {...event}
                onEventModalOpenToggle={onEventModalOpenToggle}
              />
            );
          }

          return (
            <CalendarEvent
              key={event.id}
              {...event}
              workId={event.id}
              seriesId={event.seriesId}
              releaseDateUtc={event.releaseDateUtc as string}
              onEventModalOpenToggle={onEventModalOpenToggle}
            />
          );
        })}
      </div>
    </td>
  );
}

export default CalendarDay;
