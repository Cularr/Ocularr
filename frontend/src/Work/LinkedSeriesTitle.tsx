import React, { ReactNode } from 'react';
import SeriesTitleLink from 'Series/SeriesTitleLink';
import { LinkedSeries } from './Work';
import styles from './LinkedSeriesTitle.module.css';

interface LinkedSeriesTitleProps {
  linkedSeries: LinkedSeries[];
  children: ReactNode;
}

function LinkedSeriesTitle({ linkedSeries, children }: LinkedSeriesTitleProps) {
  return (
    <div className={styles.container}>
      {linkedSeries.map(({ seriesId, title, titleSlug }, index) => (
        <React.Fragment key={seriesId}>
          {index > 0 ? ', ' : null}
          <SeriesTitleLink
            className={styles.link}
            seriesId={seriesId}
            title={title}
            titleSlug={titleSlug}
          />
        </React.Fragment>
      ))}

      <span className={styles.separator}>–</span>

      {children}
    </div>
  );
}

export default LinkedSeriesTitle;
