import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import CheckInput from 'Components/Form/CheckInput';
import HeartRating from 'Components/HeartRating';
import Link from 'Components/Link/Link';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import VirtualTableRowCell from 'Components/Table/Cells/VirtualTableRowCell';
import VirtualTableSelectCell from 'Components/Table/Cells/VirtualTableSelectCell';
import Column from 'Components/Table/Column';
import useCountryName from 'Internationalization/useCountryName';
import DeleteSeriesModal from 'Series/Delete/DeleteSeriesModal';
import EditSeriesModal from 'Series/Edit/EditSeriesModal';
import getSeriesMonitored from 'Series/getSeriesMonitored';
import { MonitorNewItems, Statistics } from 'Series/Series';
import SeriesBanner from 'Series/SeriesBanner';
import SeriesMovePending from 'Series/SeriesMovePending';
import { useSeriesTableOptions } from 'Series/seriesOptionsStore';
import SeriesTitleLink from 'Series/SeriesTitleLink';
import { SERIES_TYPE_LABELS } from 'Series/seriesTypeLabels';
import EditionProfileName from 'Settings/Profiles/Edition/EditionProfileName';
import { SelectStateInputProps } from 'typings/props';
import formatBytes from 'Utilities/Number/formatBytes';
import getPublisher from 'Utilities/Series/getPublisher';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import titleCase from 'Utilities/String/titleCase';
import translate from 'Utilities/String/translate';
import getReleaseTypeName from 'Work/getReleaseTypeName';
import SeriesIndexProgressBar from '../ProgressBar/SeriesIndexProgressBar';
import SeriesIndexActions from '../SeriesIndexActions';
import useSeriesIndexItem from '../useSeriesIndexItem';
import hasGrowableColumns from './hasGrowableColumns';
import SeriesStatusCell from './SeriesStatusCell';
import TagsCell from './TagsCell';
import VolumesCell from './VolumesCell';
import styles from './SeriesIndexRow.module.css';

const MONITOR_NEW_ITEMS_LABELS: Record<MonitorNewItems, string> = {
  all: 'VolumesMonitoredAll',
  inEdition: 'Edition',
  none: 'VolumesMonitoredNone',
};

interface SeriesIndexRowProps {
  seriesId: number;
  sortKey: string;
  columns: Column[];
  isSelectMode: boolean;
}

