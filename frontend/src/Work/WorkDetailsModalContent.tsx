import { useQueryClient } from '@tanstack/react-query';
import React, { useCallback, useMemo, useRef, useState } from 'react';
import { Tab, TabList, TabPanel, Tabs } from 'react-tabs';
import { WorkQueueDetailsProvider } from 'Activity/Queue/Details/QueueDetailsProvider';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalHeader from 'Components/Modal/ModalHeader';
import SpinnerIcon from 'Components/SpinnerIcon';
import { icons, kinds, sizes } from 'Helpers/Props';
import InteractiveSearchFilters from 'InteractiveSearch/InteractiveSearchFilters';
import {
  hasFetchedReleases,
  useClearReleasesOnUnmount,
} from 'InteractiveSearch/useReleases';
import Series from 'Series/Series';
import { useSingleSeries, useToggleVolumeMonitored } from 'Series/useSeries';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import useWork, {
  getQueryKey,
  useToggleWorksMonitored,
  WorkEntity,
} from 'Work/useWork';
import Work from 'Work/Work';
import WorkDetailsTab from 'Work/WorkDetailsTab';
import WorkEditionLabel from 'Work/WorkEditionLabel';
import WorkEditionSourceLabel from 'Work/WorkEditionSourceLabel';
import workEntities from 'Work/workEntities';
import WorkStatusLabel from 'Work/WorkStatusLabel';
import formatWorkNumber from './formatWorkNumber';
import { hasWorkNumber } from './getChapterLabel';
import ChapterHistory from './History/ChapterHistory';
import VolumeHistory from './History/VolumeHistory';
import ChapterSearch from './Search/ChapterSearch';
import WorkSummary from './Summary/WorkSummary';
import { useVolumeChapters } from './useWorks';
import VolumeChapterNumber from './VolumeChapterNumber';
import { getWorkTerm } from './workTerms';
import styles from './WorkDetailsModalContent.module.css';

const TABS: WorkDetailsTab[] = ['details', 'history', 'search'];

export interface WorkDetailsModalContentProps {
  workId: number;
  workEntity: WorkEntity;
  seriesId: number;
  chapterTitle?: string;
  selectedTab?: WorkDetailsTab;
  startInteractiveSearch?: boolean;
  onTabChange(isSearch: boolean): void;
  onModalClose(): void;
}

