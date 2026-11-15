import React from 'react';
import { useQueueDetailsForSeries } from 'Activity/Queue/Details/QueueDetailsProvider';
import Label from 'Components/Label';
import { icons, kinds, sizes } from 'Helpers/Props';
import { Kind } from 'Helpers/Props/kinds';
import Work from 'Work/Work';

function getChapterCountKind(
  monitored: boolean,
  workFileCount: number,
  chapterCount: number,
  isDownloading: boolean
) {
  if (isDownloading) {
    return kinds.PURPLE;
  }

  if (workFileCount === chapterCount && chapterCount > 0) {
    return kinds.SUCCESS;
  }

  if (!monitored) {
    return kinds.WARNING;
  }

  if (chapterCount === 0) {
    return kinds.DEFAULT;
  }

  return kinds.DANGER;
}

function getChapterCountIcon(kind: Kind) {
  switch (kind) {
    case kinds.PURPLE:
      return icons.DOWNLOADING;
    case kinds.SUCCESS:
      return icons.CHECK;
    case kinds.WARNING:
      return icons.UNMONITORED;
    case kinds.DEFAULT:
      return icons.NOT_RELEASED;
    default:
      return icons.MISSING;
  }
}

interface VolumeProgressLabelProps {
  className: string;
  seriesId: number;
  volumeWorkId?: number;
  volumeNumber?: number;
  works?: Work[];
  monitored: boolean;
  chapterCount: number;
  workFileCount: number;
}

function VolumeProgressLabel({
  className,
  seriesId,
  volumeWorkId,
  volumeNumber,
  works,
  monitored,
  chapterCount,
  workFileCount,
}: VolumeProgressLabelProps) {
  const queueDetails = useQueueDetailsForSeries(
    seriesId,
    volumeWorkId,
    volumeNumber,
    works
  );

  const newDownloads = queueDetails.count - queueDetails.worksWithFiles;
  const text = newDownloads
    ? `${workFileCount} + ${newDownloads} / ${chapterCount}`
    : `${workFileCount} / ${chapterCount}`;

  const kind = getChapterCountKind(
    monitored,
    workFileCount,
    chapterCount,
    queueDetails.count > 0
  );

  return (
    <Label
      className={className}
      kind={kind}
      size={sizes.LARGE}
      icon={getChapterCountIcon(kind)}
    >
      <span>{text}</span>
    </Label>
  );
}

export default VolumeProgressLabel;
