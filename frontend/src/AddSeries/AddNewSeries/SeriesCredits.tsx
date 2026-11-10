import React from 'react';
import Language from 'Language/Language';
import Series, { Creator } from 'Series/Series';
import translate from 'Utilities/String/translate';
import styles from './SeriesCredits.module.css';

interface SeriesCreditsProps {
  creators?: Creator[];
  publisher?: string;
}

export function getPublisher(
  { originalPublisher, englishPublisher }: Series,
  language?: Language
) {
  if (language?.id === 1 && englishPublisher) {
    return englishPublisher;
  }

  return originalPublisher;
}

function getNames(creators: Creator[], role: 'story' | 'art') {
  return creators
    .filter((c) => c.roles.includes(role) || c.roles.includes('storyAndArt'))
    .map((c) => c.name)
    .join(', ');
}

function SeriesCredits({ creators = [], publisher }: SeriesCreditsProps) {
  const story = getNames(creators, 'story');
  const art = getNames(creators, 'art');

  if (!story && !art && !publisher) {
    return null;
  }

  return (
    <div className={styles.credits}>
      {story ? (
        <span>
          <span className={styles.label}>{translate('Story')}:</span> {story}
        </span>
      ) : null}

      {art ? (
        <span>
          <span className={styles.label}>{translate('Art')}:</span> {art}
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
