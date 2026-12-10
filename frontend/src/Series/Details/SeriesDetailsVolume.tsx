import React, {
  RefObject,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useAppDimension } from 'App/appStore';
import { CommandBody } from 'Commands/Command';
import CommandNames from 'Commands/CommandNames';
import { useCommands, useExecuteCommand } from 'Commands/useCommands';
import Icon from 'Components/Icon';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import SpinnerIconButton from 'Components/Link/SpinnerIconButton';
import Menu from 'Components/Menu/Menu';
import MenuButton from 'Components/Menu/MenuButton';
import MenuContent from 'Components/Menu/MenuContent';
import MenuItem from 'Components/Menu/MenuItem';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import Scroller from 'Components/Scroller/Scroller';
import SpinnerIcon from 'Components/SpinnerIcon';
import Popover from 'Components/Tooltip/Popover';
import usePrevious from 'Helpers/Hooks/usePrevious';
import useVirtualRows from 'Helpers/Hooks/useVirtualRows';
import {
  align,
  icons,
  scrollDirections,
  tooltipPositions,
} from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageWorksOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import RetagPreviewModal from 'Retag/RetagPreviewModal';
import getSeriesMonitored from 'Series/getSeriesMonitored';
import SeriesHistoryModal from 'Series/History/SeriesHistoryModal';
import VolumeInteractiveSearchModal from 'Series/Search/VolumeInteractiveSearchModal';
import { Statistics } from 'Series/Series';
import { useSingleSeries, useToggleVolumeMonitored } from 'Series/useSeries';
import { TableOptionsChangePayload } from 'typings/Table';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import isAfter from 'Utilities/Date/isAfter';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import getToggledRange from 'Utilities/Table/getToggledRange';
import { getChildWorksByParentId, getEditionWorks } from 'Work/getChildWorks';
import useWork, { getQueryKey, useToggleWorksMonitored } from 'Work/useWork';
import useWorks, { useSortedWorks } from 'Work/useWorks';
import Work from 'Work/Work';
import WorkDetailsModal from 'Work/WorkDetailsModal';
import WorkDetailsTab from 'Work/WorkDetailsTab';
import {
  setWorkOptions,
  setWorkSort,
  useWorkOptions,
} from 'Work/workOptionsStore';
import { getWorkTerm } from 'Work/workTerms';
import hasCounterpartFiles from './hasCounterpartFiles';
import useWorkTableLayout from './useWorkTableLayout';
import VolumeInfo from './VolumeInfo';
import VolumeProgressLabel from './VolumeProgressLabel';
import VolumeStatsLabels from './VolumeStatsLabels';
import WorkRowGroup from './WorkRowGroup';
import WorkTableHeader from './WorkTableHeader';
import WorkTableSizer from './WorkTableSizer';
import styles from './SeriesDetailsVolume.module.css';

const WORK_ROW_HEIGHT = 45.15;

