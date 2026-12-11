import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import AddSeries from 'AddSeries/AddSeries';
import { useAppDimension } from 'App/appStore';
import HeartRating from 'Components/HeartRating';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import Markdown from 'Components/Markdown/Markdown';
import MetadataAttribution from 'Components/MetadataAttribution';
import { icons } from 'Helpers/Props';
import { useLanguageById } from 'Language/useLanguages';
import { Statistics } from 'Series/Series';
import SeriesGenres from 'Series/SeriesGenres';
import SeriesPoster from 'Series/SeriesPoster';
import { SERIES_TYPE_LABELS } from 'Series/seriesTypeLabels';
import useExistingSeries from 'Series/useExistingSeries';
import { useMetadataSourceSettingsValues } from 'Settings/MetadataSource/useMetadataSourceSettings';
import getPublisher from 'Utilities/Series/getPublisher';
import getSeriesPath from 'Utilities/Series/getSeriesPath';
import translate from 'Utilities/String/translate';
import AddNewSeriesModal from './AddNewSeriesModal';
import SeriesCredits from './SeriesCredits';
import styles from './AddNewSeriesSearchResult.module.css';

function getStatusChip(status: string) {
  switch (status) {
    case 'ongoing':
      return { dot: styles.chipDotReleasing, label: translate('Ongoing') };
    case 'upcoming':
      return { dot: styles.chipDotUpcoming, label: translate('Upcoming') };
    case 'hiatus':
      return { dot: styles.chipDotHiatus, label: translate('Hiatus') };
    case 'completed':
      return { dot: styles.chipDotEnded, label: translate('Completed') };
    case 'cancelled':
      return { dot: styles.chipDotFinished, label: translate('Cancelled') };
    case 'deleted':
      return { dot: styles.chipDotFinished, label: translate('Deleted') };
    default:
      return null;
  }
}

interface AddNewSeriesSearchResultProps {
  series: AddSeries;
}

function AddNewSeriesSearchResult({ series }: AddNewSeriesSearchResultProps) {
  const {
    foreignSeriesId,
    title: lookupTitle,
    mainTitle,
    mainOverview,
    year,
    originalLanguage,
    seriesType,
    creators,
    externalLinks = [],
    genres = [],
    status,
    statistics = {} as Statistics,
    ratings,
    overview: lookupOverview,
    ordering,
    translations,
    images,
    isExcluded,
  } = series;

  const { preferredMetadataLanguage } = useMetadataSourceSettingsValues();
  const language = useLanguageById(preferredMetadataLanguage);
  const existingSeries = useExistingSeries(foreignSeriesId);
  const isSmallScreen = useAppDimension('isSmallScreen');
  const [isNewAddSeriesModalOpen, setIsNewAddSeriesModalOpen] = useState(false);

  const volumeCount = statistics.volumeCount;
  const translation = translations.find((t) => t.language.id === language?.id);
  const title = translation?.title ?? mainTitle ?? lookupTitle;
  const overview = translation?.overview ?? mainOverview ?? lookupOverview;
  const link = externalLinks.find((l) => l.url);
  const publisher = getPublisher(series, language);
  const seriesTypeLabel = SERIES_TYPE_LABELS[seriesType];

  const handlePress = useCallback(() => {
    setIsNewAddSeriesModalOpen(true);
  }, []);

  const handleAddSeriesModalClose = useCallback(() => {
    setIsNewAddSeriesModalOpen(false);
  }, []);

  const handleExternalLinkPress = useCallback((event: React.SyntheticEvent) => {
    event.stopPropagation();
  }, []);

  const linkProps = existingSeries
    ? { to: getSeriesPath(existingSeries) }
    : { onPress: handlePress };
  let volumes = translate('OneVolume');

  if (volumeCount > 1) {
    volumes = translate('CountVolumes', { count: volumeCount });
  }

  const statusChip = getStatusChip(status);

  return (
    <div
      className={classNames(
        styles.searchResult,
        isExcluded && styles.searchResultExcluded
      )}
    >
      <Link
        className={styles.underlay}
        aria-label={
          existingSeries ? title : translate('AddSeriesWithTitle', { title })
        }
        {...linkProps}
      />

      <div className={styles.overlay}>
        {isSmallScreen ? null : (
          <SeriesPoster
            className={styles.poster}
            images={images}
            size={250}
            overflow={true}
            lazy={false}
            title={title}
          />
        )}

        <div className={styles.content}>
          <div className={styles.titleRow}>
            <div className={styles.titleContainer}>
              <div className={styles.title}>
                {title}

                {!title.includes(String(year)) && year ? (
                  <span className={styles.year}>({year})</span>
                ) : null}
              </div>
            </div>

            <div className={styles.icons}>
              {existingSeries ? (
                <Icon
                  className={styles.alreadyExistsIcon}
                  name={icons.CHECK_CIRCLE}
                  size={24}
                  title={translate('AlreadyInYourLibrary')}
                />
              ) : null}

              {isExcluded ? (
                <Icon
                  className={styles.excludedIcon}
                  name={icons.DANGER}
                  size={24}
                  title={translate('SeriesInImportListExclusions')}
                />
              ) : null}

              {link ? (
                <Link
                  className={styles.externalLink}
                  to={link.url}
                  aria-label={translate('ViewSeriesOnSource', {
                    title,
                    source: link.name,
                  })}
                  title={link.name}
                  onPress={handleExternalLinkPress}
                >
                  <Icon
                    name={icons.EXTERNAL_LINK}
                    size={16}
                    aria-hidden={true}
                  />
                </Link>
              ) : null}
            </div>
          </div>

          <div className={styles.chips}>
            {ratings.votes > 0 ? (
              <span className={styles.chip}>
                <HeartRating
                  rating={ratings.value}
                  votes={ratings.votes}
                  iconSize={11}
                />
              </span>
            ) : null}

            {statusChip ? (
              <span className={styles.chip}>
                <span className={classNames(styles.chipDot, statusChip.dot)} />
                {statusChip.label}
              </span>
            ) : null}

            {seriesTypeLabel ? (
              <span className={styles.chip}>{translate(seriesTypeLabel)}</span>
            ) : null}

            {originalLanguage?.name ? (
              <span className={styles.chip}>{originalLanguage.name}</span>
            ) : null}

            {genres.length > 0 ? (
              <span className={styles.chip}>
                <SeriesGenres className={styles.genres} genres={genres} />
              </span>
            ) : null}

            {volumeCount > 0 ? (
              <span className={styles.chip}>{volumes}</span>
            ) : null}
          </div>

          <SeriesCredits creators={creators} publisher={publisher} />

          <Markdown className={styles.overview} data={overview} />

          <MetadataAttribution />
        </div>
      </div>

      <AddNewSeriesModal
        isOpen={isNewAddSeriesModalOpen && !existingSeries}
        series={series}
        initialOrdering={ordering}
        onModalClose={handleAddSeriesModalClose}
      />
    </div>
  );
}

export default AddNewSeriesSearchResult;
