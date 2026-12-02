import classNames from 'classnames';
import React, { useCallback, useEffect, useRef } from 'react';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import Language from 'Language/Language';
import { Creator, ExternalLink, SeriesType } from 'Series/Series';
import useExistingSeries from 'Series/useExistingSeries';
import Guid from 'typings/Guid';
import translate from 'Utilities/String/translate';
import ImportSeriesTitle from './ImportSeriesTitle';
import styles from './ImportSeriesSearchResult.module.css';

interface ImportSeriesSearchResultProps {
  id: string;
  foreignSeriesId: Guid;
  title: string;
  year: number;
  publisher?: string;
  originalLanguage?: Language;
  seriesType?: SeriesType;
  creators?: Creator[];
  link?: ExternalLink;
  isHighlighted: boolean;
  onPress: (foreignSeriesId: Guid) => void;
}

function ImportSeriesSearchResult({
  id,
  foreignSeriesId,
  title,
  year,
  publisher,
  originalLanguage,
  seriesType,
  creators,
  link,
  isHighlighted,
  onPress,
}: ImportSeriesSearchResultProps) {
  const existingSeries = useExistingSeries(foreignSeriesId);

  const rowRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (isHighlighted) {
      rowRef.current?.scrollIntoView({ block: 'nearest' });
    }
  }, [isHighlighted]);

  const handlePress = useCallback(() => {
    onPress(foreignSeriesId);
  }, [foreignSeriesId, onPress]);

  return (
    <div
      ref={rowRef}
      className={classNames(
        styles.container,
        isHighlighted ? styles.highlighted : undefined
      )}
      role="row"
      id={id}
      aria-selected={isHighlighted}
    >
      <div className={styles.seriesCell} role="gridcell">
        <Link className={styles.series} onPress={handlePress}>
          <ImportSeriesTitle
            title={title}
            year={year}
            publisher={publisher}
            originalLanguage={originalLanguage}
            seriesType={seriesType}
            creators={creators}
            isExistingSeries={!!existingSeries}
          />
        </Link>
      </div>

      <div className={styles.sourceLinkCell} role="gridcell">
        {link ? (
          <IconButton
            className={styles.sourceLink}
            iconClassName={styles.sourceLinkIcon}
            name={icons.EXTERNAL_LINK}
            size={16}
            to={link.url}
            title={link.name}
            aria-label={translate('ViewSeriesOnSource', {
              title,
              source: link.name,
            })}
          />
        ) : null}
      </div>
    </div>
  );
}

export default ImportSeriesSearchResult;
