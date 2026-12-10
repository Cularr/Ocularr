import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Link from 'Components/Link/Link';
import DeleteSeriesModal from 'Series/Delete/DeleteSeriesModal';
import EditSeriesModal from 'Series/Edit/EditSeriesModal';
import getSeriesMonitored, {
  getSeriesMonitoredLabel,
} from 'Series/getSeriesMonitored';
import SeriesIndexProgressBar from 'Series/Index/ProgressBar/SeriesIndexProgressBar';
import SeriesIndexPosterSelect from 'Series/Index/Select/SeriesIndexPosterSelect';
import SeriesIndexActions from 'Series/Index/SeriesIndexActions';
import SeriesIndexTags from 'Series/Index/SeriesIndexTags';
import { SeriesStatus, Statistics } from 'Series/Series';
import {
  ShowStatusMode,
  useSeriesPosterOptions,
} from 'Series/seriesOptionsStore';
import SeriesPoster from 'Series/SeriesPoster';
import {
  getSeriesStatusDetails,
  getSeriesStatusGroup,
} from 'Series/SeriesStatus';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import getPublisher from 'Utilities/Series/getPublisher';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import HiddenEditionsIcon from '../HiddenEditionsIcon';
import useSeriesIndexItem from '../useSeriesIndexItem';
import SeriesIndexPosterInfo from './SeriesIndexPosterInfo';
import styles from './SeriesIndexPoster.module.css';

interface SeriesIndexPosterProps {
  seriesId: number;
  sortKey: string;
  isSelectMode: boolean;
  posterWidth: number;
  posterHeight: number;
}

function getStatusBadge(status: SeriesStatus, showStatuses: ShowStatusMode[]) {
  const group = getSeriesStatusGroup(status);

  if (!group || !showStatuses.includes(group)) {
    return null;
  }

  return {
    label: getSeriesStatusDetails(status).title,
    statusClass: styles[group],
  };
}

function SeriesIndexPoster(props: SeriesIndexPosterProps) {
  const { seriesId, sortKey, isSelectMode, posterWidth, posterHeight } = props;

  const { series, qualityProfile, isRefreshingSeries, isSearchingSeries } =
    useSeriesIndexItem(seriesId);

  const {
    detailedProgressBar,
    showTitle,
    showMonitored,
    showQualityProfile,
    showTags,
    showSearchAction,
    showStatuses,
  } = useSeriesPosterOptions();

  const { showRelativeDates, shortDateFormat, longDateFormat, timeFormat } =
    useUiSettingsValues();

  const executeCommand = useExecuteCommand();
  const [hasPosterError, setHasPosterError] = useState(false);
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

  const onPosterLoadError = useCallback(() => {
    setHasPosterError(true);
  }, [setHasPosterError]);

  const onPosterLoad = useCallback(() => {
    setHasPosterError(false);
  }, [setHasPosterError]);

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

  if (!series) {
    return null;
  }

  const monitored = getSeriesMonitored(series);

  const {
    title,
    status,
    path,
    titleSlug,
    originalCountry,
    originalLanguage,
    nextReleasing,
    previousReleasing,
    added,
    statistics = {} as Statistics,
    images,
    ratings,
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

  const statusBadge = getStatusBadge(status, showStatuses);

  const monitoredLabel = getSeriesMonitoredLabel(series);

  return (
    <div className={styles.content}>
      <div className={styles.posterContainer} title={title}>
        {isSelectMode ? (
          <SeriesIndexPosterSelect seriesId={seriesId} titleSlug={titleSlug} />
        ) : null}

        <div className={styles.controls}>
          <SeriesIndexActions
            title={title}
            className={styles.action}
            showSearchAction={showSearchAction}
            isRefreshingSeries={isRefreshingSeries}
            isSearchingSeries={isSearchingSeries}
            tabIndex={-1}
            onRefreshPress={onRefreshPress}
            onSearchPress={onSearchPress}
            onEditSeriesPress={onEditSeriesPress}
          />
        </div>

        {statusBadge ? (
          <div
            className={classNames(styles.status, statusBadge.statusClass)}
            title={statusBadge.label}
          >
            <span className={styles.statusLabel}>{statusBadge.label}</span>
          </div>
        ) : null}

        <Link className={styles.link} style={elementStyle} to={link}>
          <SeriesPoster
            style={elementStyle}
            images={images}
            size={250}
            lazy={false}
            overflow={true}
            title={title}
            onError={onPosterLoadError}
            onLoad={onPosterLoad}
          />

          {hasPosterError ? (
            <div className={styles.overlayTitle}>{title}</div>
          ) : null}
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
        detailedProgressBar={detailedProgressBar}
        isStandalone={false}
      />

      {showTitle ? (
        <div className={styles.title} title={title}>
          {title}
        </div>
      ) : null}

      {showMonitored || (showQualityProfile && !!qualityProfile?.name) ? (
        <div className={styles.meta}>
          {showMonitored ? (
            <>
              <HiddenEditionsIcon count={statistics.hiddenEditionsMonitored} />
              {monitoredLabel}
            </>
          ) : null}

          {showMonitored && showQualityProfile && !!qualityProfile?.name ? (
            <span className={styles.metaSep}> · </span>
          ) : null}
          {showQualityProfile && !!qualityProfile?.name
            ? qualityProfile.name
            : null}
        </div>
      ) : null}

      {nextReleasing ? (
        <div
          className={styles.nextReleasing}
          title={`${translate('NextRelease')}: ${formatDateTime(
            nextReleasing,
            longDateFormat,
            timeFormat
          )}`}
        >
          {getRelativeDate({
            date: nextReleasing,
            shortDateFormat,
            showRelativeDates,
            timeFormat,
            timeForToday: true,
          })}
        </div>
      ) : null}

      {showTags && tags.length ? (
        <div className={styles.tags}>
          <SeriesIndexTags tags={tags} />
        </div>
      ) : null}

      <SeriesIndexPosterInfo
        originalCountry={originalCountry}
        originalLanguage={originalLanguage}
        publisher={getPublisher(series, series.language)}
        previousReleasing={previousReleasing}
        added={added}
        volumeCount={volumeCount}
        sizeOnDisk={sizeOnDisk}
        path={path}
        qualityProfile={qualityProfile}
        showQualityProfile={showQualityProfile}
        showRelativeDates={showRelativeDates}
        sortKey={sortKey}
        shortDateFormat={shortDateFormat}
        longDateFormat={longDateFormat}
        timeFormat={timeFormat}
        tags={tags}
        showTags={showTags}
        ratings={ratings}
      />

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

export default SeriesIndexPoster;
