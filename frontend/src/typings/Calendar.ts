import Work from 'Work/Work';

export interface CalendarItem extends Omit<Work, 'releaseDateUtc'> {
  releaseDateUtc: string;
}

export interface CalendarEvent extends CalendarItem {
  isGroup: false;
}

export interface CalendarEventGroup {
  isGroup: true;
  seriesId: number;
  volumeNumber: number;
  workIds: number[];
  events: CalendarItem[];
}

export type CalendarStatus =
  | 'downloaded'
  | 'downloading'
  | 'unmonitored'
  | 'onRelease'
  | 'missing'
  | 'unreleased';
