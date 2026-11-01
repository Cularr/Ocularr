import React from 'react';
import { Order } from 'Series/Series';
import ChapterNumber, { ChapterNumberProps } from './ChapterNumber';

interface VolumeChapterNumberProps extends ChapterNumberProps {
  releaseDate?: string;
  ordering?: Order;
}

function VolumeChapterNumber(props: VolumeChapterNumberProps) {
  const { releaseDate, ordering, ...otherProps } = props;

  if (ordering === 'chronological' && releaseDate) {
    return <span>{releaseDate}</span>;
  }

  return (
    <ChapterNumber
      ordering={ordering}
      showVolumeNumber={true}
      {...otherProps}
    />
  );
}

export default VolumeChapterNumber;
