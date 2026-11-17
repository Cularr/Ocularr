import classNames from 'classnames';
import React, { ReactNode, useCallback } from 'react';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import Tooltip from 'Components/Tooltip/Tooltip';
import { icons } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import MediaInfoModel from 'typings/MediaInfo';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import translate from 'Utilities/String/translate';
import ChapterFormats from 'Work/ChapterFormats';
import ChapterNumber from 'Work/ChapterNumber';
import ChapterSearchCell from 'Work/ChapterSearchCell';
import ChapterTitleLink from 'Work/ChapterTitleLink';
import IndexerFlags from 'Work/IndexerFlags';
import LinkedSeriesTitle from 'Work/LinkedSeriesTitle';
import { LinkedSeries, WorkKind } from 'Work/Work';
import WorkStatus from 'Work/WorkStatus';
import MediaInfo from 'WorkFile/MediaInfo';
import WorkFileLanguages from 'WorkFile/WorkFileLanguages';
import { useWorkFile } from 'WorkFile/WorkFileProvider';
import styles from './WorkRow.module.css';
import groupingStyles from './WorkRowGrouping.module.css';

interface WorkRowProps {
  id: number;
  seriesId: number;
  kind: WorkKind;
  workFileIds: number[];
  monitored: boolean;
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  absoluteNumber?: number;
  releaseDateUtc?: string;
  lastChapterType?: string;
  title?: string;
  linkedSeries?: LinkedSeries[];
  isSaving?: boolean;
  isChild?: boolean;
  isFirstChild?: boolean;
  isLastChild?: boolean;
  isClosedParent?: boolean;
  numberAction?: ReactNode;
  onExpandPress?: () => void;
  // workFilePath?: string;
  // workFileRelativePath?: string;
  // workFileSize?: number;
  // releaseGroup?: string;
  // customFormats?: CustomFormat[];
  // customFormatScore: number;
  // indexerFlags?: number;
  mediaInfo?: MediaInfoModel;
  columns: Column[];
  onMonitorWorkPress: (
    workId: number,
    value: boolean,
    { shiftKey }: { shiftKey: boolean }
  ) => void;
}