function getVolumeStatistics(works: Work[], isMissing: boolean) {
  let chapterCount = 0;
  let workFileCount = 0;
  let totalChapterCount = 0;
  let monitoredChapterCount = 0;
  let hasMonitoredWorks = false;
  const sizeOnDisk = 0;

  works.forEach((work) => {
    const isCovered =
      !isMissing &&
      (work.fileState === 'direct' || work.fileState === 'indirect');

    if (
      isCovered ||
      (work.monitored &&
        (!work.releaseDateUtc || isBefore(work.releaseDateUtc)))
    ) {
      chapterCount++;
    }

    if (isCovered) {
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

function getStatisticsCounts({
  chapterCount = 0,
  workFileCount = 0,
  totalChapterCount = 0,
  monitoredChapterCount = 0,
}: Statistics) {
  return {
    chapterCount,
    workFileCount,
    totalChapterCount,
    monitoredChapterCount,
    hasMonitoredWorks: monitoredChapterCount > 0,
  };
}

function useIsSearching(
  seriesId: number,
  volumeWorkId: number | undefined,
  yearNumber: number | undefined,
  workIds: number[]
) {
  const { data: commands } = useCommands();

  let options: Partial<CommandBody> = {
    name: CommandNames.ChapterSearch,
    workIds,
  };

  if (volumeWorkId != null) {
    options = { name: CommandNames.VolumeSearch, seriesId, volumeWorkId };
  } else if (yearNumber != null) {
    options = {
      name: CommandNames.VolumeSearch,
      seriesId,
      volumeNumber: yearNumber,
    };
  }

  return isCommandExecuting(findCommand(commands, options));
}

interface SeriesDetailsVolumeProps {
  seriesId: number;
  volumeWorkId?: number;
  label: string;
  works: Work[];
  isExtras: boolean;
  monitored: boolean;
  volumeNumber: number;
  statistics?: Statistics;
  title?: string;
  isExpanded?: boolean;
  scrollerRef: RefObject<HTMLElement>;
  onExpandPress: (volumeNumber: number, isExpanded: boolean) => void;
}

const DEFAULT_CHILD_WORKS: Work[] = [];

function SeriesDetailsVolume({
  seriesId,
  volumeWorkId,
  label,
  works,
  isExtras,
  monitored,
  volumeNumber,
  statistics = {} as Statistics,
  title,
  isExpanded,
  scrollerRef,
  onExpandPress,
}: SeriesDetailsVolumeProps) {
  const executeCommand = useExecuteCommand();
  const series = useSingleSeries(seriesId)!;
  const { path, ordering, chapterTerm, title: seriesTitle } = series;
  const seriesMonitored = getSeriesMonitored(series);
  const items = useSortedWorks(works, ordering);
  const { data: seriesWorks } = useWorks({ seriesId }, { isShared: false });
  const childWorksByParentId = useMemo(
    () => getChildWorksByParentId(getEditionWorks(seriesWorks)),
    [seriesWorks]
  );
  const [expandedWorkIds, setExpandedWorkIds] = useState<Set<number>>(
    () => new Set()
  );
  const groupRowCounts = useMemo(
    () =>
      items.map((item) =>
        expandedWorkIds.has(item.id)
          ? 1 + (childWorksByParentId.get(item.id)?.length ?? 0)
          : 1
      ),
    [items, childWorksByParentId, expandedWorkIds]
  );
  const {
    topSpacerRef,
    isVirtual,
    startGroup,
    endGroup,
    topSpacerHeight,
    bottomSpacerHeight,
  } = useVirtualRows(
    groupRowCounts,
    WORK_ROW_HEIGHT,
    scrollerRef,
    !!isExpanded
  );
  const volumeWork = useWork(volumeWorkId, 'works') as Work | undefined;
  const queueWorks = useMemo(
    () => (works.length || !volumeWork ? works : [volumeWork]),
    [works, volumeWork]
  );
  const yearNumber =
    volumeWorkId == null && ordering === 'chronological'
      ? volumeNumber
      : undefined;
  const hasScope = volumeWorkId != null || yearNumber != null;
  const monitoredWorkIds = useMemo(
    () => works.filter((work) => work.monitored).map((work) => work.id),
    [works]
  );

  const { columns, sortKey, sortDirection } = useWorkOptions();
  const gridTemplateColumns = useWorkTableLayout(ordering, columns);

  const isSmallScreen = useAppDimension('isSmallScreen');
  const isSearching = useIsSearching(
    seriesId,
    volumeWorkId,
    yearNumber,
    monitoredWorkIds
  );

  const { sizeOnDisk = 0 } = statistics;

  const {
    chapterCount,
    workFileCount,
    totalChapterCount,
    monitoredChapterCount,
    hasMonitoredWorks,
  } = useMemo(
    () =>
      items.length
        ? getVolumeStatistics(items, volumeWork?.fileState === 'missing')
        : getStatisticsCounts(statistics),
    [items, statistics, volumeWork]
  );
  const hasFiles = useMemo(
    () =>
      workFileCount > 0 ||
      hasCounterpartFiles(series, seriesWorks, volumeWorkId),
    [workFileCount, series, seriesWorks, volumeWorkId]
  );

  const previousWorkFileCount = usePrevious(workFileCount);

  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isRetagModalOpen, setIsRetagModalOpen] = useState(false);
  const [isManageWorksOpen, setIsManageWorksOpen] = useState(false);
  const [isHistoryModalOpen, setIsHistoryModalOpen] = useState(false);
  const [isInteractiveSearchModalOpen, setIsInteractiveSearchModalOpen] =
    useState(false);
  const [workDetailsTab, setWorkDetailsTab] = useState<WorkDetailsTab | null>(
    null
  );

  const { toggleWorksMonitored, isToggling, togglingWorkIds } =
    useToggleWorksMonitored(getQueryKey('works')!);

  const { toggleVolumeMonitored, isTogglingVolumeMonitored } =
    useToggleVolumeMonitored(seriesId);

  const lastToggledWork = useRef<number | null>(null);
  const lastToggledChildWorks = useRef(new Map<number, number>());
  const hasSetInitalExpand = useRef(false);

  const workKind = works[0]?.kind ?? 'chapter';
  const kind = getWorkTerm(workKind, chapterTerm).pluralLowercase();
  const scopeLabel = hasScope ? label : seriesTitle;
  const volumeActionsLabel = translate('VolumeActions', {
    volume: scopeLabel,
  });
  const showWorksLabel = translate('ShowWorksForVolume', {
    kind,
    volume: scopeLabel,
  });
  const hideWorksLabel = translate('HideWorksForVolume', {
    kind,
    volume: scopeLabel,
  });
  const monitorVolumeLabel = translate(
    monitored ? 'StopMonitoringVolume' : 'MonitorVolume',
    { volume: scopeLabel }
  );
  const searchVolumeLabel = translate('SearchForMonitoredWorksInVolume', {
    kind,
    volume: scopeLabel,
  });
  const noMonitoredWorksLabel = translate('NoMonitoredWorksInVolume', {
    kind,
    volume: scopeLabel,
  });
  const interactiveSearchLabel = translate('InteractiveSearchForVolume', {
    kind,
    volume: scopeLabel,
  });
  const previewRenameLabel = translate('PreviewRenameForVolume', {
    volume: scopeLabel,
  });
  const previewRetagLabel = translate('PreviewRetagForVolume', {
    volume: scopeLabel,
  });
  const manageWorksLabel = translate('ManageWorkFilesForVolume', {
    volume: scopeLabel,
  });
  const historyLabel = translate('ViewHistoryForVolume', {
    volume: scopeLabel,
  });

  const handleMonitorVolumePress = useCallback(
    (value: boolean) => {
      if (volumeWorkId == null) {
        toggleWorksMonitored({
          seriesId,
          workIds: works.map((work) => work.id),
          monitored: value,
        });

        return;
      }

      toggleVolumeMonitored({
        workId: volumeWorkId,
        monitored: value,
      });
    },
    [seriesId, volumeWorkId, works, toggleVolumeMonitored, toggleWorksMonitored]
  );

  const handleExpandPress = useCallback(() => {
    onExpandPress(volumeNumber, !isExpanded);
  }, [volumeNumber, isExpanded, onExpandPress]);

  const handleWorkExpandPress = useCallback((workId: number) => {
    setExpandedWorkIds((current) => {
      const next = new Set(current);

      if (!next.delete(workId)) {
        next.add(workId);
      }

      return next;
    });
  }, []);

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
        seriesId,
        workIds: Array.from(workIds),
        monitored: value,
      });
    },
    [seriesId, items, toggleWorksMonitored]
  );

  const handleSearchPress = useCallback(() => {
    if (!hasScope) {
      executeCommand({
        name: CommandNames.ChapterSearch,
        workIds: monitoredWorkIds,
      });

      return;
    }

    executeCommand({
      name: CommandNames.VolumeSearch,
      seriesId,
      volumeWorkId,
      volumeNumber: yearNumber,
    });
  }, [
    seriesId,
    volumeWorkId,
    yearNumber,
    hasScope,
    monitoredWorkIds,
    executeCommand,
  ]);

  const handleOrganizePress = useCallback(() => {
    setIsOrganizeModalOpen(true);
  }, []);

  const handleOrganizeModalClose = useCallback(() => {
    setIsOrganizeModalOpen(false);
  }, []);

  const handleRetagPress = useCallback(() => {
    setIsRetagModalOpen(true);
  }, []);

  const handleRetagModalClose = useCallback(() => {
    setIsRetagModalOpen(false);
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
    if (volumeWorkId == null) {
      setIsInteractiveSearchModalOpen(true);
    } else {
      setWorkDetailsTab('search');
    }
  }, [volumeWorkId]);

  const handleVolumeTitlePress = useCallback(() => {
    setWorkDetailsTab('details');
  }, []);

  const handleWorkDetailsModalClose = useCallback(() => {
    setWorkDetailsTab(null);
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
    if (
      hasSetInitalExpand.current ||
      (volumeWorkId == null ? items.length === 0 : !volumeWork)
    ) {
      return;
    }

    hasSetInitalExpand.current = true;

    const isRecent = (date?: string) =>
      isAfter(date) || isAfter(date, { days: -30 });
    const hasRecentWork = items.some((item) => isRecent(item.releaseDateUtc));

    const expand =
      volumeWorkId == null
        ? hasRecentWork || items.every((item) => !item.releaseDateUtc)
        : hasRecentWork || isRecent(volumeWork?.releaseDateUtc);

    onExpandPress(volumeNumber, expand && !isExtras);
  }, [items, volumeNumber, volumeWorkId, volumeWork, isExtras, onExpandPress]);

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
            isDisabled={
              !monitored && !queueWorks.some((w) => w.inMonitoredEdition)
            }
            isSaving={volumeWorkId ? isTogglingVolumeMonitored : isToggling}
            size={24}
            title={monitorVolumeLabel}
            onPress={handleMonitorVolumePress}
          />

          {volumeWorkId == null ? (
            <div className={styles.volumeInfo}>
              <div className={styles.volumeNumber} title={label}>
                {label}
              </div>
            </div>
          ) : (
            <Link
              className={styles.volumeInfoLink}
              onPress={handleVolumeTitlePress}
            >
              <div className={styles.volumeNumber} title={label}>
                {label}
              </div>
              {title ? (
                <div className={styles.volumeTitle} title={title}>
                  {title}
                </div>
              ) : null}
            </Link>
          )}

          <div className={styles.volumeStats}>
            <Popover
              className={styles.chapterCountTooltip}
              canFlip={true}
              anchor={
                <VolumeProgressLabel
                  className={styles.volumeStatsLabel}
                  seriesId={seriesId}
                  volumeWorkId={volumeWorkId}
                  volumeNumber={yearNumber}
                  works={queueWorks}
                  monitored={monitored}
                  chapterCount={chapterCount}
                  workFileCount={workFileCount}
                />
              }
              title={translate('VolumeInformation')}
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

            <VolumeStatsLabels
              className={styles.volumeStatsLabel}
              series={series}
              volumeWork={volumeWork}
              sizeOnDisk={sizeOnDisk}
            />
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

              {hasScope ? (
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
              ) : null}

              <MenuItem
                isDisabled={!hasFiles}
                aria-label={previewRenameLabel}
                onPress={handleOrganizePress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.ORGANIZE} />

                {translate('PreviewRename')}
              </MenuItem>

              <MenuItem
                isDisabled={!hasFiles}
                aria-label={previewRetagLabel}
                onPress={handleRetagPress}
              >
                <Icon className={styles.actionMenuIcon} name={icons.RETAG} />

                {translate('PreviewRetag')}
              </MenuItem>

              <MenuItem
                isDisabled={!hasFiles}
                aria-label={manageWorksLabel}
                onPress={handleManageWorksPress}
              >
                <Icon
                  className={styles.actionMenuIcon}
                  name={icons.WORK_FILE}
                />

                {translate('ManageWorks')}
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

            {hasScope ? (
              <IconButton
                className={styles.actionButton}
                name={icons.INTERACTIVE}
                title={interactiveSearchLabel}
                aria-label={interactiveSearchLabel}
                size={20}
                isDisabled={!totalChapterCount}
                onPress={handleInteractiveSearchPress}
              />
            ) : null}

            <IconButton
              className={styles.actionButton}
              name={icons.ORGANIZE}
              title={previewRenameLabel}
              aria-label={previewRenameLabel}
              size={20}
              isDisabled={!hasFiles}
              onPress={handleOrganizePress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.RETAG}
              title={previewRetagLabel}
              aria-label={previewRetagLabel}
              size={20}
              isDisabled={!hasFiles}
              onPress={handleRetagPress}
            />

            <IconButton
              className={styles.actionButton}
              name={icons.WORK_FILE}
              title={manageWorksLabel}
              aria-label={manageWorksLabel}
              size={20}
              isDisabled={!hasFiles}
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
              <Scroller
                scrollDirection={scrollDirections.HORIZONTAL}
                autoFocus={false}
              >
                <div
                  className={styles.table}
                  role="table"
                  style={{ gridTemplateColumns }}
                >
                  <WorkTableHeader
                    columns={columns}
                    sortKey={sortKey}
                    sortDirection={sortDirection}
                    onSortPress={handleSortPress}
                    onTableOptionChange={handleTableOptionChange}
                  />

                  {isVirtual && endGroup > startGroup ? (
                    <WorkTableSizer
                      seriesId={seriesId}
                      columns={columns}
                      works={items}
                      childWorksByParentId={childWorksByParentId}
                      expandedWorkIds={expandedWorkIds}
                      lastToggledChildWorks={lastToggledChildWorks}
                      onExpandPress={handleWorkExpandPress}
                      onMonitorWorkPress={handleMonitorWorkPress}
                    />
                  ) : null}

                  {isVirtual ? (
                    <div
                      ref={topSpacerRef}
                      style={{ height: topSpacerHeight }}
                    />
                  ) : null}

                  {items.slice(startGroup, endGroup).map((item) => {
                    return (
                      <WorkRowGroup
                        key={item.id}
                        columns={columns}
                        {...item}
                        childWorks={
                          childWorksByParentId.get(item.id) ??
                          DEFAULT_CHILD_WORKS
                        }
                        isExpanded={expandedWorkIds.has(item.id)}
                        isSaving={
                          isToggling && togglingWorkIds.includes(item.id)
                        }
                        lastToggledChildWorks={lastToggledChildWorks}
                        onExpandPress={handleWorkExpandPress}
                        onMonitorWorkPress={handleMonitorWorkPress}
                      />
                    );
                  })}

                  {bottomSpacerHeight ? (
                    <div style={{ height: bottomSpacerHeight }} />
                  ) : null}
                </div>
              </Scroller>
            ) : (
              <div className={styles.noChapters}>
                {translate('NoWorksInThisVolume', { kind })}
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
        volumeWorkId={volumeWorkId}
        volumeNumber={yearNumber}
        onModalClose={handleOrganizeModalClose}
      />

      <RetagPreviewModal
        isOpen={isRetagModalOpen}
        seriesId={seriesId}
        volumeWorkId={volumeWorkId}
        volumeNumber={yearNumber}
        onModalClose={handleRetagModalClose}
      />

      <InteractiveImportModal
        isOpen={isManageWorksOpen}
        seriesId={seriesId}
        volumeWorkId={volumeWorkId}
        volumeNumber={yearNumber}
        title={label}
        folder={path}
        optionsStore={manageWorksOptionsStore}
        showSeries={false}
        allowSeriesChange={false}
        showDelete={true}
        showImportMode={false}
        modalTitle={translate('ManageWorks')}
        onModalClose={handleManageWorksModalClose}
      />

      <SeriesHistoryModal
        isOpen={isHistoryModalOpen}
        seriesId={seriesId}
        volumeWorkId={volumeWorkId}
        volumeNumber={yearNumber}
        onModalClose={handleHistoryModalClose}
      />

      {volumeWorkId == null || workDetailsTab == null ? null : (
        <WorkDetailsModal
          isOpen={true}
          workId={volumeWorkId}
          workEntity="works"
          seriesId={seriesId}
          chapterTitle={title || label}
          selectedTab={workDetailsTab}
          startInteractiveSearch={workDetailsTab === 'search'}
          onModalClose={handleWorkDetailsModalClose}
        />
      )}

      {yearNumber == null ? null : (
        <VolumeInteractiveSearchModal
          isOpen={isInteractiveSearchModalOpen}
          chapterCount={totalChapterCount}
          seriesId={seriesId}
          volumeWorkId={volumeWorkId}
          volumeNumber={yearNumber}
          workKind={workKind}
          onModalClose={handleInteractiveSearchModalClose}
        />
      )}
    </div>
  );
}

export default SeriesDetailsVolume;
