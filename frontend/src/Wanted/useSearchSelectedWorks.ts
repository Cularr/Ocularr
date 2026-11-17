import { useCallback } from 'react';
import { NewCommandBody } from 'Commands/Command';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand, useExecutingCommands } from 'Commands/useCommands';
import Work from 'Work/Work';

function useSearchSelectedWorks(
  records: Work[],
  getSelectedIds: () => number[],
  refetch: () => void
) {
  const executeCommand = useExecuteCommand();
  const isSearching = useExecutingCommands().some(
    (command) => command.name === CommandNames.ChapterSearch
  );

  const searchSelected = useCallback(() => {
    const selectedIds = getSelectedIds();
    const seriesByWork = new Map<number, Set<number>>();

    records
      .filter(({ id }) => selectedIds.includes(id))
      .forEach(({ id, seriesId }) => {
        seriesByWork.set(id, (seriesByWork.get(id) ?? new Set()).add(seriesId));
      });

    const shared: number[] = [];
    const bySeries = new Map<number, number[]>();

    seriesByWork.forEach((seriesIds, id) => {
      if (seriesIds.size > 1) {
        shared.push(id);
      } else {
        const [seriesId] = seriesIds;
        bySeries.set(seriesId, [...(bySeries.get(seriesId) ?? []), id]);
      }
    });

    const commands: NewCommandBody[] = [...bySeries].map(
      ([seriesId, workIds]) => ({
        name: CommandNames.ChapterSearch,
        seriesId,
        workIds,
      })
    );

    if (shared.length) {
      commands.push({ name: CommandNames.ChapterSearch, workIds: shared });
    }

    const run = (index: number) => {
      executeCommand(commands[index], () => {
        refetch();

        if (index + 1 < commands.length) {
          run(index + 1);
        }
      });
    };

    if (commands.length) {
      run(0);
    }
  }, [records, getSelectedIds, executeCommand, refetch]);

  return { isSearching, searchSelected };
}

export default useSearchSelectedWorks;
