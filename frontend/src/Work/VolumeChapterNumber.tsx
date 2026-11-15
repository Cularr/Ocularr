import React from 'react';
import { Order } from 'Series/Series';
import ChapterNumber, { ChapterNumberProps } from './ChapterNumber';

interface VolumeChapterNumberProps extends ChapterNumberProps {
  releaseDate?: string;
  ordering?: Order;
}

function VolumeChapterNumber(props: VolumeChapterNumberProps) {
  const { kind, releaseDate, ordering, ...otherProps } = props;

  if (
    ordering === 'chronological' &&
    (kind === 'chapter' || kind === 'magazine') &&
    releaseDate
  ) {
    return <span>{releaseDate}</span>;
  }

  return (
    <ChapterNumber
      kind={kind}
      ordering={ordering}
      showVolumeNumber={true}
      {...otherProps}
    />
  );
}

export default VolumeChapterNumber;