function SeriesIndexRow(props: SeriesIndexRowProps) {
  const { seriesId, columns, isSelectMode } = props;

  const {
    series,
    qualityProfile,
    latestVolume,
    isRefreshingSeries,
    isSearchingSeries,
  } = useSeriesIndexItem(seriesId);

  const { showBanners, showSearchAction } = useSeriesTableOptions();

  const executeCommand = useExecuteCommand();
  const [hasBannerError, setHasBannerError] = useState(false);
  const [isEditSeriesModalOpen, setIsEditSeriesModalOpen] = useState(false);
  const [isDeleteSeriesModalOpen, setIsDeleteSeriesModalOpen] = useState(false);
  const { getIsSelected, toggleSelected } = useSelect();
  const originalCountryName = useCountryName(series?.originalCountry);

  const onRefreshPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RefreshSeries,
      seriesIds: [seriesId],
    });
  }, [seriesId, executeCommand]);

  const onSearchPress = useCallback(() => {
    executeCommand({
      name: CommandNames.SeriesSearch,
      seriesId,
    });
  }, [seriesId, executeCommand]);

  const onBannerLoadError = useCallback(() => {
    setHasBannerError(true);
  }, [setHasBannerError]);

  const onBannerLoad = useCallback(() => {
    setHasBannerError(false);
  }, [setHasBannerError]);

  const onEditSeriesPress = useCallback(() => {
    setIsEditSeriesModalOpen(true);
  }, [setIsEditSeriesModalOpen]);

  const onEditSeriesModalClose = useCallback(() => {
    setIsEditSeriesModalOpen(false);
  }, [setIsEditSeriesModalOpen]);

  const onDeleteSeriesPress = useCallback(() => {
    setIsEditSeriesModalOpen(false);
    setIsDeleteSeriesModalOpen(true);
  }, [setIsDeleteSeriesModalOpen]);

  const onDeleteSeriesModalClose = useCallback(() => {
    setIsDeleteSeriesModalOpen(false);
  }, [setIsDeleteSeriesModalOpen]);

  const checkInputCallback = useCallback(() => {
    // Mock handler to satisfy `onChange` being required for `CheckInput`.
  }, []);

  const onSelectedChange = useCallback(
    ({ id, value, shiftKey }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  const nextReleasing = series?.nextReleasing;

  if (!series) {
    return null;
  }

  const {
    title,
    monitorNewItems,
    status,
    path,
    titleSlug,
    pendingPath,
    previousReleasing,
    added,
    statistics = {} as Statistics,
    volumeFolder,
    images,
    ordering,
    editionProfileId,
    seriesType,
    originalLanguage,
    contentRating,
    year,
    language,
    genres = [],
    ratings,
    volumes = [],
    tags = [],
  } = series;

  const seriesTypeLabel = SERIES_TYPE_LABELS[seriesType];

  const {
    volumeCount = 0,
    chapterCount = 0,
    workFileCount = 0,
    fileCount = 0,
    totalChapterCount = 0,
    sizeOnDisk = 0,
    releaseGroups = [],
    releaseTypes = [],
    workFileQualities = [],
  } = statistics;

  return (
    <>
      {isSelectMode ? (
        <VirtualTableSelectCell
          id={seriesId}
          isSelected={getIsSelected(seriesId)}
          isDisabled={false}
          onSelectedChange={onSelectedChange}
        />
      ) : null}

      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'status') {
          return (
            <SeriesStatusCell
              key={name}
              className={styles[name]}
              seriesId={seriesId}
              monitored={getSeriesMonitored(series)}
              status={status}
              isSelectMode={isSelectMode}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'sortTitle') {
          return (
            <VirtualTableRowCell
              key={name}
              className={classNames(
                styles[name],
                showBanners && styles.banner,
                showBanners && !hasGrowableColumns(columns) && styles.bannerGrow
              )}
            >
              {showBanners ? (
                <Link
                  className={styles.link}
                  to={getSeriesPath({ id: seriesId, titleSlug })}
                >
                  <SeriesBanner
                    className={styles.bannerImage}
                    images={images}
                    lazy={false}
                    overflow={true}
                    title={title}
                    onError={onBannerLoadError}
                    onLoad={onBannerLoad}
                  />

                  {hasBannerError ? (
                    <div className={styles.overlayTitle}>{title}</div>
                  ) : null}
                </Link>
              ) : (
                <SeriesTitleLink
                  seriesId={seriesId}
                  titleSlug={titleSlug}
                  title={title}
                />
              )}
            </VirtualTableRowCell>
          );
        }

        if (name === 'ordering') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {titleCase(ordering)}
            </VirtualTableRowCell>
          );
        }

        if (name === 'seriesType') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {translate(seriesTypeLabel ?? 'Unknown')}
            </VirtualTableRowCell>
          );
        }

        if (name === 'publishers') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {getPublisher(series, series.language)}
            </VirtualTableRowCell>
          );
        }

        if (name === 'originalCountry') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {originalCountryName}
            </VirtualTableRowCell>
          );
        }

        if (name === 'originalLanguage') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {originalLanguage.name}
            </VirtualTableRowCell>
          );
        }

        if (name === 'qualityProfileId') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span className={styles.qualityChip}>
                {qualityProfile?.name ?? ''}
              </span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'editionProfileId') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span className={styles.qualityChip}>
                <EditionProfileName editionProfileId={editionProfileId} />
              </span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'nextReleasing') {
          if (!nextReleasing) {
            return (
              <VirtualTableRowCell key={name} className={styles[name]}>
                <span className={styles.nextReleasingEmpty}>—</span>
              </VirtualTableRowCell>
            );
          }

          return (
            // eslint-disable-next-line @typescript-eslint/ban-ts-comment
            // @ts-ignore ts(2739)
            <RelativeDateCell
              key={name}
              className={styles[name]}
              date={nextReleasing}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'previousReleasing') {
          return (
            // eslint-disable-next-line @typescript-eslint/ban-ts-comment
            // @ts-ignore ts(2739)
            <RelativeDateCell
              key={name}
              className={styles[name]}
              date={previousReleasing}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'added') {
          return (
            // eslint-disable-next-line @typescript-eslint/ban-ts-comment
            // @ts-ignore ts(2739)
            <RelativeDateCell
              key={name}
              className={styles[name]}
              date={added}
              component={VirtualTableRowCell}
            />
          );
        }

        if (name === 'volumeCount') {
          return (
            <VolumesCell
              key={name}
              className={styles[name]}
              seriesId={seriesId}
              volumeCount={volumeCount}
              volumes={volumes}
              isSelectMode={isSelectMode}
            />
          );
        }

        if (name === 'volumeFolder') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <CheckInput
                name="volumeFolder"
                value={volumeFolder}
                isDisabled={true}
                onChange={checkInputCallback}
              />
            </VirtualTableRowCell>
          );
        }

        if (name === 'workProgress') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <SeriesIndexProgressBar
                seriesId={seriesId}
                monitored={getSeriesMonitored(series)}
                status={status}
                chapterCount={chapterCount}
                workFileCount={workFileCount}
                totalChapterCount={totalChapterCount}
                width={125}
                detailedProgressBar={true}
                isStandalone={true}
              />
            </VirtualTableRowCell>
          );
        }

        if (name === 'latestVolume') {
          if (!latestVolume) {
            return <VirtualTableRowCell key={name} className={styles[name]} />;
          }

          const volumeStatistics = latestVolume.statistics || {};

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <SeriesIndexProgressBar
                seriesId={seriesId}
                volumeWorkId={latestVolume.workId}
                monitored={getSeriesMonitored(series)}
                status={status}
                chapterCount={volumeStatistics.chapterCount}
                workFileCount={volumeStatistics.workFileCount}
                totalChapterCount={volumeStatistics.totalChapterCount}
                width={125}
                detailedProgressBar={true}
                isStandalone={true}
              />
            </VirtualTableRowCell>
          );
        }

        if (name === 'chapterCount') {
          const isComplete =
            totalChapterCount > 0 && workFileCount >= totalChapterCount;
          const fillPercent =
            totalChapterCount > 0
              ? Math.min(100, (workFileCount / totalChapterCount) * 100)
              : 0;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span>
                {workFileCount} / {totalChapterCount}
              </span>
              <div className={styles.workBar}>
                <div
                  className={classNames(
                    styles.workBarFill,
                    isComplete && styles.workBarFillComplete
                  )}
                  style={{ width: `${fillPercent}%` }}
                />
              </div>
            </VirtualTableRowCell>
          );
        }

        if (name === 'year') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {year}
            </VirtualTableRowCell>
          );
        }

        if (name === 'path') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {path}

              {pendingPath ? (
                <SeriesMovePending
                  className={styles.movePendingIcon}
                  pendingPath={pendingPath}
                />
              ) : null}
            </VirtualTableRowCell>
          );
        }

        if (name === 'sizeOnDisk') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {formatBytes(sizeOnDisk)}
            </VirtualTableRowCell>
          );
        }

        if (name === 'averageSizePerWork') {
          const averageSize = fileCount > 0 ? sizeOnDisk / fileCount : 0;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {averageSize ? formatBytes(averageSize) : null}
            </VirtualTableRowCell>
          );
        }

        if (name === 'genres') {
          const joinedGenres = genres.join(', ');

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedGenres}>{joinedGenres}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'ratings') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <HeartRating rating={ratings.value} votes={ratings.votes} />
            </VirtualTableRowCell>
          );
        }

        if (name === 'contentRating') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {contentRating}
            </VirtualTableRowCell>
          );
        }

        if (name === 'releaseGroups') {
          const joinedReleaseGroups = releaseGroups.join(', ');
          const truncatedReleaseGroups =
            releaseGroups.length > 3
              ? `${releaseGroups.slice(0, 3).join(', ')}...`
              : joinedReleaseGroups;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedReleaseGroups}>{truncatedReleaseGroups}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'releaseTypes') {
          const joinedReleaseTypes = releaseTypes
            .map(getReleaseTypeName)
            .join(', ');
          const truncatedReleaseTypes =
            releaseTypes.length > 3
              ? `${releaseTypes
                  .slice(0, 3)
                  .map(getReleaseTypeName)
                  .join(', ')}...`
              : joinedReleaseTypes;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedReleaseTypes}>{truncatedReleaseTypes}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'workFileQualities') {
          const joinedQualities = workFileQualities
            .map((q) => q.name)
            .join(', ');
          const truncatedQualities =
            workFileQualities.length > 3
              ? `${workFileQualities
                  .slice(0, 3)
                  .map((q) => q.name)
                  .join(', ')}...`
              : joinedQualities;

          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <span title={joinedQualities}>{truncatedQualities}</span>
            </VirtualTableRowCell>
          );
        }

        if (name === 'tags') {
          return <TagsCell key={name} className={styles[name]} tags={tags} />;
        }

        if (name === 'monitorNewItems') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {translate(MONITOR_NEW_ITEMS_LABELS[monitorNewItems])}
            </VirtualTableRowCell>
          );
        }

        if (name === 'language') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              {language.name}
            </VirtualTableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <VirtualTableRowCell key={name} className={styles[name]}>
              <SeriesIndexActions
                title={title}
                showSearchAction={showSearchAction}
                isRefreshingSeries={isRefreshingSeries}
                isSearchingSeries={isSearchingSeries}
                onRefreshPress={onRefreshPress}
                onSearchPress={onSearchPress}
                onEditSeriesPress={onEditSeriesPress}
              />
            </VirtualTableRowCell>
          );
        }

        return null;
      })}

      <EditSeriesModal
        isOpen={isEditSeriesModalOpen}
        seriesId={seriesId}
        onModalClose={onEditSeriesModalClose}
        onDeleteSeriesPress={onDeleteSeriesPress}
      />

      <DeleteSeriesModal
        isOpen={isDeleteSeriesModalOpen}
        seriesId={seriesId}
        onModalClose={onDeleteSeriesModalClose}
      />
    </>
  );
}

export default SeriesIndexRow;
