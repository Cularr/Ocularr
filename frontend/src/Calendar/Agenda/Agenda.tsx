import { Moment } from 'moment-timezone';
import React, { Fragment } from 'react';
import useCalendar, { useCalendarRange } from 'Calendar/useCalendar';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import getReleaseDatePrecision from 'Utilities/Date/getReleaseDatePrecision';
import getReleaseMoment from 'Utilities/Date/getReleaseMoment';
import AgendaEvent from './AgendaEvent';
import styles from './Agenda.module.css';

function getHeader(
  releaseDate: string | undefined,
  date: Moment,
  longDateFormat: string
) {
  switch (getReleaseDatePrecision(releaseDate)) {
    case 'year':
      return date.format('YYYY');
    case 'month':
      return date.format('MMMM YYYY');
    default:
      return date.format(longDateFormat);
  }
}

function Agenda() {
  const { data } = useCalendar();
  const { start, end } = useCalendarRange();
  const { longDateFormat } = useUiSettingsValues();

  const items = data
    .map((item) => {
      const date = getReleaseMoment(item.releaseDate, item.releaseDateUtc);

      return {
        item,
        date,
        header: getHeader(item.releaseDate, date, longDateFormat),
      };
    })
    .filter(({ date }) => date.isBetween(start, end, 'day', '[]'))
    .sort(
      (a, b) =>
        a.date.clone().startOf('day').diff(b.date.clone().startOf('day')) ||
        a.header.localeCompare(b.header) ||
        a.date.diff(b.date)
    );

  return (
    <div className={styles.agenda}>
      {items.map(({ item, header }, index) => {
        const showHeader = index === 0 || items[index - 1].header !== header;

        return (
          <Fragment key={item.id}>
            {showHeader ? (
              <div className={styles.dayHeader}>{header}</div>
            ) : null}

            <AgendaEvent {...item} />
          </Fragment>
        );
      })}
    </div>
  );
}

export default Agenda;
