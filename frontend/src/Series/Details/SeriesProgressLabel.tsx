import React, { useMemo } from 'react';
import { useQueueDetailsForSeries } from 'Activity/Queue/Details/QueueDetailsProvider';
import Label from 'Components/Label';
import { icons, kinds, sizes } from 'Helpers/Props';
import { Kind } from 'Helpers/Props/kinds';
import { getEditionWorks } from 'Work/getChildWorks';
import useWorks from 'Work/useWorks';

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

  return kinds.DANGER;
}

function getChapterCountIcon(kind: Kind, chapterCount: number) {
  switch (kind) {
    case kinds.PURPLE:
      return icons.DOWNLOADING;
    case kinds.SUCCESS:
      return icons.CHECK;
    case kinds.WARNING:
      return icons.UNMONITORED;
    default:
      return chapterCount === 0 ? icons.NOT_RELEASED : icons.MISSING;
  }
}

interface SeriesProgressLabelProps {
  className: string;
  seriesId: number;
  monitored: boolean;
  chapterCount: number;
  workFileCount: number;
}

function SeriesProgressLabel({
  className,
  seriesId,
  monitored,
  chapterCount,
  workFileCount,
}: SeriesProgressLabelProps) {
  const { data } = useWorks({ seriesId }, { isShared: false });
  const works = useMemo(() => getEditionWorks(data), [data]);
  const queueDetails = useQueueDetailsForSeries(
    seriesId,
    undefined,
    undefined,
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
      icon={getChapterCountIcon(kind, chapterCount)}
    >
      <span>{text}</span>
    </Label>
  );
}

export default SeriesProgressLabel;
