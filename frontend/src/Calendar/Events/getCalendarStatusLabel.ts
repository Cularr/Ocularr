import { CalendarStatus } from 'typings/Calendar';
import translate from 'Utilities/String/translate';

const statusTranslationKeys: Record<CalendarStatus, string> = {
  downloaded: 'CalendarLegendWorkDownloadedTooltip',
  downloading: 'CalendarLegendWorkDownloadingTooltip',
  unmonitored: 'CalendarLegendWorkUnmonitoredTooltip',
  missing: 'CalendarLegendWorkMissingTooltip',
  unreleased: 'CalendarLegendWorkUnreleasedTooltip',
};

function getCalendarStatusLabel(status: CalendarStatus) {
  return translate(statusTranslationKeys[status]);
}

export default getCalendarStatusLabel;
