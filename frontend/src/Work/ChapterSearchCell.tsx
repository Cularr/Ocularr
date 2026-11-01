import React, { useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons } from 'Helpers/Props';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import { WorkEntity } from 'Work/useWork';
import WorkDetailsModal from './WorkDetailsModal';
import styles from './ChapterSearchCell.module.css';

interface ChapterSearchCellProps {
  workId: number;
  workEntity: WorkEntity;
  seriesId: number;
  seriesTitle: string;
  volumeNumber: number;
  chapterNumber: number;
  chapterTitle: string;
}

function ChapterSearchCell({
  workId,
  workEntity,
  seriesId,
  seriesTitle,
  volumeNumber,
  chapterNumber,
  chapterTitle,
}: ChapterSearchCellProps) {
  const isSearching = useCommandExecuting(CommandNames.ChapterSearch, {
    chapterIds: [workId],
  });

  const executeCommand = useExecuteCommand();

  const [isDetailsModalOpen, setDetailsModalOpen, setDetailsModalClosed] =
    useModalOpenState(false);

  const work = `${volumeNumber}x${padNumber(chapterNumber, 2)}`;
  const automaticSearchLabel = translate('AutomaticSearchForEpisode', {
    seriesTitle,
    work,
    chapterTitle,
  });
  const interactiveSearchLabel = translate('InteractiveSearchForEpisode', {
    seriesTitle,
    work,
    chapterTitle,
  });

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.ChapterSearch,
      chapterIds: [workId],
    });
  }, [workId, executeCommand]);

  return (
    <TableRowCell className={styles.workSearchCell}>
      <SpinnerIconButton
        name={icons.SEARCH}
        isSpinning={isSearching}
        title={automaticSearchLabel}
        aria-label={automaticSearchLabel}
        onPress={handleSearchPress}
      />

      <IconButton
        name={icons.INTERACTIVE}
        title={interactiveSearchLabel}
        aria-label={interactiveSearchLabel}
        onPress={setDetailsModalOpen}
      />

      <WorkDetailsModal
        isOpen={isDetailsModalOpen}
        workId={workId}
        workEntity={workEntity}
        seriesId={seriesId}
        chapterTitle={chapterTitle}
        selectedTab="search"
        startInteractiveSearch={true}
        onModalClose={setDetailsModalClosed}
      />
    </TableRowCell>
  );
}

export default ChapterSearchCell;
