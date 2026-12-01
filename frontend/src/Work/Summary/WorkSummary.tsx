import { useQueryClient } from '@tanstack/react-query';
import moment from 'moment-timezone';
import React, { useCallback, useContext, useEffect } from 'react';
import Series from 'Series/Series';
import SeriesPoster from 'Series/SeriesPoster';
import { useSingleSeries } from 'Series/useSeries';
import QualityProfileName from 'Settings/Profiles/Quality/QualityProfileName';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatReleaseDate from 'Utilities/Date/formatReleaseDate';
import getReleaseDatePrecision from 'Utilities/Date/getReleaseDatePrecision';
import isBefore from 'Utilities/Date/isBefore';
import { getPublisherNames } from 'Utilities/Series/getPublisher';
import translate from 'Utilities/String/translate';
import formatWorkNumber from 'Work/formatWorkNumber';
import getWorkKindName from 'Work/getWorkKindName';
import useWork, { WorkEntity } from 'Work/useWork';
import { useWorkCovers } from 'Work/useWorks';
import Work from 'Work/Work';
import { useDeleteWorkFile } from 'WorkFile/useWorkFiles';
import { WorkFile } from 'WorkFile/WorkFile';
import { useWorkFilesById, WorkFileContext } from 'WorkFile/WorkFileProvider';
import WorkFileCard from './WorkFileCard';
import styles from './WorkSummary.module.css';

interface WorkSummaryFileProps {
  workFile: WorkFile;
  workEntity: WorkEntity;
  linkedSeriesTitles: string[];
}

function WorkSummaryFile({
  workFile,
  workEntity,
  linkedSeriesTitles,
}: WorkSummaryFileProps) {
  const { deleteWorkFile } = useDeleteWorkFile(workFile.id, workEntity);

  const handleDeleteWorkFile = useCallback(
    (deleteLinked: boolean) => {
      deleteWorkFile(deleteLinked);
    },
    [deleteWorkFile]
  );

  return (
    <WorkFileCard
      workFile={workFile}
      linkedSeriesTitles={linkedSeriesTitles}
      onDeleteWorkFile={handleDeleteWorkFile}
    />
  );
}

interface WorkSummaryProps {
  seriesId: number;
  workId: number;
  workEntity: WorkEntity;
  workFileIds: number[];
}

function WorkSummary({
  seriesId,
  workId,
  workEntity,
  workFileIds,
}: WorkSummaryProps) {
  const queryClient = useQueryClient();
  const series = useSingleSeries(seriesId) as Series;
  const { qualityProfileId } = series;
  const publishers = getPublisherNames(series);

  const work = useWork(workId, workEntity) as Work;

  const {
    releaseDate,
    releaseDateUtc,
    overview,
    kind,
    countType,
    pageCount,
    isbn,
    linkedSeries = [],
  } = work;

  const covers = useWorkCovers(workId);
  const precision = getReleaseDatePrecision(releaseDate);

  const { shortDateFormat, showRelativeDates, timeFormat } =
    useUiSettingsValues();

  const hasWorkFileContext = !!useContext(WorkFileContext);
  const workFiles = useWorkFilesById(workFileIds);
  const isMissingWorkFiles = workFiles.length < workFileIds.length;

  useEffect(() => {
    if (hasWorkFileContext && isMissingWorkFiles) {
      queryClient.invalidateQueries({ queryKey: ['/workFile'] });
    }
  }, [hasWorkFileContext, isMissingWorkFiles, queryClient]);

  return (
    <div>
      <div className={styles.summary}>
        {covers.length ? (
          <SeriesPoster
            className={styles.cover}
            images={covers}
            title={`${series.title} ${formatWorkNumber(
              work,
              true,
              series.chapterTerm
            )}`}
            lazy={false}
          />
        ) : null}

        <div className={styles.details}>
          <div className={styles.meta}>
            <div className={styles.metaItem}>
              <span className={styles.metaLabel}>
                {isBefore(releaseDateUtc)
                  ? translate('Released')
                  : translate('Releases')}
              </span>

              <span className={styles.metaValue}>
                {releaseDateUtc ? (
                  <>
                    {precision === 'time'
                      ? formatDateTime(
                          releaseDateUtc,
                          shortDateFormat,
                          timeFormat,
                          {
                            includeRelativeDay: showRelativeDates,
                          }
                        )
                      : formatReleaseDate(
                          releaseDate,
                          releaseDateUtc,
                          shortDateFormat,
                          timeFormat
                        )}

                    {showRelativeDates &&
                    (precision === 'day' || precision === 'time') ? (
                      <span className={styles.relative}>
                        {' '}
                        (
                        {moment(
                          precision === 'time'
                            ? releaseDateUtc
                            : releaseDate ?? releaseDateUtc
                        ).fromNow()}
                        )
                      </span>
                    ) : null}
                  </>
                ) : (
                  translate('Tba')
                )}
              </span>
            </div>

            <div className={styles.metaItem}>
              <span className={styles.metaLabel}>{translate('Type')}</span>
              <span className={styles.metaValue}>
                {getWorkKindName(kind, series.chapterTerm)}
                {countType === 'extra' ? ` · ${translate('Extra')}` : null}
              </span>
            </div>

            {pageCount ? (
              <div className={styles.metaItem}>
                <span className={styles.metaLabel}>{translate('Pages')}</span>
                <span className={styles.metaValue}>{pageCount}</span>
              </div>
            ) : null}

            {isbn ? (
              <div className={styles.metaItem}>
                <span className={styles.metaLabel}>{translate('Isbn')}</span>
                <span className={styles.metaValue}>{isbn}</span>
              </div>
            ) : null}

            {publishers?.length ? (
              <div className={styles.metaItem}>
                <span className={styles.metaLabel}>
                  {translate('Publishers')}
                </span>
                <span className={styles.metaValue}>
                  {publishers.join(', ')}
                </span>
              </div>
            ) : null}

            <div className={styles.metaItem}>
              <span className={styles.metaLabel}>
                {translate('QualityProfile')}
              </span>

              <span className={styles.metaValue}>
                <QualityProfileName qualityProfileId={qualityProfileId} />
              </span>
            </div>
          </div>

          <div className={styles.overview}>
            {overview || translate('NoWorkOverview')}
          </div>
        </div>
      </div>

      {workFiles.map((workFile) => (
        <WorkSummaryFile
          key={workFile.id}
          workFile={workFile}
          workEntity={workEntity}
          linkedSeriesTitles={linkedSeries.map(({ title }) => title)}
        />
      ))}
    </div>
  );
}

export default WorkSummary;
