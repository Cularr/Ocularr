import React from 'react';
import Popover from 'Components/Tooltip/Popover';
import Series from 'Series/Series';
import translate from 'Utilities/String/translate';
import ChapterTitleLink from 'Work/ChapterTitleLink';
import formatWorkNumber from 'Work/formatWorkNumber';
import getWorkTitleFallback from 'Work/getWorkTitleFallback';
import Work from 'Work/Work';
import styles from './ChapterTitleCellContent.module.css';

interface ChapterTitleCellContentProps {
  works: Work[];
  isMultiVolume: boolean;
  series?: Series;
}

export default function ChapterTitleCellContent({
  works,
  isMultiVolume,
  series,
}: ChapterTitleCellContentProps) {
  if (works.length === 0 || !series) {
    return '-';
  }

  if (works.length === 1) {
    const work = works[0];

    return (
      <ChapterTitleLink
        workId={work.id}
        seriesId={series.id}
        chapterTitle={work.title}
        fallback={getWorkTitleFallback(work, series.chapterTerm, series.title)}
        workEntity="works"
      />
    );
  }

  return (
    <Popover
      anchor={
        <span className={styles.multiple}>{translate('MultipleEpisodes')}</span>
      }
      title={translate('EpisodeTitles')}
      body={
        <>
          {works.map((work) => {
            return (
              <div key={work.id} className={styles.row}>
                <div className={styles.chapterNumber}>
                  {formatWorkNumber(
                    work,
                    isMultiVolume,
                    series.chapterTerm,
                    series.title
                  )}
                </div>

                <ChapterTitleLink
                  workId={work.id}
                  seriesId={series.id}
                  chapterTitle={work.title}
                  fallback={getWorkTitleFallback(
                    work,
                    series.chapterTerm,
                    series.title
                  )}
                  workEntity="works"
                />
              </div>
            );
          })}
        </>
      }
      position="right"
    />
  );
}
