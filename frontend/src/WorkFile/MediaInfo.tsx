import React from 'react';
import { useWorkFile } from './WorkFileProvider';

export type MediaInfoType = 'pageCount' | 'image' | 'readingDirection';

interface MediaInfoProps {
  workFileId?: number;
  type: MediaInfoType;
}

function MediaInfo({ workFileId, type }: MediaInfoProps) {
  const workFile = useWorkFile(workFileId);

  if (!workFile?.mediaInfo) {
    return null;
  }

  const { pageCount, imageFormat, imageWidth, imageHeight, readingDirection } =
    workFile.mediaInfo;

  if (type === 'pageCount') {
    return <span>{pageCount || ''}</span>;
  }

  if (type === 'image') {
    return (
      <span>
        {imageFormat ?? ''}

        {imageFormat && imageWidth && imageHeight ? ' - ' : ''}

        {imageWidth && imageHeight ? `${imageWidth}×${imageHeight}` : ''}
      </span>
    );
  }

  if (type === 'readingDirection') {
    return <span>{readingDirection}</span>;
  }

  return null;
}

export default MediaInfo;
