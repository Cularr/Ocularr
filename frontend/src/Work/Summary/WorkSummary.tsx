import { useQueryClient } from '@tanstack/react-query';
import moment from 'moment-timezone';
import React, { useCallback, useContext, useEffect } from 'react';
import Series from 'Series/Series';
import { useSingleSeries } from 'Series/useSeries';
import QualityProfileName from 'Settings/Profiles/Quality/QualityProfileName';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import isBefore from 'Utilities/Date/isBefore';
import translate from 'Utilities/String/translate';
import useWork, { WorkEntity } from 'Work/useWork';
import Work from 'Work/Work';
import { useDeleteWorkFile } from 'WorkFile/useWorkFiles';
import { useWorkFile, WorkFileContext } from 'WorkFile/WorkFileProvider';
import WorkFileCard from './WorkFileCard';
import styles from './WorkSummary.module.css';

interface WorkSummaryProps {
  seriesId: number;
  workId: number;
  workEntity: WorkEntity;
  workFileId?: number;
}

function WorkSummary({
  seriesId,
  workId,
  workEntity,
  workFileId,
}: WorkSummaryProps) {
  const queryClient = useQueryClient();
  const { qualityProfileId, network } = useSingleSeries(seriesId) as Series;

  const { releaseDateUtc, overview } = useWork(workId, workEntity) as Work;

  const { shortDateFormat, showRelativeDates, timeFormat } =
    useUiSettingsValues();

  const hasWorkFileContext = !!useContext(WorkFileContext);
  const workFile = useWorkFile(workFileId);

  const { deleteWorkFile } = useDeleteWorkFile(workFileId!, workEntity);

  const handleDeleteWorkFile = useCallback(() => {
    deleteWorkFile();
  }, [deleteWorkFile]);

  const workFilePath = workFile?.path;

  useEffect(() => {
    if (hasWorkFileContext && workFileId && !workFilePath) {
      queryClient.invalidateQueries({ queryKey: ['/workFile'] });
    }
  }, [hasWorkFileContext, workFileId, workFilePath, queryClient]);

  return (
    <div>
      <div className={styles.meta}>
        <div className={styles.metaItem}>
          <span className={styles.metaLabel}>
            {isBefore(releaseDateUtc) ? translate('Aired') : translate('Airs')}
          </span>

          <span className={styles.metaValue}>
            {releaseDateUtc ? (
              <>
                {formatDateTime(releaseDateUtc, shortDateFormat, timeFormat, {
                  includeRelativeDay: showRelativeDates,
                })}

                {showRelativeDates ? (
                  <span className={styles.relative}>
                    {' '}
                    ({moment(releaseDateUtc).fromNow()})
                  </span>
                ) : null}
              </>
            ) : (
              translate('Tba')
            )}
          </span>
        </div>

        {network ? (
          <div className={styles.metaItem}>
            <span className={styles.metaLabel}>{translate('Network')}</span>
            <span className={styles.metaValue}>{network}</span>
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
        {overview || translate('NoEpisodeOverview')}
      </div>

      {workFile?.path ? (
        <WorkFileCard
          workFile={workFile}
          onDeleteWorkFile={handleDeleteWorkFile}
        />
      ) : null}
    </div>
  );
}

export default WorkSummary;
