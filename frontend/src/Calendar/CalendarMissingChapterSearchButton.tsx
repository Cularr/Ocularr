import React, { useCallback } from 'react';
import { useQueueDetails } from 'Activity/Queue/Details/QueueDetailsProvider';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import PageToolbarButton from 'Components/Page/Toolbar/PageToolbarButton';
import { icons } from 'Helpers/Props';
import getReleaseMoment from 'Utilities/Date/getReleaseMoment';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import useCalendar, {
  setCalendarSearchMissingWorkIds,
  useCalendarRange,
  useCalendarSearchMissingWorkIds,
} from './useCalendar';

const useMissingWorkIdsSelector = () => {
  const { start, end } = useCalendarRange();
  const { data } = useCalendar();
  const queueDetails = useQueueDetails();

  return data.reduce<number[]>((acc, work) => {
    if (
      !work.hasFile &&
      getReleaseMoment(work.releaseDate, work.releaseDateUtc).isBetween(
        start,
        end,
        'day',
        '[]'
      ) &&
      isBefore(work.releaseDateUtc) &&
      !queueDetails.some((details) => details.workIds?.includes(work.id))
    ) {
      acc.push(work.id);
    }

    return acc;
  }, []);
};

export default function CalendarMissingChapterSearchButton() {
  const executeCommand = useExecuteCommand();
  const searchMissingWorkIds = useCalendarSearchMissingWorkIds();
  const missingWorkIds = useMissingWorkIdsSelector();

  const isSearchingWorks = useCommandExecuting(CommandNames.ChapterSearch, {
    workIds: searchMissingWorkIds,
  });

  const isSearchingForMissing = !!searchMissingWorkIds && isSearchingWorks;

  const handlePress = useCallback(() => {
    setCalendarSearchMissingWorkIds(missingWorkIds);

    executeCommand({
      name: CommandNames.ChapterSearch,
      workIds: missingWorkIds,
    });
  }, [missingWorkIds, executeCommand]);

  return (
    <PageToolbarButton
      label={translate('SearchForMissing')}
      iconName={icons.SEARCH}
      isDisabled={!missingWorkIds.length}
      isSpinning={isSearchingForMissing}
      onPress={handlePress}
    />
  );
}
