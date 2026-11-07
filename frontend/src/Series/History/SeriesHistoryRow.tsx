import React, { useCallback, useMemo, useState } from 'react';
import HistoryDetails from 'Activity/History/Details/HistoryDetails';
import HistoryEventTypeCell from 'Activity/History/HistoryEventTypeCell';
import { useMarkAsFailed } from 'Activity/History/useHistory';
import Icon from 'Components/Icon';
import IconButton from 'Components/Link/IconButton';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import { useSingleSeries } from 'Series/useSeries';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import { HistoryData, HistoryEventType } from 'typings/History';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import translate from 'Utilities/String/translate';
import ChapterFormats from 'Work/ChapterFormats';
import ChapterNumber from 'Work/ChapterNumber';
import useWork from 'Work/useWork';
import VolumeChapterNumber from 'Work/VolumeChapterNumber';
import WorkLanguages from 'Work/WorkLanguages';
import WorkQuality from 'Work/WorkQuality';
import styles from './SeriesHistoryRow.module.css';

interface SeriesHistoryRowProps {
  id: number;
  seriesId: number;
  workId: number;
  eventType: HistoryEventType;
  sourceTitle: string;
  languages?: Language[];
  quality: QualityModel;
  qualityCutoffNotMet: boolean;
  customFormats?: CustomFormat[];
  date: string;
  data: HistoryData;
  downloadId?: string;
  fullSeries: boolean;
  customFormatScore: number;
}

function SeriesHistoryRow({
  id,
  seriesId,
  workId,
  eventType,
  sourceTitle,
  languages = [],
  quality,
  qualityCutoffNotMet,
  customFormats = [],
  date,
  data,
  downloadId,
  fullSeries,
  customFormatScore,
}: SeriesHistoryRowProps) {
  const series = useSingleSeries(seriesId);
  const work = useWork(workId, 'works');
  const { markAsFailed } = useMarkAsFailed(id, 'series');
  const [isMarkAsFailedModalOpen, setIsMarkAsFailedModalOpen] = useState(false);

  const WorkComponent = fullSeries ? VolumeChapterNumber : ChapterNumber;

  const title = useMemo(() => {
    switch (eventType) {
      case 'grabbed':
        return 'Grabbed';
      case 'seriesFolderImported':
        return 'Series Folder Imported';
      case 'downloadFolderImported':
        return 'Download Folder Imported';
      case 'downloadFailed':
        return 'Download Failed';
      case 'workFileDeleted':
        return 'Work File Deleted';
      case 'workFileRenamed':
        return 'Work File Renamed';
      case 'workFileRetagged':
        return 'Work File Retagged';
      case 'downloadIgnored':
        return 'Download Ignored';
      default:
        return 'Unknown';
    }
  }, [eventType]);

  const handleMarkAsFailedPress = useCallback(() => {
    setIsMarkAsFailedModalOpen(true);
  }, []);

  const handleConfirmMarkAsFailed = useCallback(() => {
    markAsFailed();
    setIsMarkAsFailedModalOpen(false);
  }, [markAsFailed]);

  const handleMarkAsFailedModalClose = useCallback(() => {
    setIsMarkAsFailedModalOpen(false);
  }, []);

  if (!series || !work) {
    return null;
  }

  const detailsLabel = translate('DetailsForTitle', { title: sourceTitle });
  const markAsFailedLabel = translate('MarkAsFailedWithTitle', {
    title: sourceTitle,
  });

  return (
    <TableRow>
      <HistoryEventTypeCell eventType={eventType} data={data} />

      <TableRowCell>
        <WorkComponent
          volumeNumber={work.volumeNumber}
          chapterNumber={work.chapterNumber}
          absoluteChapterNumber={work.absoluteChapterNumber}
          ordering={series.ordering}
          alternateTitles={series.alternateTitles}
          sceneVolumeNumber={work.sceneVolumeNumber}
          sceneChapterNumber={work.sceneChapterNumber}
          sceneAbsoluteChapterNumber={work.sceneAbsoluteChapterNumber}
        />
      </TableRowCell>

      <TableRowCell className={styles.sourceTitle}>{sourceTitle}</TableRowCell>

      <TableRowCell>
        <WorkLanguages languages={languages} />
      </TableRowCell>

      <TableRowCell>
        <WorkQuality quality={quality} isCutoffNotMet={qualityCutoffNotMet} />
      </TableRowCell>

      <TableRowCell>
        <ChapterFormats formats={customFormats} />
      </TableRowCell>

      <TableRowCell>
        {formatCustomFormatScore(customFormatScore, customFormats.length)}
      </TableRowCell>

      <RelativeDateCell date={date} includeSeconds={true} includeTime={true} />

      <TableRowCell className={styles.actions}>
        <Popover
          anchor={<Icon name={icons.INFO} />}
          accessibleLabel={detailsLabel}
          title={title}
          body={
            <HistoryDetails
              eventType={eventType}
              sourceTitle={sourceTitle}
              data={data}
              downloadId={downloadId}
            />
          }
          position={tooltipPositions.LEFT}
        />

        {eventType === 'grabbed' ? (
          <IconButton
            title={markAsFailedLabel}
            aria-label={markAsFailedLabel}
            name={icons.REMOVE}
            onPress={handleMarkAsFailedPress}
          />
        ) : null}
      </TableRowCell>

      <ConfirmModal
        isOpen={isMarkAsFailedModalOpen}
        kind={kinds.DANGER}
        title={translate('MarkAsFailed')}
        message={translate('MarkAsFailedConfirmation', { sourceTitle })}
        confirmLabel={translate('MarkAsFailed')}
        onConfirm={handleConfirmMarkAsFailed}
        onCancel={handleMarkAsFailedModalClose}
      />
    </TableRow>
  );
}

export default SeriesHistoryRow;
