import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import RelativeDateCell from 'Components/Table/Cells/RelativeDateCell';
import ReleaseDateCell from 'Components/Table/Cells/ReleaseDateCell';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import SeriesTitleLink from 'Series/SeriesTitleLink';
import { useSingleSeries } from 'Series/useSeries';
import { SelectStateInputProps } from 'typings/props';
import ChapterSearchCell from 'Work/ChapterSearchCell';
import ChapterTitleLink from 'Work/ChapterTitleLink';
import getWorkTitleFallback from 'Work/getWorkTitleFallback';
import HiddenEditionIcon from 'Work/HiddenEditionIcon';
import VolumeChapterNumber from 'Work/VolumeChapterNumber';
import Work, { WorkCountType, WorkKind } from 'Work/Work';
import WorkStatus from 'Work/WorkStatus';
import styles from './MissingRow.module.css';

interface MissingRowProps {
  id: number;
  seriesId: number;
  kind: WorkKind;
  countType: WorkCountType;
  inEdition: boolean;
  inMonitoredEdition: boolean;
  workFileIds: number[];
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  absoluteNumber?: number;
  releaseDate?: string;
  releaseDateUtc?: string;
  lastSearchTime?: string;
  title?: string;
  columns: Column[];
}

function MissingRow({
  id,
  seriesId,
  kind,
  countType,
  inEdition,
  inMonitoredEdition,
  workFileIds,
  volumeNumber,
  number,
  numberLabel,
  absoluteNumber,
  releaseDate,
  releaseDateUtc,
  lastSearchTime,
  title,
  columns,
}: MissingRowProps) {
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

  if (!series) {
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
                seriesId={series.id}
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
                kind={kind}
                volumeNumber={volumeNumber}
                number={number}
                numberLabel={numberLabel}
                absoluteNumber={absoluteNumber}
                releaseDate={releaseDate}
                ordering={series.ordering}
                chapterTerm={series.chapterTerm}
                fallback={series.title}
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
                workEntity="wanted.missing"
                chapterTitle={title}
                fallback={getWorkTitleFallback(
                  {
                    kind,
                    countType,
                    volumeNumber,
                    number,
                    numberLabel,
                    releaseDate,
                  },
                  series.chapterTerm,
                  series.title
                )}
              />
            </TableRowCell>
          );
        }

        if (name === 'works.releaseDateUtc') {
          return (
            <ReleaseDateCell
              key={name}
              releaseDate={releaseDate}
              releaseDateUtc={releaseDateUtc}
            />
          );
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

        if (name === 'status') {
          return (
            <TableRowCell key={name} className={styles.status}>
              <div className={styles.statusIcons}>
                <span className={styles.hiddenSlot}>
                  <HiddenEditionIcon
                    works={[
                      { id, inEdition, inMonitoredEdition, monitored: true },
                    ]}
                    series={series}
                  />
                </span>
                <WorkStatus
                  workId={id}
                  workFileIds={workFileIds}
                  workEntity="wanted.missing"
                />
              </div>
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
              kind={kind}
              volumeNumber={volumeNumber}
              number={number}
              numberLabel={numberLabel}
              chapterTitle={title}
              workEntity="wanted.missing"
            />
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default MissingRow;
