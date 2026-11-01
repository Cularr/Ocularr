import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useAppDimension } from 'App/appStore';
import CommandNames from 'Commands/CommandNames';
import { useCommands, useExecuteCommand } from 'Commands/useCommands';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import Menu from 'Components/Menu/Menu';
import MenuButton from 'Components/Menu/MenuButton';
import MenuContent from 'Components/Menu/MenuContent';
import MenuItem from 'Components/Menu/MenuItem';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import SpinnerIcon from 'Components/SpinnerIcon';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import Popover from 'Components/Tooltip/Popover';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { align, icons, tooltipPositions } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageWorksOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import SeriesHistoryModal from 'Series/History/SeriesHistoryModal';
import VolumeInteractiveSearchModal from 'Series/Search/VolumeInteractiveSearchModal';
import { Statistics } from 'Series/Series';
import { useSingleSeries, useToggleVolumeMonitored } from 'Series/useSeries';
import { TableOptionsChangePayload } from 'typings/Table';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import isAfter from 'Utilities/Date/isAfter';
import isBefore from 'Utilities/Date/isBefore';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import getToggledRange from 'Utilities/Table/getToggledRange';
import { getQueryKey, useToggleWorksMonitored } from 'Work/useWork';
import { useVolumeWorks } from 'Work/useWorks';
import Work from 'Work/Work';
import {
  setWorkOptions,
  setWorkSort,
  useWorkOptions,
} from 'Work/workOptionsStore';
import VolumeInfo from './VolumeInfo';
import VolumeProgressLabel from './VolumeProgressLabel';
import WorkRow from './WorkRow';
import styles from './SeriesDetailsVolume.module.css';

function getVolumeStatistics(works: Work[]) {
  let chapterCount = 0;
  let workFileCount = 0;
  let totalChapterCount = 0;
  let monitoredChapterCount = 0;
  let hasMonitoredWorks = false;
  const sizeOnDisk = 0;

  works.forEach((work) => {
    if (work.workFileId || (work.monitored && isBefore(work.releaseDateUtc))) {
      chapterCount++;
    }

    if (work.workFileId) {
      workFileCount++;
    }

    if (work.monitored) {
      monitoredChapterCount++;
      hasMonitoredWorks = true;
    }

    totalChapterCount++;
  });

  return {
    chapterCount,
    workFileCount,
    totalChapterCount,
    monitoredChapterCount,
    hasMonitoredWorks,
    sizeOnDisk,
  };
}

function useIsSearching(seriesId: number, volumeNumber: number) {
  const { data: commands } = useCommands();
  return isCommandExecuting(
    findCommand(commands, {
      name: CommandNames.VolumeSearch,
      seriesId,
      volumeNumber,
    })
  );
}

interface SeriesDetailsVolumeProps {
  seriesId: number;
  monitored: boolean;
  volumeNumber: number;
  statistics?: Statistics;
  title?: string;
  isExpanded?: boolean;
  onExpandPress: (volumeNumber: number, isExpanded: boolean) => void;
}

