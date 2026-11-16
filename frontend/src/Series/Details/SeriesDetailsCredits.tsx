import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import styles from './SeriesDetailsCredits.module.css';

export interface Credit {
  label: string;
  values: string[];
}

interface SeriesDetailsCreditsProps {
  credits: Credit[];
}

function SeriesDetailsCredits({ credits }: SeriesDetailsCreditsProps) {
  return (
    <DescriptionList className={styles.descriptionList}>
      {credits
        .filter(({ values }) => values.length)
        .map(({ label, values }) => (
          <DescriptionListItem
            key={label}
            titleClassName={styles.title}
            descriptionClassName={styles.description}
            title={label}
            data={values.map((value) => (
              <div key={value}>{value}</div>
            ))}
          />
        ))}
    </DescriptionList>
  );
}

export default SeriesDetailsCredits;
