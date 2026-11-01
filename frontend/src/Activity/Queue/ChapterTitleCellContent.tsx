import React from 'react';
import Popover from 'Components/Tooltip/Popover';
import Series from 'Series/Series';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import ChapterTitleLink from 'Work/ChapterTitleLink';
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
                  {isMultiVolume
                    ? `${work.volumeNumber}x${padNumber(work.chapterNumber, 2)}`
                    : work.chapterNumber}
                </div>

                <ChapterTitleLink
                  workId={work.id}
                  seriesId={series.id}
                  chapterTitle={work.title}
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
