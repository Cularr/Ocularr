import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import SeriesTitleLink from 'Series/SeriesTitleLink';
import { useSingleSeries } from 'Series/useSeries';
import { SelectStateInputProps } from 'typings/props';
import ChapterSearchCell from 'Work/ChapterSearchCell';
import ChapterTitleLink from 'Work/ChapterTitleLink';
import VolumeChapterNumber from 'Work/VolumeChapterNumber';
import Work from 'Work/Work';
import WorkStatus from 'Work/WorkStatus';
import WorkFileLanguages from 'WorkFile/WorkFileLanguages';
import WorkFileQuality from 'WorkFile/WorkFileQuality';
import styles from './CutoffUnmetRow.module.css';

interface CutoffUnmetRowProps {
  id: number;
  seriesId: number;
  workFileId?: number;
  volumeNumber: number;
  chapterNumber: number;
  absoluteChapterNumber?: number;
  sceneVolumeNumber?: number;
  sceneChapterNumber?: number;
  sceneAbsoluteChapterNumber?: number;
  unverifiedSceneNumbering: boolean;
  releaseDateUtc?: string;
  lastSearchTime?: string;
  title: string;
  columns: Column[];
}

function CutoffUnmetRow({
  id,
  seriesId,
  workFileId,
  volumeNumber,
  chapterNumber,
  absoluteChapterNumber,
  sceneVolumeNumber,
  sceneChapterNumber,
  sceneAbsoluteChapterNumber,
  unverifiedSceneNumbering,
  releaseDateUtc,
  lastSearchTime,
  title,
  columns,
}: CutoffUnmetRowProps) {
  const series = useSingleSeries(seriesId);
  const { toggleSelected, useIsSelected } = useSelect<Work>();
  const isSelected = useIsSelected(id);

  const handleSelectedChange = useCallback(
    ({ id, value, shiftKey = false }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  if (!series || !workFileId) {
    return null;
  }

  return (
    <TableRow>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={handleSelectedChange}
      />

      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'series.sortTitle') {
          return (
            <TableRowCell key={name}>
              <SeriesTitleLink
                titleSlug={series.titleSlug}
                title={series.title}
              />
            </TableRowCell>
          );
        }

        if (name === 'work') {
          return (
            <TableRowCell key={name} className={styles.work}>
              <VolumeChapterNumber
                volumeNumber={volumeNumber}
                chapterNumber={chapterNumber}
                absoluteChapterNumber={absoluteChapterNumber}
                ordering={series.ordering}
                alternateTitles={series.alternateTitles}
                sceneVolumeNumber={sceneVolumeNumber}
                sceneChapterNumber={sceneChapterNumber}
                sceneAbsoluteChapterNumber={sceneAbsoluteChapterNumber}
                unverifiedSceneNumbering={unverifiedSceneNumbering}
              />
            </TableRowCell>
          );
        }

        if (name === 'works.title') {
          return (
            <TableRowCell key={name}>
              <ChapterTitleLink
                workId={id}
                seriesId={series.id}
                workEntity="wanted.cutoffUnmet"
                chapterTitle={title}
              />
            </TableRowCell>
          );
        }

        if (name === 'works.releaseDateUtc') {
          return <RelativeDateCell key={name} date={releaseDateUtc} />;
        }

        if (name === 'works.lastSearchTime') {
          return (
            <RelativeDateCell
              key={name}
              date={lastSearchTime}
              includeSeconds={true}
            />
          );
        }

        if (name === 'languages') {
          return (
            <TableRowCell key={name} className={styles.languages}>
              <WorkFileLanguages workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'quality') {
          return (
            <TableRowCell key={name}>
              <WorkFileQuality workFileId={workFileId} />
            </TableRowCell>
          );
        }

        if (name === 'status') {
          return (
            <TableRowCell key={name} className={styles.status}>
              <WorkStatus
                workId={id}
                workFileId={workFileId}
                workEntity="wanted.cutoffUnmet"
              />
            </TableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <ChapterSearchCell
              key={name}
              workId={id}
              seriesId={series.id}
              seriesTitle={series.title}
              volumeNumber={volumeNumber}
              chapterNumber={chapterNumber}
              chapterTitle={title}
              workEntity="wanted.cutoffUnmet"
            />
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default CutoffUnmetRow;
