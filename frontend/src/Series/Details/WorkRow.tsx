import classNames from 'classnames';
import React, { memo, ReactNode, useCallback } from 'react';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import MonitorToggleButton from 'Components/MonitorToggleButton';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import VirtualTableRowCell, {
  VirtualTableRowCellProps,
} from 'Components/Table/Cells/VirtualTableRowCell';
import Column from 'Components/Table/Column';
import VirtualTableRow from 'Components/Table/VirtualTableRow';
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
import getWorkTitleFallback from 'Work/getWorkTitleFallback';
import IndexerFlags from 'Work/IndexerFlags';
import LinkedSeriesTitle from 'Work/LinkedSeriesTitle';
import { LinkedSeries, WorkCountType, WorkKind } from 'Work/Work';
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
  countType: WorkCountType;
  workFileIds: number[];
  monitored: boolean;
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  absoluteNumber?: number;
  releaseDate?: string;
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
  sizerColumns?: string[];
  onMonitorWorkPress: (
    workId: number,
    value: boolean,
    { shiftKey }: { shiftKey: boolean }
  ) => void;
}

function RowCell(props: VirtualTableRowCellProps) {
  return <VirtualTableRowCell role="cell" {...props} />;
}

function WorkRow({
  id,
  seriesId,
  kind,
  countType,
  workFileIds,
  monitored,
  volumeNumber,
  number,
  numberLabel,
  absoluteNumber,
  releaseDate,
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
  sizerColumns,
  onMonitorWorkPress,
}: WorkRowProps) {
  const {
    title: seriesTitle,
    chapterTerm,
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
    <VirtualTableRow
      className={isChild ? groupingStyles.childRow : groupingStyles.row}
      role="row"
    >
      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (sizerColumns && !sizerColumns.includes(name)) {
          return <div key={name} />;
        }

        if (name === 'monitored') {
          return (
            <RowCell
              key={name}
              className={classNames(
                styles.cell,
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
            </RowCell>
          );
        }

        if (name === 'number') {
          return (
            <RowCell
              key={name}
              className={classNames(
                styles.number,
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
            </RowCell>
          );
        }

        if (name === 'title') {
          const chapterTitleLink = (
            <ChapterTitleLink
              workId={id}
              seriesId={seriesId}
              chapterTitle={title}
              fallback={getWorkTitleFallback(
                {
                  kind,
                  countType,
                  volumeNumber,
                  number,
                  numberLabel,
                  releaseDate,
                },
                chapterTerm,
                seriesTitle
              )}
              workEntity="works"
              lastChapterType={lastChapterType}
            />
          );

          return (
            <RowCell key={name} className={styles.nowrap}>
              {seriesType === 'magazine' && linkedSeries.length ? (
                <LinkedSeriesTitle linkedSeries={linkedSeries}>
                  {chapterTitleLink}
                </LinkedSeriesTitle>
              ) : (
                chapterTitleLink
              )}
            </RowCell>
          );
        }

        if (name === 'path') {
          return (
            <RowCell key={name} className={styles.cell}>
              {workFile?.path}
            </RowCell>
          );
        }

        if (name === 'relativePath') {
          return (
            <RowCell key={name} className={styles.cell}>
              {workFile?.relativePath}
            </RowCell>
          );
        }

        if (name === 'releaseDateUtc') {
          return (
            <RelativeDateCell
              key={name}
              className={styles.cell}
              date={releaseDateUtc}
              component={RowCell}
            />
          );
        }

        if (name === 'customFormats') {
          return (
            <RowCell key={name} className={styles.cell}>
              <ChapterFormats formats={customFormats} />
            </RowCell>
          );
        }

        if (name === 'customFormatScore') {
          return (
            <RowCell key={name} className={styles.cell}>
              <Tooltip
                anchor={formatCustomFormatScore(
                  customFormatScore,
                  customFormats.length
                )}
                tooltip={<ChapterFormats formats={customFormats} />}
                position="left"
              />
            </RowCell>
          );
        }

        if (name === 'languages') {
          return (
            <RowCell key={name} className={styles.cell}>
              <WorkFileLanguages workFileIds={workFileIds} />
            </RowCell>
          );
        }

        if (name === 'pageCount') {
          return (
            <RowCell key={name} className={styles.cell}>
              <MediaInfo type="pageCount" workFileId={workFileId} />
            </RowCell>
          );
        }

        if (name === 'image') {
          return (
            <RowCell key={name} className={styles.cell}>
              <MediaInfo type="image" workFileId={workFileId} />
            </RowCell>
          );
        }

        if (name === 'readingDirection') {
          return (
            <RowCell key={name} className={styles.cell}>
              <MediaInfo type="readingDirection" workFileId={workFileId} />
            </RowCell>
          );
        }

        if (name === 'size') {
          return (
            <RowCell key={name} className={styles.cell}>
              {!!workFile?.size && formatBytes(workFile?.size)}
            </RowCell>
          );
        }

        if (name === 'releaseGroup') {
          return (
            <RowCell key={name} className={styles.cell}>
              {workFile?.releaseGroup}
            </RowCell>
          );
        }

        if (name === 'indexerFlags') {
          return (
            <RowCell key={name} className={styles.cell}>
              {workFile?.indexerFlags ? (
                <Popover
                  anchor={<Icon name={icons.FLAG} kind="default" />}
                  title={translate('IndexerFlags')}
                  body={<IndexerFlags indexerFlags={workFile?.indexerFlags} />}
                  position="left"
                />
              ) : null}
            </RowCell>
          );
        }

        if (name === 'status') {
          return (
            <RowCell key={name} className={styles.status}>
              <WorkStatus workId={id} workFileIds={workFileIds} />
            </RowCell>
          );
        }

        if (name === 'actions') {
          return (
            <ChapterSearchCell
              key={name}
              className={styles.nowrap}
              component={RowCell}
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
    </VirtualTableRow>
  );
}

export default memo(WorkRow);
