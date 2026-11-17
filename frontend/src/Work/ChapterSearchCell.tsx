import React, { ReactNode, useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommandExecuting, useExecuteCommand } from 'Commands/useCommands';
import IconButton from 'Components/Link/IconButton';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import useModalOpenState from 'Helpers/Hooks/useModalOpenState';
import { icons } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import formatWorkNumber from 'Work/formatWorkNumber';
import { WorkEntity } from 'Work/useWork';
import { WorkKind } from 'Work/Work';
import WorkDetailsModal from './WorkDetailsModal';
import styles from './ChapterSearchCell.module.css';

interface ChapterSearchCellProps {
  className?: string;
  component?: React.ElementType;
  workId: number;
  workEntity: WorkEntity;
  seriesId: number;
  seriesTitle: string;
  kind: WorkKind;
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  chapterTitle?: string;
  children?: ReactNode;
}

function ChapterSearchCell({
  className = styles.workSearchCell,
  component: Component = TableRowCell,
  workId,
  workEntity,
  seriesId,
  seriesTitle,
  kind,
  volumeNumber,
  number,
  numberLabel,
  chapterTitle = '',
  children,
}: ChapterSearchCellProps) {
  const isSearching = useCommandExecuting(CommandNames.ChapterSearch, {
    workIds: [workId],
  });

  const executeCommand = useExecuteCommand();

  const [isDetailsModalOpen, setDetailsModalOpen, setDetailsModalClosed] =
    useModalOpenState(false);

  const { chapterTerm } = useSingleSeries(seriesId) ?? {};
  const work = formatWorkNumber(
    { kind, volumeNumber, number, numberLabel },
    true,
    chapterTerm
  );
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
      workIds: [workId],
    });
  }, [workId, executeCommand]);

  return (
    <Component className={className}>
      {children}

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
    </Component>
  );
}

export default ChapterSearchCell;
