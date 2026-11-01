import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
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
import formatRuntime from 'Utilities/Number/formatRuntime';
import translate from 'Utilities/String/translate';
import ChapterFormats from 'Work/ChapterFormats';
import ChapterNumber from 'Work/ChapterNumber';
import ChapterSearchCell from 'Work/ChapterSearchCell';
import ChapterTitleLink from 'Work/ChapterTitleLink';
import IndexerFlags from 'Work/IndexerFlags';
import WorkStatus from 'Work/WorkStatus';
import MediaInfo from 'WorkFile/MediaInfo';
import WorkFileLanguages from 'WorkFile/WorkFileLanguages';
import { useWorkFile } from 'WorkFile/WorkFileProvider';
import styles from './WorkRow.module.css';

interface WorkRowProps {
  id: number;
  seriesId: number;
  workFileId?: number;
  monitored: boolean;
  volumeNumber: number;
  chapterNumber: number;
  absoluteChapterNumber?: number;
  sceneVolumeNumber?: number;
  sceneChapterNumber?: number;
  sceneAbsoluteChapterNumber?: number;
  releaseDateUtc?: string;
  runtime?: number;
  lastChapterType?: string;
  title: string;
  isSaving?: boolean;
  unverifiedSceneNumbering?: boolean;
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
  workFileId,
  monitored,
  volumeNumber,
  chapterNumber,
  absoluteChapterNumber,
  sceneVolumeNumber,
  sceneChapterNumber,
  sceneAbsoluteChapterNumber,
  releaseDateUtc,
  runtime,
  lastChapterType,
  title,
  unverifiedSceneNumbering,
  isSaving,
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
    useSceneNumbering,
    monitored: seriesMonitored,
    ordering,
    alternateTitles = [],
  } = useSingleSeries(seriesId)!;
  const workFile = useWorkFile(workFileId);

  const customFormats = workFile?.customFormats ?? [];
  const customFormatScore = workFile?.customFormatScore ?? 0;

  const handleMonitorWorkPress = useCallback(
    (monitored: boolean, options: { shiftKey: boolean }) => {
      onMonitorWorkPress(id, monitored, options);
    },
    [id, onMonitorWorkPress]
  );

  return (
    <TableRow>
      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'monitored') {
          return (
            <TableRowCell key={name} className={styles.monitored}>
              <MonitorToggleButton
                monitored={monitored}
                isDisabled={!seriesMonitored && !monitored}
                isSaving={isSaving}
                onPress={handleMonitorWorkPress}
              />
            </TableRowCell>
          );
        }

        if (name === 'chapterNumber') {
          return (
            <TableRowCell
              key={name}
              className={
                ordering === 'sequential'
                  ? styles.chapterNumberSequential
                  : styles.chapterNumber
              }
            >
              <ChapterNumber
                volumeNumber={volumeNumber}
                chapterNumber={chapterNumber}
                absoluteChapterNumber={absoluteChapterNumber}
                useSceneNumbering={useSceneNumbering}
                unverifiedSceneNumbering={unverifiedSceneNumbering}
                ordering={ordering}
                sceneVolumeNumber={sceneVolumeNumber}
                sceneChapterNumber={sceneChapterNumber}
                sceneAbsoluteChapterNumber={sceneAbsoluteChapterNumber}
                alternateTitles={alternateTitles}
              />
            </TableRowCell>
          );
        }

        if (name === 'title') {
          return (
            <TableRowCell key={name} className={styles.title}>
              <ChapterTitleLink
                workId={id}
                seriesId={seriesId}
                chapterTitle={title}
                workEntity="works"
                lastChapterType={lastChapterType}
              />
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

        if (name === 'runtime') {
          return (
            <TableRowCell key={name} className={styles.runtime}>
              {formatRuntime(runtime)}
            </TableRowCell>
          );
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
              <WorkFileLanguages workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'audioInfo') {
          return (
            <TableRowCell key={name} className={styles.audio}>
              <MediaInfo type="audio" workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'audioLanguages') {
          return (
            <TableRowCell key={name} className={styles.audioLanguages}>
              <MediaInfo type="audioLanguages" workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'subtitleLanguages') {
          return (
            <TableRowCell key={name} className={styles.subtitles}>
              <MediaInfo type="subtitles" workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'videoCodec') {
          return (
            <TableRowCell key={name} className={styles.video}>
              <MediaInfo type="video" workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'videoDynamicRangeType') {
          return (
            <TableRowCell key={name} className={styles.videoDynamicRangeType}>
              <MediaInfo type="videoDynamicRangeType" workFileId={workFileId} />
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
              <WorkStatus workId={id} workFileId={workFileId} />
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
              volumeNumber={volumeNumber}
              chapterNumber={chapterNumber}
              chapterTitle={title}
            />
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default WorkRow;
