import React from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import Language from 'Language/Language';
import { Creator, SeriesType } from 'Series/Series';
import { SERIES_TYPE_LABELS } from 'Series/seriesTypeLabels';
import {
  formatCreatorNames,
  getMainCreatorNames,
} from 'Utilities/Series/getCreatorNames';
import translate from 'Utilities/String/translate';
import styles from './ImportSeriesTitle.module.css';

interface ImportSeriesTitleProps {
  title: string;
  year: number;
  publisher?: string;
  originalLanguage?: Language;
  seriesType?: SeriesType;
  creators?: Creator[];
  isExistingSeries: boolean;
}

function ImportSeriesTitle({
  title,
  year,
  publisher,
  originalLanguage,
  seriesType,
  creators = [],
  isExistingSeries,
}: ImportSeriesTitleProps) {
  const creatorNames = getMainCreatorNames(creators);
  const seriesTypeLabel = seriesType ? SERIES_TYPE_LABELS[seriesType] : null;

  const details = [
    originalLanguage && originalLanguage.id > 0 ? originalLanguage.name : null,
    seriesTypeLabel ? translate(seriesTypeLabel) : null,
    formatCreatorNames(creatorNames),
  ].filter(Boolean);

  return (
    <div className={styles.container}>
      <div className={styles.titleContainer}>
        <div className={styles.title}>{title}</div>

        {year > 0 && !title.includes(String(year)) ? (
          <span className={styles.year}>({year})</span>
        ) : null}

        {publisher ? <Label dot={false}>{publisher}</Label> : null}

        {isExistingSeries ? (
          <Label kind={kinds.WARNING}>{translate('Existing')}</Label>
        ) : null}
      </div>

      {details.length ? (
        <div className={styles.details} title={creatorNames.join(', ')}>
          {details.join(' · ')}
        </div>
      ) : null}
    </div>
  );
}

export default ImportSeriesTitle;
