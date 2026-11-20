import classNames from 'classnames';
import moment from 'moment-timezone';
import React, {
  useCallback,
  useEffect,
  useLayoutEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import CommandNames from 'Commands/CommandNames';
import { useCommands, useExecuteCommand } from 'Commands/useCommands';
import Alert from 'Components/Alert';
import HeartRating from 'Components/HeartRating';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import Markdown from 'Components/Markdown/Markdown';
import MetadataAttribution from 'Components/MetadataAttribution';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { OverflowDivider } from 'Components/Page/Toolbar/Overflow';
import PageToolbar from 'Components/Page/Toolbar/PageToolbar';
import PageToolbarSeparator from 'Components/Page/Toolbar/PageToolbarSeparator';
import PageToolbarSpacer from 'Components/Page/Toolbar/PageToolbarSpacer';
import ToolbarItem from 'Components/Page/Toolbar/ToolbarItem';
import Popover from 'Components/Tooltip/Popover';
import Tooltip from 'Components/Tooltip/Tooltip';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import InteractiveImportModal from 'InteractiveImport/InteractiveImportModal';
import { manageWorksOptionsStore } from 'InteractiveImport/interactiveImportOptionsStore';
import useCountryName from 'Internationalization/useCountryName';
import OrganizePreviewModal from 'Organize/OrganizePreviewModal';
import RetagPreviewModal from 'Retag/RetagPreviewModal';
import DeleteSeriesModal from 'Series/Delete/DeleteSeriesModal';
import EditSeriesModal from 'Series/Edit/EditSeriesModal';
import SeriesHistoryModal from 'Series/History/SeriesHistoryModal';
import MonitoringOptionsModal from 'Series/MonitoringOptions/MonitoringOptionsModal';
import { Image, SeriesStatus, Statistics } from 'Series/Series';
import SeriesGenres from 'Series/SeriesGenres';
import SeriesPoster from 'Series/SeriesPoster';
import { getSeriesStatusDetails } from 'Series/SeriesStatus';
import {
  useSeriesIndex,
  useSingleSeries,
  useToggleSeriesMonitored,
} from 'Series/useSeries';
import QualityProfileName from 'Settings/Profiles/Quality/QualityProfileName';
import { findCommand, isCommandExecuting } from 'Utilities/Command';
import formatBytes from 'Utilities/Number/formatBytes';
import {
  registerPagePopulator,
  unregisterPagePopulator,
} from 'Utilities/pagePopulator';
import filterAlternateTitles from 'Utilities/Series/filterAlternateTitles';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import isSeriesEnded from 'Utilities/Series/isSeriesEnded';
import translate from 'Utilities/String/translate';
import toggleSelected from 'Utilities/Table/toggleSelected';
import useWorks from 'Work/useWorks';
import useWorkFiles from 'WorkFile/useWorkFiles';
import getDetailsBoxes from './getDetailsBoxes';
import getHiddenMonitoredWorks from './getHiddenMonitoredWorks';
import SeriesAlternateTitles from './SeriesAlternateTitles';
import SeriesDetailsCreditLabels from './SeriesDetailsCreditLabels';
import SeriesDetailsHiddenWorks from './SeriesDetailsHiddenWorks';
import SeriesDetailsLinks from './SeriesDetailsLinks';
import SeriesDetailsPath from './SeriesDetailsPath';
import SeriesDetailsProvider from './SeriesDetailsProvider';
import SeriesDetailsVolume from './SeriesDetailsVolume';
import SeriesProgressLabel from './SeriesProgressLabel';
import SeriesTags from './SeriesTags';
import styles from './SeriesDetails.module.css';

function getFanartUrl(images: Image[]) {
  return (
    images.find((image) => image.coverType === 'banner') ??
    images.find((image) => image.coverType === 'fanart')
  )?.url;
}

function getDateYear(date: string) {
  return moment.utc(date).format('YYYY');
}

function getRunningYears(
  status: SeriesStatus,
  year: number,
  lastReleased: string | undefined
) {
  if (year === 0) {
    return null;
  }

  return isSeriesEnded(status) && lastReleased
    ? `${year}-${getDateYear(lastReleased)}`
    : `${year}-`;
}

interface ExpandedState {
  allExpanded: boolean;
  allCollapsed: boolean;
  volumes: Record<number, boolean>;
}

interface SeriesDetailsProps {
  seriesId: number;
}

function SeriesDetails({ seriesId }: SeriesDetailsProps) {
  const executeCommand = useExecuteCommand();

  const series = useSingleSeries(seriesId);
  const { toggleSeriesMonitored, isTogglingSeriesMonitored } =
    useToggleSeriesMonitored(seriesId);
  const { data: allSeries } = useSeriesIndex();

  const monitored = series?.monitored ?? false;

  const {
    isFetching: isWorksFetching,
    isFetched: isWorksFetched,
    error: worksError,
    data,
    queryKey: worksQueryKey,
    refetch: refetchWorks,
  } = useWorks({ seriesId });

  const hiddenMonitoredWorks = useMemo(() => {
    return getHiddenMonitoredWorks(series?.collections ?? [], data);
  }, [series?.collections, data]);

  const { hasWorks, hasMonitoredWorks } = useMemo(() => {
    return {
      hasWorks: data.length > 0,
      hasMonitoredWorks: data.some((e) => e.monitored),
    };
  }, [data]);

  const {
    isFetching: isWorkFilesFetching,
    isFetched: isWorkFilesFetched,
    error: workFilesError,
    data: workFiles,
    hasWorkFiles,
    refetch: refetchWorkFiles,
  } = useWorkFiles({ seriesId });

  const volumes = useMemo(() => {
    return series ? getDetailsBoxes(series, data, workFiles) : [];
  }, [series, data, workFiles]);

  const { data: commands } = useCommands();

  const { isRefreshing, isRenaming, isSearching } = useMemo(() => {
    const seriesRefreshingCommand = findCommand(commands, {
      name: CommandNames.RefreshSeries,
    });

    const isSeriesRefreshingCommandExecuting = isCommandExecuting(
      seriesRefreshingCommand
    );

    const allSeriesRefreshing =
      isSeriesRefreshingCommandExecuting &&
      seriesRefreshingCommand &&
      (!('seriesIds' in seriesRefreshingCommand.body) ||
        seriesRefreshingCommand.body.seriesIds.length === 0);

    const isSeriesRefreshing =
      isSeriesRefreshingCommandExecuting &&
      seriesRefreshingCommand &&
      'seriesIds' in seriesRefreshingCommand.body &&
      seriesRefreshingCommand.body.seriesIds.includes(seriesId);

    const isSearchingExecuting = isCommandExecuting(
      findCommand(commands, {
        name: CommandNames.SeriesSearch,
        seriesId,
      })
    );

    const isRenamingFiles = isCommandExecuting(
      findCommand(commands, {
        name: CommandNames.RenameFiles,
        seriesId,
      })
    );

    const isRenamingSeriesCommand = findCommand(commands, {
      name: CommandNames.RenameSeries,
    });

    const isRenamingSeries =
      isCommandExecuting(isRenamingSeriesCommand) &&
      isRenamingSeriesCommand &&
      'seriesIds' in isRenamingSeriesCommand.body &&
      isRenamingSeriesCommand.body.seriesIds.includes(seriesId);

    return {
      isRefreshing: isSeriesRefreshing || allSeriesRefreshing,
      isRenaming: isRenamingFiles || isRenamingSeries,
      isSearching: isSearchingExecuting,
    };
  }, [seriesId, commands]);

  const { nextSeries, previousSeries } = useMemo(() => {
    const seriesIndex = allSeries.findIndex((series) => series.id === seriesId);

    if (seriesIndex === -1) {
      return {
        nextSeries: undefined,
        previousSeries: undefined,
      };
    }

    const nextSeries = allSeries[seriesIndex + 1] ?? allSeries[0];
    const previousSeries =
      allSeries[seriesIndex - 1] ?? allSeries[allSeries.length - 1];

    return {
      nextSeries: {
        id: nextSeries.id,
        title: nextSeries.title,
        titleSlug: nextSeries.titleSlug,
      },
      previousSeries: {
        id: previousSeries.id,
        title: previousSeries.title,
        titleSlug: previousSeries.titleSlug,
      },
    };
  }, [seriesId, allSeries]);

  const [isOrganizeModalOpen, setIsOrganizeModalOpen] = useState(false);
  const [isRetagModalOpen, setIsRetagModalOpen] = useState(false);
  const [isManageWorksOpen, setIsManageWorksOpen] = useState(false);
  const [isEditSeriesModalOpen, setIsEditSeriesModalOpen] = useState(false);
  const [isDeleteSeriesModalOpen, setIsDeleteSeriesModalOpen] = useState(false);
  const [isOverviewExpanded, setIsOverviewExpanded] = useState(false);

  const handleToggleOverview = useCallback(() => {
    setIsOverviewExpanded((value) => !value);
  }, []);
  const [isSeriesHistoryModalOpen, setIsSeriesHistoryModalOpen] =
    useState(false);
  const [isMonitorOptionsModalOpen, setIsMonitorOptionsModalOpen] =
    useState(false);
  const [expandedState, setExpandedState] = useState<ExpandedState>({
    allExpanded: false,
    allCollapsed: false,
    volumes: {},
  });
  const wasRefreshing = usePrevious(isRefreshing);
  const wasRenaming = usePrevious(isRenaming);

  const alternateTitles = useMemo(() => {
    if (!series) {
      return [];
    }

    return filterAlternateTitles(series.alternateTitles, series.title);
  }, [series]);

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

  const handleEditSeriesPress = useCallback(() => {
    setIsEditSeriesModalOpen(true);
  }, []);

  const handleEditSeriesModalClose = useCallback(() => {
    setIsEditSeriesModalOpen(false);
  }, []);

  const handleDeleteSeriesPress = useCallback(() => {
    setIsEditSeriesModalOpen(false);
    setIsDeleteSeriesModalOpen(true);
  }, []);

  const handleDeleteSeriesModalClose = useCallback(() => {
    setIsDeleteSeriesModalOpen(false);
  }, []);

  const handleSeriesHistoryPress = useCallback(() => {
    setIsSeriesHistoryModalOpen(true);
  }, []);

  const handleSeriesHistoryModalClose = useCallback(() => {
    setIsSeriesHistoryModalOpen(false);
  }, []);

  const handleMonitorOptionsPress = useCallback(() => {
    setIsMonitorOptionsModalOpen(true);
  }, []);

  const handleMonitorOptionsClose = useCallback(() => {
    setIsMonitorOptionsModalOpen(false);
  }, []);

  const handleExpandAllPress = useCallback(() => {
    const expandAll = !expandedState.allExpanded;

    const newVolumes = Object.keys(expandedState.volumes).reduce<
      Record<number | string, boolean>
    >((acc, item) => {
      acc[item] = expandAll;
      return acc;
    }, {});

    setExpandedState({
      allExpanded: expandAll,
      allCollapsed: !expandAll,
      volumes: newVolumes,
    });
  }, [expandedState]);

  const handleExpandPress = useCallback(
    (volumeNumber: number, isExpanded: boolean) => {
      setExpandedState((state) => {
        const { allExpanded, allCollapsed } = state;

        const convertedState = {
          allSelected: allExpanded,
          allUnselected: allCollapsed,
          selectedState: state.volumes,
          lastToggled: null,
        };

        const newState = toggleSelected(
          convertedState,
          [],
          volumeNumber,
          isExpanded,
          false
        );

        return {
          allExpanded: newState.allSelected,
          allCollapsed: newState.allUnselected,
          volumes: newState.selectedState,
        };
      });
    },
    []
  );

  const handleMonitorToggle = useCallback(() => {
    toggleSeriesMonitored({
      monitored: !monitored,
    });
  }, [toggleSeriesMonitored, monitored]);

  const handleRefreshPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RefreshSeries,
      seriesId,
    });
  }, [seriesId, executeCommand]);

  const handleSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.SeriesSearch,
      seriesId,
    });
  }, [seriesId, executeCommand]);

  const populate = useCallback(() => {
    refetchWorks();
    refetchWorkFiles();
  }, [refetchWorks, refetchWorkFiles]);

  const originalCountryName = useCountryName(series?.originalCountry);

  useEffect(() => {
    populate();
  }, [populate]);

  useEffect(() => {
    registerPagePopulator(populate, ['seriesUpdated']);

    return () => {
      unregisterPagePopulator(populate);
    };
  }, [populate]);

  useEffect(() => {
    if ((!isRefreshing && wasRefreshing) || (!isRenaming && wasRenaming)) {
      populate();
    }
  }, [isRefreshing, wasRefreshing, isRenaming, wasRenaming, populate]);

  const overviewRef = useRef<HTMLDivElement>(null);
  const scrollerRef = useRef<HTMLDivElement>(null);
  const [isOverviewClamped, setIsOverviewClamped] = useState(false);

  useLayoutEffect(() => {
    const element = overviewRef.current;

    if (!element) {
      return;
    }

    const compute = () =>
      setIsOverviewClamped(
        !isOverviewExpanded && element.scrollHeight > element.clientHeight
      );

    compute();

    const observer = new ResizeObserver(compute);
    observer.observe(element);

    return () => observer.disconnect();
  }, [series?.overview, isOverviewExpanded]);

  let expandIcon = icons.EXPAND_INDETERMINATE;

  if (expandedState.allExpanded) {
    expandIcon = icons.COLLAPSE;
  } else if (expandedState.allCollapsed) {
    expandIcon = icons.EXPAND;
  }

  if (!series) {
    return null;
  }

  const {
    title,
    ratings,
    path,
    pendingPath,
    statistics = {} as Statistics,
    qualityProfileId,
    language,
    status,
    originalLanguage,
    overview,
    images,
    externalLinks = [],
    genres,
    tags,
    year,
    lastReleased,
    chapterTerm,
  } = series;

  const {
    chapterCount = 0,
    workFileCount = 0,
    fileCount = 0,
    sizeOnDisk = 0,
  } = statistics;

  const statusDetails = getSeriesStatusDetails(status);
  const runningYears = getRunningYears(status, year, lastReleased);

  let workFilesCountMessage = translate('SeriesDetailsNoEpisodeFiles');

  if (fileCount === 1) {
    workFilesCountMessage = translate('SeriesDetailsOneEpisodeFile');
  } else if (fileCount > 1) {
    workFilesCountMessage = translate('SeriesDetailsCountEpisodeFiles', {
      workFileCount: fileCount,
    });
  }

  const fanartUrl = getFanartUrl(images);
  const isFetching = isWorksFetching || isWorkFilesFetching;
  const isPopulated = isWorksFetched && isWorkFilesFetched;

  return (
    <SeriesDetailsProvider seriesId={seriesId}>
      <PageContent title={title}>
        <PageToolbar>
          <ToolbarItem
            id="refresh"
            priority={1}
            groupId="left-a"
            label={translate('RefreshAndScan')}
            iconName={icons.REFRESH}
            spinningName={icons.REFRESH}
            title={translate('RefreshAndScanTooltip')}
            isSpinning={isRefreshing}
            onPress={handleRefreshPress}
          />

          <ToolbarItem
            id="search-monitored"
            priority={1}
            groupId="left-a"
            label={translate('SearchMonitored')}
            iconName={icons.SEARCH}
            isDisabled={!monitored || !hasMonitoredWorks || !hasWorks}
            isSpinning={isSearching}
            title={
              hasMonitoredWorks ? undefined : translate('NoMonitoredEpisodes')
            }
            onPress={handleSearchPress}
          />

          <OverflowDivider groupId="left-a">
            <PageToolbarSeparator />
          </OverflowDivider>

          <ToolbarItem
            id="preview-rename"
            priority={1}
            groupId="left-b"
            label={translate('PreviewRename')}
            iconName={icons.ORGANIZE}
            isDisabled={!hasWorkFiles}
            onPress={handleOrganizePress}
          />

          <ToolbarItem
            id="preview-retag"
            priority={1}
            groupId="left-b"
            label={translate('PreviewRetag')}
            iconName={icons.RETAG}
            isDisabled={!hasWorkFiles}
            onPress={handleRetagPress}
          />

          <ToolbarItem
            id="manage-works"
            priority={1}
            groupId="left-b"
            label={translate('ManageEpisodes')}
            iconName={icons.WORK_FILE}
            onPress={handleManageWorksPress}
          />

          <ToolbarItem
            id="history"
            priority={1}
            groupId="left-b"
            label={translate('History')}
            iconName={icons.HISTORY}
            isDisabled={!hasWorks}
            onPress={handleSeriesHistoryPress}
          />

          <OverflowDivider groupId="left-b">
            <PageToolbarSeparator />
          </OverflowDivider>

          <ToolbarItem
            id="work-monitoring"
            priority={1}
            groupId="left-c"
            label={translate('EpisodeMonitoring')}
            iconName={icons.MONITORED}
            onPress={handleMonitorOptionsPress}
          />

          <ToolbarItem
            id="edit"
            priority={1}
            groupId="left-c"
            label={translate('Edit')}
            iconName={icons.EDIT}
            onPress={handleEditSeriesPress}
          />

          <ToolbarItem
            id="delete"
            priority={1}
            groupId="left-c"
            label={translate('Delete')}
            iconName={icons.DELETE}
            onPress={handleDeleteSeriesPress}
          />

          <PageToolbarSpacer />

          <ToolbarItem
            id="expand-all"
            priority={2}
            groupId="right"
            label={
              expandedState.allExpanded
                ? translate('CollapseAll')
                : translate('ExpandAll')
            }
            iconName={expandIcon}
            onPress={handleExpandAllPress}
          />
        </PageToolbar>

        <PageContentBody
          ref={scrollerRef}
          innerClassName={styles.innerContentBody}
        >
          <div className={styles.header}>
            <div
              className={styles.backdrop}
              style={
                fanartUrl ? { backgroundImage: `url(${fanartUrl})` } : undefined
              }
            >
              <div className={styles.backdropOverlay} />
            </div>

            <div className={styles.headerContent}>
              <SeriesPoster
                className={styles.poster}
                images={images}
                size={500}
                lazy={false}
                title={title}
              />

              <div className={styles.info}>
                <div className={styles.titleRow}>
                  <div className={styles.titleContainer}>
                    <div className={styles.title}>{title}</div>

                    {alternateTitles.length ? (
                      <div className={styles.alternateTitlesIconContainer}>
                        <Popover
                          anchor={
                            <Icon name={icons.ALTERNATE_TITLES} size={18} />
                          }
                          title={translate('AlternateTitles')}
                          body={
                            <SeriesAlternateTitles
                              alternateTitles={alternateTitles}
                            />
                          }
                          position={tooltipPositions.BOTTOM}
                        />
                      </div>
                    ) : null}
                  </div>

                  <div className={styles.seriesNavigationButtons}>
                    {previousSeries ? (
                      <IconButton
                        className={styles.seriesNavigationButton}
                        name={icons.ARROW_LEFT}
                        size={24}
                        title={translate('SeriesDetailsGoTo', {
                          title: previousSeries.title,
                        })}
                        aria-label={translate('SeriesDetailsGoTo', {
                          title: previousSeries.title,
                        })}
                        to={getSeriesPath(previousSeries)}
                      />
                    ) : null}

                    {nextSeries ? (
                      <IconButton
                        className={styles.seriesNavigationButton}
                        name={icons.ARROW_RIGHT}
                        size={24}
                        title={translate('SeriesDetailsGoTo', {
                          title: nextSeries.title,
                        })}
                        aria-label={translate('SeriesDetailsGoTo', {
                          title: nextSeries.title,
                        })}
                        to={getSeriesPath(nextSeries)}
                      />
                    ) : null}
                  </div>
                </div>

                <div className={styles.details}>
                  {ratings.value ? (
                    <HeartRating rating={ratings.value} votes={ratings.votes} />
                  ) : null}

                  {genres.length ? (
                    <SeriesGenres className={styles.genres} genres={genres} />
                  ) : null}

                  {runningYears ? <span>{runningYears}</span> : null}
                </div>

                <div className={styles.detailsChips}>
                  <div className={styles.chipsRow}>
                    <Link
                      className={styles.monitoredToggle}
                      isDisabled={isTogglingSeriesMonitored}
                      aria-pressed={monitored}
                      onPress={handleMonitorToggle}
                    >
                      <Label
                        className={styles.detailsLabel}
                        size={sizes.LARGE}
                        icon={icons.MONITORED}
                        iconFilled={monitored}
                        interactive={true}
                      >
                        <span className={styles.monitoredText}>
                          {monitored
                            ? translate('Monitored')
                            : translate('Unmonitored')}
                        </span>
                      </Label>
                    </Link>

                    {hiddenMonitoredWorks.count ? (
                      <Tooltip
                        anchor={
                          <Label
                            className={styles.detailsLabel}
                            kind={kinds.WARNING}
                            size={sizes.LARGE}
                            icon={icons.WARNING}
                            interactive={true}
                          >
                            {translate('HiddenMonitoredWorks', {
                              count: hiddenMonitoredWorks.count,
                            })}
                          </Label>
                        }
                        contentRole="dialog"
                        tooltip={
                          <SeriesDetailsHiddenWorks
                            seriesId={seriesId}
                            entries={hiddenMonitoredWorks.entries}
                            chapterTerm={chapterTerm}
                            worksQueryKey={worksQueryKey}
                          />
                        }
                        kind={kinds.DEFAULT}
                        position={tooltipPositions.BOTTOM}
                      />
                    ) : null}

                    <Tooltip
                      anchor={
                        <Label
                          className={styles.detailsLabel}
                          size={sizes.LARGE}
                          icon={icons.EXTERNAL_LINK}
                          interactive={true}
                        >
                          <span className={styles.links}>
                            {translate('Links')}
                          </span>
                        </Label>
                      }
                      contentRole="dialog"
                      tooltip={
                        <SeriesDetailsLinks externalLinks={externalLinks} />
                      }
                      kind={kinds.DEFAULT}
                      position={tooltipPositions.BOTTOM}
                    />

                    {tags.length ? (
                      <Tooltip
                        anchor={
                          <Label
                            className={styles.detailsLabel}
                            size={sizes.LARGE}
                            icon={icons.TAGS}
                            interactive={true}
                          >
                            <span className={styles.tags}>
                              {translate('Tags')}
                            </span>
                          </Label>
                        }
                        tooltip={<SeriesTags seriesId={seriesId} />}
                        kind={kinds.DEFAULT}
                        position={tooltipPositions.BOTTOM}
                      />
                    ) : null}
                  </div>

                  <div className={styles.chipsRow}>
                    <SeriesProgressLabel
                      className={styles.seriesProgressLabel}
                      seriesId={seriesId}
                      monitored={monitored}
                      chapterCount={chapterCount}
                      workFileCount={workFileCount}
                    />

                    <Tooltip
                      accessibleLabel={translate('SizeOnDisk')}
                      anchor={
                        <Label
                          className={styles.detailsLabel}
                          size={sizes.LARGE}
                          icon={icons.DRIVE}
                        >
                          <span className={styles.sizeOnDisk}>
                            {formatBytes(sizeOnDisk)}
                          </span>
                        </Label>
                      }
                      tooltip={<span>{workFilesCountMessage}</span>}
                      kind={kinds.DEFAULT}
                      position={tooltipPositions.BOTTOM}
                    />

                    <Label
                      className={styles.detailsLabel}
                      title={translate('QualityProfile')}
                      size={sizes.LARGE}
                      icon={icons.PROFILE}
                    >
                      <span className={styles.qualityProfileName}>
                        <QualityProfileName
                          qualityProfileId={qualityProfileId}
                        />
                      </span>
                    </Label>

                    <Label
                      className={styles.detailsLabel}
                      title={translate('Language')}
                      size={sizes.LARGE}
                      icon={icons.LANGUAGE}
                    >
                      <span className={styles.languageName}>
                        {language.name}
                      </span>
                    </Label>

                    <Label
                      className={styles.detailsLabel}
                      title={statusDetails.message}
                      size={sizes.LARGE}
                      kind={status === 'deleted' ? kinds.INVERSE : undefined}
                      icon={statusDetails.icon}
                    >
                      <span className={styles.statusName}>
                        {statusDetails.title}
                      </span>
                    </Label>

                    {originalLanguage?.name ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('OriginalLanguage')}
                        size={sizes.LARGE}
                        icon={icons.LANGUAGE}
                      >
                        <span className={styles.originalLanguageName}>
                          {originalLanguage.name}
                        </span>
                      </Label>
                    ) : null}

                    {originalCountryName ? (
                      <Label
                        className={styles.detailsLabel}
                        title={translate('OriginalCountry')}
                        size={sizes.LARGE}
                        icon={icons.GLOBE}
                      >
                        <span className={styles.originalCountry}>
                          {originalCountryName}
                        </span>
                      </Label>
                    ) : null}

                    <SeriesDetailsCreditLabels
                      className={styles.detailsLabel}
                      textClassName={styles.publisher}
                      series={series}
                    />
                  </div>
                </div>

                <div className={styles.heroFooter}>
                  <SeriesDetailsPath path={path} pendingPath={pendingPath} />

                  <MetadataAttribution />
                </div>
              </div>
            </div>
          </div>

          <div className={styles.contentContainer}>
            {overview ? (
              <section className={styles.overviewSection}>
                <div className={styles.overviewFrame} aria-hidden="true">
                  <span className={styles.overviewLabel}>
                    {translate('Overview')}
                  </span>
                </div>

                <div
                  ref={overviewRef}
                  className={classNames(
                    styles.overview,
                    !isOverviewExpanded && styles.overviewClamped
                  )}
                >
                  <Markdown data={overview} />
                </div>

                {isOverviewClamped || isOverviewExpanded ? (
                  <Link
                    className={styles.overviewToggle}
                    onPress={handleToggleOverview}
                  >
                    {isOverviewExpanded ? translate('Less') : translate('More')}
                  </Link>
                ) : null}
              </section>
            ) : null}

            {!isPopulated && !worksError && !workFilesError ? (
              <LoadingIndicator />
            ) : null}

            {!isFetching && worksError ? (
              <Alert kind={kinds.DANGER}>
                {translate('EpisodesLoadError')}
              </Alert>
            ) : null}

            {!isFetching && workFilesError ? (
              <Alert kind={kinds.DANGER}>
                {translate('EpisodeFilesLoadError')}
              </Alert>
            ) : null}

            {isPopulated && !!volumes.length ? (
              <div>
                {volumes
                  .slice(0)
                  .reverse()
                  .map((volume) => {
                    return (
                      <SeriesDetailsVolume
                        key={volume.volumeNumber}
                        seriesId={seriesId}
                        {...volume}
                        isExpanded={expandedState.volumes[volume.volumeNumber]}
                        scrollerRef={scrollerRef}
                        onExpandPress={handleExpandPress}
                      />
                    );
                  })}
              </div>
            ) : null}

            {isPopulated && !volumes.length ? (
              <Alert kind={kinds.WARNING}>
                {translate('NoEpisodeInformation')}
              </Alert>
            ) : null}
          </div>

          <OrganizePreviewModal
            isOpen={isOrganizeModalOpen}
            seriesId={seriesId}
            onModalClose={handleOrganizeModalClose}
          />

          <RetagPreviewModal
            isOpen={isRetagModalOpen}
            seriesId={seriesId}
            onModalClose={handleRetagModalClose}
          />

          <InteractiveImportModal
            isOpen={isManageWorksOpen}
            seriesId={seriesId}
            title={title}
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
            isOpen={isSeriesHistoryModalOpen}
            seriesId={seriesId}
            onModalClose={handleSeriesHistoryModalClose}
          />

          <EditSeriesModal
            isOpen={isEditSeriesModalOpen}
            seriesId={seriesId}
            onModalClose={handleEditSeriesModalClose}
            onDeleteSeriesPress={handleDeleteSeriesPress}
          />

          <DeleteSeriesModal
            isOpen={isDeleteSeriesModalOpen}
            seriesId={seriesId}
            onModalClose={handleDeleteSeriesModalClose}
          />

          <MonitoringOptionsModal
            isOpen={isMonitorOptionsModalOpen}
            seriesId={seriesId}
            onModalClose={handleMonitorOptionsClose}
          />
        </PageContentBody>
      </PageContent>
    </SeriesDetailsProvider>
  );
}

export default SeriesDetails;
