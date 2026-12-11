import React from 'react';
import Series from 'Series/Series';
import translate from 'Utilities/String/translate';
import formatVolumeNumbers from 'Volume/formatVolumeNumbers';
import VolumeChapterNumber from 'Work/VolumeChapterNumber';
import Work from 'Work/Work';

interface WorkCellContentProps {
  works: Work[];
  isFullVolume: boolean;
  isChapterPart: boolean;
  chapterPart?: number;
  chapterPartTotal?: number;
  series?: Series;
}

export default function WorkCellContent({
  works,
  isFullVolume,
  isChapterPart,
  chapterPart,
  chapterPartTotal,
  series,
}: WorkCellContentProps) {
  if (works.length === 0) {
    return '-';
  }

  const volumeNumbers = works
    .filter((work) => work.kind === 'volume')
    .map((work) => work.volumeNumber ?? work.number)
    .filter((n): n is number => n != null)
    .sort((a, b) => a - b);

  if (
    isFullVolume &&
    volumeNumbers.length > 1 &&
    volumeNumbers.length === works.length
  ) {
    return formatVolumeNumbers(volumeNumbers);
  }

  const chapterPartText =
    isChapterPart && chapterPart
      ? ` (${translate('ChapterPart')} ${
          chapterPartTotal ? `${chapterPart}/${chapterPartTotal}` : chapterPart
        })`
      : '';

  if (works.length === 1) {
    const work = works[0];

    return (
      <>
        <VolumeChapterNumber
          kind={work.kind}
          volumeNumber={work.volumeNumber}
          number={work.number}
          numberLabel={work.numberLabel}
          absoluteNumber={work.absoluteNumber}
          fallback={series?.title}
          releaseDate={work.releaseDate}
          ordering={series?.ordering}
          chapterTerm={series?.chapterTerm}
        />
        {chapterPartText}
      </>
    );
  }

  const firstWork = works[0];
  const lastWork = works[works.length - 1];

  return (
    <>
      <VolumeChapterNumber
        kind={firstWork.kind}
        volumeNumber={firstWork.volumeNumber}
        number={firstWork.number}
        numberLabel={firstWork.numberLabel}
        absoluteNumber={firstWork.absoluteNumber}
        releaseDate={firstWork.releaseDate}
        ordering={series?.ordering}
        chapterTerm={series?.chapterTerm}
      />
      {' - '}
      <VolumeChapterNumber
        kind={lastWork.kind}
        volumeNumber={lastWork.volumeNumber}
        number={lastWork.number}
        numberLabel={lastWork.numberLabel}
        absoluteNumber={lastWork.absoluteNumber}
        releaseDate={lastWork.releaseDate}
        ordering={series?.ordering}
        chapterTerm={series?.chapterTerm}
      />
      {chapterPartText}
    </>
  );
}
