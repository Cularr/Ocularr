import classNames from 'classnames';
import React, { useCallback, useMemo, useState } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Link from 'Components/Link/Link';
import Markdown from 'Components/Markdown/Markdown';
import useMeasure from 'Helpers/Hooks/useMeasure';
import DeleteSeriesModal from 'Series/Delete/DeleteSeriesModal';
import EditSeriesModal from 'Series/Edit/EditSeriesModal';
import getSeriesMonitored, {
  getSeriesMonitoredLabel,
} from 'Series/getSeriesMonitored';
import SeriesIndexProgressBar from 'Series/Index/ProgressBar/SeriesIndexProgressBar';
import SeriesIndexPosterSelect from 'Series/Index/Select/SeriesIndexPosterSelect';
import SeriesIndexActions from 'Series/Index/SeriesIndexActions';
import { SeriesStatus, Statistics } from 'Series/Series';
import { useSeriesOverviewOptions } from 'Series/seriesOptionsStore';
import SeriesPoster from 'Series/SeriesPoster';
import {
  getSeriesStatusDetails,
  getSeriesStatusGroup,
} from 'Series/SeriesStatus';
import getPublisher from 'Utilities/Series/getPublisher';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import useSeriesIndexItem from '../useSeriesIndexItem';
import { ROW_BORDER, ROW_VERTICAL_PADDING } from './overviewLayout';
import SeriesIndexOverviewInfo from './SeriesIndexOverviewInfo';
import styles from './SeriesIndexOverview.module.css';

// Mirrors .synopsis font-size/line-height in SeriesIndexOverview.css.
const SYNOPSIS_FONT_SIZE = 13.5;
const SYNOPSIS_LINE_HEIGHT = 1.6;

const TITLE_HEIGHT = 38;
const CHIP_STRIP_HEIGHT = 28;

interface SeriesIndexOverviewProps {
  seriesId: number;
  sortKey: string;
  posterWidth: number;
  posterHeight: number;
  rowHeight: number;
  isSelectMode: boolean;
}

function getStatusBadge(status: SeriesStatus) {
  const group = getSeriesStatusGroup(status);

  if (!group) {
    return null;
  }

  return {
    label: getSeriesStatusDetails(status).title,
    statusClass: styles[group],
  };
}

function SeriesIndexOverview(props: SeriesIndexOverviewProps) {
  const {
    seriesId,
    sortKey,
    posterWidth,
    posterHeight,
    rowHeight,
    isSelectMode,
  } = props;

  const { series, qualityProfile, isRefreshingSeries, isSearchingSeries } =
    useSeriesIndexItem(seriesId);

  const overviewOptions = useSeriesOverviewOptions();

  const executeCommand = useExecuteCommand();
  const [isEditSeriesModalOpen, setIsEditSeriesModalOpen] = useState(false);
  const [isDeleteSeriesModalOpen, setIsDeleteSeriesModalOpen] = useState(false);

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

  const contentHeight = useMemo(() => {
    return rowHeight - (ROW_VERTICAL_PADDING * 2 + ROW_BORDER);
  }, [rowHeight]);

  const [chipStripRef, chipStripBounds] = useMeasure();
  const chipStripHeight = chipStripBounds.height || CHIP_STRIP_HEIGHT;

  const synopsisLines = Math.max(
    1,
    Math.floor(
      (contentHeight - TITLE_HEIGHT - chipStripHeight) /
        (SYNOPSIS_FONT_SIZE * SYNOPSIS_LINE_HEIGHT)
    )
  );

  if (!series) {
    return null;
  }

  const monitored = getSeriesMonitored(series);

  const {
    title,
    status,
    path,
    titleSlug,
    nextReleasing,
    previousReleasing,
    added,
    overview,
    statistics = {} as Statistics,
    images,
    tags,
  } = series;

  const {
    volumeCount = 0,
    chapterCount = 0,
    workFileCount = 0,
    totalChapterCount = 0,
    sizeOnDisk = 0,
  } = statistics;

  const link = getSeriesPath({ id: seriesId, titleSlug });

  const elementStyle = {
    width: `${posterWidth}px`,
    height: `${posterHeight}px`,
  };

  const statusBadge = getStatusBadge(status);

  return (
    <div>
      <div className={styles.content}>
        <div className={styles.poster}>
          <div className={styles.posterContainer}>
            {isSelectMode ? (
              <SeriesIndexPosterSelect
                seriesId={seriesId}
                titleSlug={titleSlug}
              />
            ) : null}

            {statusBadge ? (
              <div
                className={classNames(
                  styles.statusPill,
                  statusBadge.statusClass
                )}
              >
                <span className={styles.statusLabel}>{statusBadge.label}</span>
              </div>
            ) : null}

            <Link className={styles.link} style={elementStyle} to={link}>
              <SeriesPoster
                className={styles.posterImage}
                style={elementStyle}
                images={images}
                size={250}
                lazy={false}
                overflow={true}
                title={title}
              />
            </Link>
          </div>

          <SeriesIndexProgressBar
            seriesId={seriesId}
            monitored={monitored}
            status={status}
            chapterCount={chapterCount}
            workFileCount={workFileCount}
            totalChapterCount={totalChapterCount}
            width={posterWidth}
            detailedProgressBar={overviewOptions.detailedProgressBar}
            isStandalone={false}
          />
        </div>

        <div className={styles.info} style={{ maxHeight: contentHeight }}>
          <div className={styles.titleRow}>
            <Link className={styles.title} to={link}>
              {title}
            </Link>

            <div className={styles.actions}>
              <SeriesIndexActions
                title={title}
                className={styles.action}
                showSearchAction={overviewOptions.showSearchAction}
                isRefreshingSeries={isRefreshingSeries}
                isSearchingSeries={isSearchingSeries}
                onRefreshPress={onRefreshPress}
                onSearchPress={onSearchPress}
                onEditSeriesPress={onEditSeriesPress}
              />
            </div>
          </div>

          <Link
            className={styles.synopsis}
            to={link}
            style={{ WebkitLineClamp: synopsisLines }}
          >
            <Markdown data={overview} showLinks={false} />
          </Link>

          <SeriesIndexOverviewInfo
            ref={chipStripRef}
            monitoredLabel={getSeriesMonitoredLabel(series)}
            hiddenEditionsMonitored={statistics.hiddenEditionsMonitored}
            publisher={getPublisher(series, series.language)}
            nextReleasing={nextReleasing}
            previousReleasing={previousReleasing}
            added={added}
            volumeCount={volumeCount}
            qualityProfile={qualityProfile}
            editionProfileId={series.editionProfileId}
            sizeOnDisk={sizeOnDisk}
            path={path}
            sortKey={sortKey}
            showPublisher={overviewOptions.showPublisher}
            showMonitored={overviewOptions.showMonitored}
            showQualityProfile={overviewOptions.showQualityProfile}
            showPreviousReleasing={overviewOptions.showPreviousReleasing}
            showAdded={overviewOptions.showAdded}
            showVolumeCount={overviewOptions.showVolumeCount}
            showPath={overviewOptions.showPath}
            showSizeOnDisk={overviewOptions.showSizeOnDisk}
            showTags={overviewOptions.showTags}
            tags={tags}
          />
        </div>
      </div>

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
    </div>
  );
}

export default SeriesIndexOverview;
