import React from 'react';
import Series from 'Series/Series';
import formatVolumeNumbers from 'Volume/formatVolumeNumbers';
import VolumeChapterNumber from 'Work/VolumeChapterNumber';
import Work from 'Work/Work';

interface WorkCellContentProps {
  works: Work[];
  isFullVolume: boolean;
  volumeNumbers: number[];
  series?: Series;
}

export default function WorkCellContent({
  works,
  isFullVolume,
  volumeNumbers,
  series,
}: WorkCellContentProps) {
  if (works.length === 0) {
    return '-';
  }

  if (isFullVolume && volumeNumbers.length) {
    return formatVolumeNumbers(volumeNumbers);
  }

  if (works.length === 1) {
    const work = works[0];

    return (
      <VolumeChapterNumber
        volumeNumber={work.volumeNumber}
        chapterNumber={work.chapterNumber}
        absoluteChapterNumber={work.absoluteChapterNumber}
        ordering={series?.ordering}
        alternateTitles={series?.alternateTitles}
        sceneVolumeNumber={work.sceneVolumeNumber}
        sceneChapterNumber={work.sceneChapterNumber}
        sceneAbsoluteChapterNumber={work.sceneAbsoluteChapterNumber}
        unverifiedSceneNumbering={work.unverifiedSceneNumbering}
      />
    );
  }

  const firstChapter = works[0];
  const lastWork = works[works.length - 1];

  return (
    <>
      <VolumeChapterNumber
        volumeNumber={firstChapter.volumeNumber}
        chapterNumber={firstChapter.chapterNumber}
        absoluteChapterNumber={firstChapter.absoluteChapterNumber}
        ordering={series?.ordering}
        alternateTitles={series?.alternateTitles}
        sceneVolumeNumber={firstChapter.sceneVolumeNumber}
        sceneChapterNumber={firstChapter.sceneChapterNumber}
        sceneAbsoluteChapterNumber={firstChapter.sceneAbsoluteChapterNumber}
        unverifiedSceneNumbering={firstChapter.unverifiedSceneNumbering}
      />
      {' - '}
      <VolumeChapterNumber
        volumeNumber={lastWork.volumeNumber}
        chapterNumber={lastWork.chapterNumber}
        absoluteChapterNumber={lastWork.absoluteChapterNumber}
        ordering={series?.ordering}
        alternateTitles={series?.alternateTitles}
        sceneVolumeNumber={lastWork.sceneVolumeNumber}
        sceneChapterNumber={lastWork.sceneChapterNumber}
        sceneAbsoluteChapterNumber={lastWork.sceneAbsoluteChapterNumber}
        unverifiedSceneNumbering={lastWork.unverifiedSceneNumbering}
      />
    </>
  );
}