function SeriesDetailsVolume({
  seriesId,
  monitored,
  volumeNumber,
  statistics = {} as Statistics,
  title,
  isExpanded,
  onExpandPress,
}: SeriesDetailsVolumeProps) {
  const executeCommand = useExecuteCommand();
  const { monitored: seriesMonitored, path } = useSingleSeries(seriesId)!;
  const { data: items } = useVolumeWorks(seriesId, volumeNumber);

  const { columns, sortKey, sortDirection } = useWorkOptions();

  const isSmallScreen = useAppDimension('isSmallScreen');
  const isSearching = useIsSearching(seriesId, volumeNumber);

  const { sizeOnDisk = 0 } = statistics;

  const {
    chapterCount,
    workFileCount,
    totalChapterCount,
    monitoredChapterCount,
    hasMonitoredWorks,
  } = getVolumeStatistics(items);

  const previousWorkFileCount = usePrevious(workFileCount);

  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isManageWorksOpen, setIsManageWorksOpen] = useState(false);
  const [isHistoryModalOpen, setIsHistoryModalOpen] = useState(false);
  const [isInteractiveSearchModalOpen, setIsInteractiveSearchModalOpen] =
    useState(false);

  const { toggleWorksMonitored, isToggling, togglingWorkIds } =
    useToggleWorksMonitored(getQueryKey('works')!);

  const { toggleVolumeMonitored, isTogglingVolumeMonitored } =
    useToggleVolumeMonitored(seriesId);

  const lastToggledWork = useRef<number | null>(null);
  const hasSetInitalExpand = useRef(false);

  const volumeNumberTitle =
    volumeNumber === 0
      ? translate('Specials')
      : translate('SeasonNumberToken', { volumeNumber });
  const volumeActionsLabel = translate('SeasonActions', {
    volume: volumeNumberTitle,
  });
  const showWorksLabel = translate('ShowEpisodesForSeason', {
    volume: volumeNumberTitle,
  });
  const hideWorksLabel = translate('HideEpisodesForSeason', {
    volume: volumeNumberTitle,
  });
  const monitorVolumeLabel = translate(
    monitored ? 'StopMonitoringSeason' : 'MonitorSeason',
    { volume: volumeNumberTitle }
  );
  const searchVolumeLabel = translate('SearchForMonitoredEpisodesInSeason', {
    volume: volumeNumberTitle,
  });
  const noMonitoredWorksLabel = translate('NoMonitoredEpisodesInSeason', {
    volume: volumeNumberTitle,
  });
  const interactiveSearchLabel = translate('InteractiveSearchForSeason', {
    volume: volumeNumberTitle,
  });
  const previewRenameLabel = translate('PreviewRenameForSeason', {
    volume: volumeNumberTitle,
  });
  const manageWorksLabel = translate('ManageEpisodeFilesForSeason', {
    volume: volumeNumberTitle,
  });
  const historyLabel = translate('ViewHistoryForSeason', {
    volume: volumeNumberTitle,
  });

  const handleMonitorVolumePress = useCallback(
    (value: boolean) => {
      toggleVolumeMonitored({
        volumeNumber,
        monitored: value,
      });
    },
    [volumeNumber, toggleVolumeMonitored]
  );

  const handleExpandPress = useCallback(() => {
    onExpandPress(volumeNumber, !isExpanded);
  }, [volumeNumber, isExpanded, onExpandPress]);

  const handleMonitorWorkPress = useCallback(
    (workId: number, value: boolean, { shiftKey }: { shiftKey: boolean }) => {
      const lastToggled = lastToggledWork.current;
      const workIds = new Set([workId]);

      if (shiftKey && lastToggled) {
        const { lower, upper } = getToggledRange(items, workId, lastToggled);

        for (let i = lower; i < upper; i++) {
          workIds.add(items[i].id);
        }
      }

      lastToggledWork.current = workId;

      toggleWorksMonitored({
        workIds: Array.from(workIds),
        monitored: value,
      });
    },
    [items, toggleWorksMonitored]
  );

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.VolumeSearch,
      seriesId,
      volumeNumber,
    });
  }, [seriesId, volumeNumber, executeCommand]);

  const handleOrganizePress = useCallback(() => {
    setIsOrganizeModalOpen(true);
  }, []);

  const handleOrganizeModalClose = useCallback(() => {
    setIsOrganizeModalOpen(false);
  }, []);

  const handleManageWorksPress = useCallback(() => {
    setIsManageWorksOpen(true);
  }, []);

  const handleManageWorksModalClose = useCallback(() => {
    setIsManageWorksOpen(false);
  }, []);

  const handleHistoryPress = useCallback(() => {
    setIsHistoryModalOpen(true);
  }, []);

  const handleHistoryModalClose = useCallback(() => {
    setIsHistoryModalOpen(false);
  }, []);

  const handleInteractiveSearchPress = useCallback(() => {
    setIsInteractiveSearchModalOpen(true);
  }, []);

  const handleInteractiveSearchModalClose = useCallback(() => {
    setIsInteractiveSearchModalOpen(false);
  }, []);

  const handleSortPress = useCallback(
    (sortKey: string, sortDirection?: SortDirection) => {
      setWorkSort({
        sortKey,
        sortDirection,
      });
    },
    []
  );

  const handleTableOptionChange = useCallback(
    (payload: TableOptionsChangePayload) => {
      setWorkOptions(payload);
    },
    []
  );

  useEffect(() => {
    if (hasSetInitalExpand.current || items.length === 0) {
      return;
    }

    hasSetInitalExpand.current = true;

    const expand =
      items.some(
        (item) =>
          isAfter(item.releaseDateUtc) ||
          isAfter(item.releaseDateUtc, { days: -30 })
      ) || items.every((item) => !item.releaseDateUtc);

    onExpandPress(volumeNumber, expand && volumeNumber > 0);
  }, [items, seriesId, volumeNumber, onExpandPress]);

  useEffect(() => {
    if ((previousWorkFileCount ?? 0) > 0 && workFileCount === 0) {
      setIsOrganizeModalOpen(false);
      setIsManageWorksOpen(false);
    }
  }, [workFileCount, previousWorkFileCount]);

  return (
    <div className={styles.volume}>
      <div className={styles.header}>
        <div className={styles.left}>
          <MonitorToggleButton
            monitored={monitored}
            isDisabled={!seriesMonitored && !monitored}
            isSaving={isTogglingVolumeMonitored}
            size={24}
            title={monitorVolumeLabel}
            onPress={handleMonitorVolumePress}
          />

          <div className={styles.volumeInfo}>
            <div className={styles.volumeNumber}>{volumeNumberTitle}</div>
            {title ? (
              <div className={styles.volumeTitle} title={title}>
                {title}
              </div>
            ) : null}
          </div>

          <div className={styles.volumeStats}>
            <Popover
              className={styles.chapterCountTooltip}
              canFlip={true}
              anchor={
                <VolumeProgressLabel
                  className={styles.volumeStatsLabel}
                  seriesId={seriesId}
                  volumeNumber={volumeNumber}
                  monitored={monitored}
                  chapterCount={chapterCount}
                  workFileCount={workFileCount}
                />
              }
              title={translate('SeasonInformation')}
              body={
                <div>
                  <VolumeInfo
                    totalChapterCount={totalChapterCount}
                    monitoredChapterCount={monitoredChapterCount}
                    workFileCount={workFileCount}
                    sizeOnDisk={sizeOnDisk}
                  />
                </div>
              }
              position={tooltipPositions.BOTTOM}
            />

            {sizeOnDisk ? (
              <Label
                className={styles.volumeStatsLabel}
                kind="default"
                size="large"
              >
                {formatBytes(sizeOnDisk)}
              </Label>
            ) : null}
          </div>
        </div>

        <Link
          className={styles.expandButton}
          aria-label={isExpanded ? hideWorksLabel : showWorksLabel}
          onPress={handleExpandPress}
        >
          <Icon
            className={styles.expandButtonIcon}
            name={isExpanded ? icons.COLLAPSE : icons.EXPAND}
            title={isExpanded ? hideWorksLabel : showWorksLabel}
            size={24}
          />
          {isSmallScreen ? null : <span>&nbsp;</span>}
        </Link>

        {isSmallScreen ? (
          <Menu
            className={styles.actionsMenu}
            alignMenu={align.RIGHT}
            enforceMaxHeight={false}
          >
            <MenuButton
              className={styles.actionsMenuButton}
              aria-label={volumeActionsLabel}
            >
              <Icon name={icons.ACTIONS} size={22} />
            </MenuButton>

            <MenuContent className={styles.actionsMenuContent}>
              <MenuItem
                isDisabled={
                  isSearching || !hasMonitoredWorks || !seriesMonitored
                }
                aria-label={
                  hasMonitoredWorks && seriesMonitored
                    ? searchVolumeLabel
                    : noMonitoredWorksLabel
                }
                onPress={handleSearchPress}
              >
                <SpinnerIcon
                  className={styles.actionMenuIcon}
                  name={icons.SEARCH}
                  isSpinning={isSearching}
                />

                {translate('Search')}
              </MenuItem>

              <MenuItem
                isDisabled={!totalChapterCount}
                aria-label={interactiveSearchLabel}
                onPress={handleInteractiveSearchPress}
              >
                <Icon
                  className={styles.actionMenuIcon}
                  name={icons.INTERACTIVE}
                />

                {translate('InteractiveSearch')}
              </MenuItem>

              <MenuItem
                isDisabled={!workFileCount}
                aria-label={previewRenameLabel}
                onPress={handleOrganizePress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.ORGANIZE} />

                {translate('PreviewRename')}
              </MenuItem>

              <MenuItem
                isDisabled={!workFileCount}
                aria-label={manageWorksLabel}
                onPress={handleManageWorksPress}
              >
                <Icon
                  className={styles.actionMenuIcon}
                  name={icons.WORK_FILE}
                />

                {translate('ManageEpisodes')}
              </MenuItem>

              <MenuItem
                isDisabled={!totalChapterCount}
                aria-label={historyLabel}
                onPress={handleHistoryPress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.HISTORY} />

                {translate('History')}
              </MenuItem>
            </MenuContent>
          </Menu>
        ) : (
          <div className={styles.actions}>
            <SpinnerIconButton
              className={styles.actionButton}
              name={icons.SEARCH}
              title={
                hasMonitoredWorks && seriesMonitored
                  ? searchVolumeLabel
                  : noMonitoredWorksLabel
              }
              aria-label={
                hasMonitoredWorks && seriesMonitored
                  ? searchVolumeLabel
                  : noMonitoredWorksLabel
              }
              size={20}
              isSpinning={isSearching}
              isDisabled={isSearching || !hasMonitoredWorks || !seriesMonitored}
              onPress={handleSearchPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.INTERACTIVE}
              title={interactiveSearchLabel}
              aria-label={interactiveSearchLabel}
              size={20}
              isDisabled={!totalChapterCount}
              onPress={handleInteractiveSearchPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.ORGANIZE}
              title={previewRenameLabel}
              aria-label={previewRenameLabel}
              size={20}
              isDisabled={!workFileCount}
              onPress={handleOrganizePress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.WORK_FILE}
              title={manageWorksLabel}
              aria-label={manageWorksLabel}
              size={20}
              isDisabled={!workFileCount}
              onPress={handleManageWorksPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.HISTORY}
              title={historyLabel}
              aria-label={historyLabel}
              size={20}
              isDisabled={!totalChapterCount}
              onPress={handleHistoryPress}
            />
          </div>
        )}
      </div>

      <div>
        {isExpanded ? (
          <div className={styles.works}>
            {items.length ? (
              <Table
                columns={columns}
                sortKey={sortKey}
                sortDirection={sortDirection}
                onSortPress={handleSortPress}
                onTableOptionChange={handleTableOptionChange}
              >
                <TableBody>
                  {items.map((item) => {
                    return (
                      <WorkRow
                        key={item.id}
                        columns={columns}
                        {...item}
                        isSaving={
                          isToggling && togglingWorkIds.includes(item.id)
                        }
                        onMonitorWorkPress={handleMonitorWorkPress}
                      />
                    );
                  })}
                </TableBody>
              </Table>
            ) : (
              <div className={styles.noChapters}>
                {translate('NoEpisodesInThisSeason')}
              </div>
            )}

            <div className={styles.collapseButtonContainer}>
              <IconButton
                iconClassName={styles.collapseButtonIcon}
                name={icons.COLLAPSE}
                size={20}
                title={hideWorksLabel}
                aria-label={hideWorksLabel}
                onPress={handleExpandPress}
              />
            </div>
          </div>
        ) : null}
      </div>

      <OrganizePreviewModal
        isOpen={isOrganizeModalOpen}
        seriesId={seriesId}
        volumeNumber={volumeNumber}
        onModalClose={handleOrganizeModalClose}
      />

      <InteractiveImportModal
        isOpen={isManageWorksOpen}
        seriesId={seriesId}
        volumeNumber={volumeNumber}
        title={volumeNumberTitle}
        folder={path}
        optionsStore={manageWorksOptionsStore}
        showSeries={false}
        allowSeriesChange={false}
        showDelete={true}
        showImportMode={false}
        modalTitle={translate('ManageEpisodes')}
        onModalClose={handleManageWorksModalClose}
      />

      <SeriesHistoryModal
        isOpen={isHistoryModalOpen}
        seriesId={seriesId}
        volumeNumber={volumeNumber}
        onModalClose={handleHistoryModalClose}
      />

      <VolumeInteractiveSearchModal
        isOpen={isInteractiveSearchModalOpen}
        chapterCount={totalChapterCount}
        seriesId={seriesId}
        volumeNumber={volumeNumber}
        onModalClose={handleInteractiveSearchModalClose}
      />
    </div>
  );
}

export default SeriesDetailsVolume;
