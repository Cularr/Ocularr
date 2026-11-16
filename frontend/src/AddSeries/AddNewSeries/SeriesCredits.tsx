import React from 'react';
import { Creator } from 'Series/Series';
import getCreatorNames, {
  formatCreatorNames,
} from 'Utilities/Series/getCreatorNames';
import translate from 'Utilities/String/translate';
import styles from './SeriesCredits.module.css';

interface SeriesCreditsProps {
  creators?: Creator[];
  publisher?: string;
}

function SeriesCredits({ creators = [], publisher }: SeriesCreditsProps) {
  const story = getCreatorNames(creators, 'story');
  const art = getCreatorNames(creators, 'art');

  if (!story.length && !art.length && !publisher) {
    return null;
  }

  return (
    <div className={styles.credits}>
      {story.length ? (
        <span title={story.join(', ')}>
          <span className={styles.label}>{translate('Story')}:</span>{' '}
          {formatCreatorNames(story)}
        </span>
      ) : null}

      {art.length ? (
        <span title={art.join(', ')}>
          <span className={styles.label}>{translate('Art')}:</span>{' '}
          {formatCreatorNames(art)}
        </span>
      ) : null}

      {publisher ? (
        <span>
          <span className={styles.label}>{translate('Publisher')}:</span>{' '}
          {publisher}
        </span>
      ) : null}
    </div>
  );
}

export default SeriesCredits;
