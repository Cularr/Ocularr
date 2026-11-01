import classNames from 'classnames';
import React, { useCallback, useEffect, useRef } from 'react';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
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
  network?: string;
  isHighlighted: boolean;
  onPress: (foreignSeriesId: Guid) => void;
}

function ImportSeriesSearchResult({
  id,
  foreignSeriesId,
  title,
  year,
  network,
  isHighlighted,
  onPress,
}: ImportSeriesSearchResultProps) {
  const isExistingSeries = useExistingSeries(foreignSeriesId);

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
            network={network}
            isExistingSeries={isExistingSeries}
          />
        </Link>
      </div>

      <div className={styles.tvdbLinkCell} role="gridcell">
        <IconButton
          className={styles.tvdbLink}
          iconClassName={styles.tvdbLinkIcon}
          name={icons.EXTERNAL_LINK}
          size={16}
          to={`https://www.thetvdb.com/?tab=series&id=${foreignSeriesId}`}
          title={translate('ViewSeriesOnTvdb', { title })}
          aria-label={translate('ViewSeriesOnTvdb', { title })}
        />
      </div>
    </div>
  );
}

export default ImportSeriesSearchResult;