function WorkRow({
  id,
  seriesId,
  kind,
  workFileIds,
  monitored,
  volumeNumber,
  number,
  numberLabel,
  absoluteNumber,
  releaseDateUtc,
  lastChapterType,
  title,
  linkedSeries = [],
  isSaving,
  isChild = false,
  isFirstChild = false,
  isLastChild = false,
  isClosedParent = false,
  numberAction,
  onExpandPress,
  // workFilePath,
  // workFileRelativePath,
  // workFileSize,
  // releaseGroup,
  // customFormats = [],
  // customFormatScore,
  // indexerFlags = 0,
  columns,
  onMonitorWorkPress,
}: WorkRowProps) {
  const {
    title: seriesTitle,
    monitored: seriesMonitored,
    ordering,
    seriesType,
  } = useSingleSeries(seriesId)!;
  const workFileId = workFileIds[0];
  const workFile = useWorkFile(workFileId);

  const customFormats = workFile?.customFormats ?? [];
  const customFormatScore = workFile?.customFormatScore ?? 0;

  const handleMonitorWorkPress = useCallback(
    (monitored: boolean, options: { shiftKey: boolean }) => {
      onMonitorWorkPress(id, monitored, options);
    },
    [id, onMonitorWorkPress]
  );

  const isNumberVisible = columns.some(
    (column) => column.name === 'number' && column.isVisible
  );

  return (
    <TableRow
      className={isChild ? groupingStyles.childRow : groupingStyles.row}
    >
      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'monitored') {
          return (
            <TableRowCell
              key={name}
              className={classNames(
                styles.monitored,
                isChild && groupingStyles.childMonitored,
                isFirstChild && groupingStyles.firstChildMonitored,
                isLastChild && groupingStyles.lastChildMonitored,
                isClosedParent && groupingStyles.closedParentMonitored
              )}
            >
              <MonitorToggleButton
                className={isChild ? groupingStyles.childToggle : undefined}
                monitored={monitored}
                isDisabled={!seriesMonitored && !monitored}
                isSaving={isSaving}
                onPress={handleMonitorWorkPress}
              />

              {isChild || isClosedParent ? (
                <Link
                  className={classNames(
                    isChild ? groupingStyles.rail : groupingStyles.closedJoint,
                    isFirstChild && groupingStyles.firstRail,
                    isLastChild && groupingStyles.lastRail
                  )}
                  tabIndex={-1}
                  aria-hidden={true}
                  onPress={onExpandPress}
                />
              ) : null}
            </TableRowCell>
          );
        }

        if (name === 'number') {
          return (
            <TableRowCell
              key={name}
              className={classNames(
                ordering === 'sequential'
                  ? styles.chapterNumberSequential
                  : styles.chapterNumber,
                isChild && groupingStyles.child
              )}
            >
              <ChapterNumber
                kind={kind}
                volumeNumber={volumeNumber}
                number={number}
                numberLabel={numberLabel}
                absoluteNumber={absoluteNumber}
                ordering={ordering}
              />
              {numberAction}
            </TableRowCell>
          );
        }

        if (name === 'title') {
          const chapterTitleLink = (
            <ChapterTitleLink
              workId={id}
              seriesId={seriesId}
              chapterTitle={title}
              workEntity="works"
              lastChapterType={lastChapterType}
            />
          );

          return (
            <TableRowCell key={name} className={styles.title}>
              {seriesType === 'magazine' && linkedSeries.length ? (
                <LinkedSeriesTitle linkedSeries={linkedSeries}>
                  {chapterTitleLink}
                </LinkedSeriesTitle>
              ) : (
                chapterTitleLink
              )}
            </TableRowCell>
          );
        }

        if (name === 'path') {
          return <TableRowCell key={name}>{workFile?.path}</TableRowCell>;
        }

        if (name === 'relativePath') {
          return (
            <TableRowCell key={name}>{workFile?.relativePath}</TableRowCell>
          );
        }

        if (name === 'releaseDateUtc') {
          return <RelativeDateCell key={name} date={releaseDateUtc} />;
        }

        if (name === 'customFormats') {
          return (
            <TableRowCell key={name}>
              <ChapterFormats formats={customFormats} />
            </TableRowCell>
          );
        }

        if (name === 'customFormatScore') {
          return (
            <TableRowCell key={name} className={styles.customFormatScore}>
              <Tooltip
                anchor={formatCustomFormatScore(
                  customFormatScore,
                  customFormats.length
                )}
                tooltip={<ChapterFormats formats={customFormats} />}
                position="left"
              />
            </TableRowCell>
          );
        }

        if (name === 'languages') {
          return (
            <TableRowCell key={name} className={styles.languages}>
              <WorkFileLanguages workFileIds={workFileIds} />
            </TableRowCell>
          );
        }

        if (name === 'pageCount') {
          return (
            <TableRowCell key={name} className={styles.pageCount}>
              <MediaInfo type="pageCount" workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'image') {
          return (
            <TableRowCell key={name} className={styles.image}>
              <MediaInfo type="image" workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'readingDirection') {
          return (
            <TableRowCell key={name} className={styles.readingDirection}>
              <MediaInfo type="readingDirection" workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'size') {
          return (
            <TableRowCell key={name} className={styles.size}>
              {!!workFile?.size && formatBytes(workFile?.size)}
            </TableRowCell>
          );
        }

        if (name === 'releaseGroup') {
          return (
            <TableRowCell key={name} className={styles.releaseGroup}>
              {workFile?.releaseGroup}
            </TableRowCell>
          );
        }

        if (name === 'indexerFlags') {
          return (
            <TableRowCell key={name} className={styles.indexerFlags}>
              {workFile?.indexerFlags ? (
                <Popover
                  anchor={<Icon name={icons.FLAG} kind="default" />}
                  title={translate('IndexerFlags')}
                  body={<IndexerFlags indexerFlags={workFile?.indexerFlags} />}
                  position="left"
                />
              ) : null}
            </TableRowCell>
          );
        }

        if (name === 'status') {
          return (
            <TableRowCell key={name} className={styles.status}>
              <WorkStatus workId={id} workFileIds={workFileIds} />
            </TableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <ChapterSearchCell
              key={name}
              workId={id}
              workEntity="works"
              seriesId={seriesId}
              seriesTitle={seriesTitle}
              kind={kind}
              volumeNumber={volumeNumber}
              number={number}
              numberLabel={numberLabel}
              chapterTitle={title}
            >
              {isNumberVisible ? null : numberAction}
            </ChapterSearchCell>
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default WorkRow;