function WorkDetailsModalContent({
  workId,
  workEntity = workEntities.WORKS,
  seriesId,
  chapterTitle,
  startInteractiveSearch = false,
  selectedTab = 'details',
  onTabChange,
  onModalClose,
}: WorkDetailsModalContentProps) {
  const [currentlySelectedTab, setCurrentlySelectedTab] = useState(selectedTab);
  const modalBodyRef = useRef<HTMLDivElement>(null);
  const [filter, setFilter] = useState('');

  const queryClient = useQueryClient();

  const series = useSingleSeries(seriesId) as Series;
  const { title: seriesTitle, titleSlug, ordering, chapterTerm } = series;

  const work = useWork(workId, workEntity) as Work;

  const {
    kind,
    workFileIds,
    volumeNumber,
    number,
    numberLabel,
    absoluteNumber,
    releaseDate,
    monitored,
    inMonitoredEdition: seriesMonitored,
  } = work;

  const { toggleWorksMonitored, isToggling: isTogglingWork } =
    useToggleWorksMonitored(getQueryKey(workEntity)!);

  const searchPayload = useMemo(
    () =>
      kind === 'volume'
        ? { seriesId, volumeWorkId: workId }
        : { seriesId, workId },
    [kind, seriesId, workId]
  );

  const [isInteractiveSearchOpen, setIsInteractiveSearchOpen] = useState(
    () =>
      startInteractiveSearch || hasFetchedReleases(queryClient, searchPayload)
  );

  useClearReleasesOnUnmount(searchPayload);

  const handleTabSelect = useCallback(
    (selectedIndex: number) => {
      const tab = TABS[selectedIndex];
      onTabChange(tab === 'search');
      setCurrentlySelectedTab(tab);
    },
    [onTabChange]
  );

  const { toggleVolumeMonitored, isTogglingVolumeMonitored } =
    useToggleVolumeMonitored(seriesId);
  const isToggling = isTogglingWork || isTogglingVolumeMonitored;

  const handleMonitorWorkPress = useCallback(() => {
    if (kind === 'volume') {
      toggleVolumeMonitored(
        { workId, monitored: !monitored },
        {
          onSuccess: () => {
            queryClient.invalidateQueries({
              queryKey: getQueryKey(workEntity)!,
            });
          },
        }
      );

      return;
    }

    toggleWorksMonitored({
      seriesId,
      workIds: [workId],
      monitored: !monitored,
    });
  }, [
    seriesId,
    kind,
    workId,
    monitored,
    workEntity,
    queryClient,
    toggleVolumeMonitored,
    toggleWorksMonitored,
  ]);

  const canToggleMonitored = seriesMonitored || monitored;

  let monitorTitle = translate('ToggleMonitoredEditionUnmonitored');

  if (canToggleMonitored) {
    monitorTitle = monitored
      ? translate('ToggleMonitoredToUnmonitored')
      : translate('ToggleUnmonitoredToMonitored');
  }

  const queueWorkIds = useMemo(() => [workId], [workId]);

  const volumeChapters = useVolumeChapters(
    kind === 'volume' ? seriesId : undefined,
    workId
  );
  const chapterCount = volumeChapters.length;

  const handleInteractiveSearchPress = useCallback(() => {
    setIsInteractiveSearchOpen(true);
  }, []);

  const seriesLink = getSeriesPath({ id: seriesId, titleSlug });

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader className={styles.header}>
        <div className={styles.scope}>
          <Link
            className={styles.scopeSeries}
            to={seriesLink}
            onPress={onModalClose}
          >
            {seriesTitle}
          </Link>

          {hasWorkNumber(work) ||
          volumeNumber != null ||
          (ordering === 'chronological' &&
            releaseDate &&
            (kind === 'chapter' || kind === 'magazine')) ? (
            <>
              <span className={styles.scopeSeparator}>/</span>

              <span className={styles.scopeWork}>
                <VolumeChapterNumber
                  kind={kind}
                  volumeNumber={volumeNumber}
                  number={number}
                  numberLabel={numberLabel}
                  absoluteNumber={absoluteNumber}
                  releaseDate={releaseDate}
                  ordering={ordering}
                  chapterTerm={chapterTerm}
                />
              </span>
            </>
          ) : null}
        </div>

        <div className={styles.chapterTitle}>{chapterTitle}</div>

        <div className={styles.labels}>
          <Link
            className={styles.monitoredToggle}
            title={monitorTitle}
            aria-label={monitorTitle}
            isDisabled={!canToggleMonitored || isToggling}
            onPress={handleMonitorWorkPress}
          >
            <Label
              kind={monitored ? kinds.DEFAULT : kinds.DISABLED}
              size={sizes.MEDIUM}
              dot={false}
              interactive={canToggleMonitored && !isToggling}
            >
              <SpinnerIcon
                name={icons.MONITORED}
                filled={monitored}
                size={12}
                isSpinning={isToggling}
              />
              {monitored ? translate('Monitored') : translate('Unmonitored')}
            </Label>
          </Link>

          <WorkEditionLabel work={work} series={series} />
          <WorkEditionSourceLabel work={work} series={series} />

          <WorkQueueDetailsProvider workIds={queueWorkIds}>
            <WorkStatusLabel work={work} seriesMonitored={seriesMonitored} />
          </WorkQueueDetailsProvider>

          {chapterCount ? (
            <Label kind={kinds.DEFAULT} size={sizes.MEDIUM}>
              {translate('ChaptersInVolume', {
                chapterCount,
                kind: getWorkTerm('chapter', chapterTerm).pluralLowercase(),
                volume: formatWorkNumber(work, true, chapterTerm),
              })}
            </Label>
          ) : null}
        </div>
      </ModalHeader>

      <ModalBody ref={modalBodyRef}>
        <Tabs
          className={styles.tabs}
          selectedIndex={TABS.indexOf(currentlySelectedTab)}
          onSelect={handleTabSelect}
        >
          <div className={styles.tabBar}>
            <TabList className={styles.tabList}>
              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('Details')}
              </Tab>

              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('History')}
              </Tab>

              <Tab
                className={styles.tab}
                selectedClassName={styles.selectedTab}
              >
                {translate('Search')}
              </Tab>
            </TabList>

            {currentlySelectedTab === 'search' && isInteractiveSearchOpen ? (
              <InteractiveSearchFilters
                className={styles.tabFilters}
                searchPayload={searchPayload}
                filter={filter}
                onFilterChange={setFilter}
              />
            ) : null}
          </div>

          <TabPanel>
            <div className={styles.tabContent}>
              <WorkSummary
                workId={workId}
                workEntity={workEntity}
                workFileIds={workFileIds}
                seriesId={seriesId}
              />
            </div>
          </TabPanel>

          <TabPanel>
            <div className={styles.tabContent}>
              {kind === 'volume' ? (
                <VolumeHistory seriesId={seriesId} volumeWorkId={workId} />
              ) : (
                <ChapterHistory workId={workId} />
              )}
            </div>
          </TabPanel>

          <TabPanel>
            <div
              className={
                isInteractiveSearchOpen ? styles.tabContent : undefined
              }
            >
              <ChapterSearch
                workId={workId}
                searchPayload={searchPayload}
                isInteractiveSearchOpen={isInteractiveSearchOpen}
                filter={filter}
                scrollerRef={modalBodyRef}
                onInteractiveSearchPress={handleInteractiveSearchPress}
                onModalClose={onModalClose}
              />
            </div>
          </TabPanel>
        </Tabs>
      </ModalBody>
    </ModalContent>
  );
}

export default WorkDetailsModalContent;
