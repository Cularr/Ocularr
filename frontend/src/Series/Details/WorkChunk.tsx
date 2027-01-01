import React, { Fragment, ReactNode } from 'react';
import Column from 'Components/Table/Column';
import Series from 'Series/Series';
import titleStyles from 'Work/ChapterTitleLink.module.css';
import getWorkTitleFallback from 'Work/getWorkTitleFallback';
import LinkedSeriesTitle from 'Work/LinkedSeriesTitle';
import Work from 'Work/Work';
import styles from './SeriesDetailsVolume.module.css';

interface WorkChunkProps {
  chunkRef: (element: HTMLDivElement | null) => void;
  works: Work[];
  series: Series;
  columns: Column[];
  childWorksByParentId: Map<number, Work[]>;
  expandedWorkIds: Set<number>;
  children: ReactNode;
}

function WorkChunk({
  chunkRef,
  works,
  series,
  columns,
  childWorksByParentId,
  expandedWorkIds,
  children,
}: WorkChunkProps) {
  if (children) {
    return (
      <div ref={chunkRef} className={styles.chunk}>
        {children}
      </div>
    );
  }

  const hasTitle = columns.some(
    (column) => column.name === 'title' && column.isVisible
  );

  const renderTitle = (work: Work) => {
    const link = (
      <div className={titleStyles.container}>
        <button type="button" tabIndex={-1} className={titleStyles.link}>
          {work.title ||
            getWorkTitleFallback(work, series.chapterTerm, series.title)}
        </button>
      </div>
    );

    if (!hasTitle) {
      return <div key={work.id} className={styles.chunkTitle} />;
    }

    return (
      <div key={work.id} className={styles.chunkTitle}>
        {series.seriesType === 'magazine' && work.linkedSeries?.length ? (
          <LinkedSeriesTitle linkedSeries={work.linkedSeries}>
            {link}
          </LinkedSeriesTitle>
        ) : (
          link
        )}
      </div>
    );
  };

  return (
    <div ref={chunkRef} className={styles.chunk}>
      <div
        className={hasTitle ? styles.chunkTitles : styles.chunkRows}
        aria-hidden={true}
      >
        {works.map((work) => (
          <Fragment key={work.id}>
            {renderTitle(work)}
            {expandedWorkIds.has(work.id)
              ? childWorksByParentId.get(work.id)?.map(renderTitle)
              : null}
          </Fragment>
        ))}
      </div>
    </div>
  );
}

export default WorkChunk;
