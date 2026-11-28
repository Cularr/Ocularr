import React from 'react';
import HeartRating from 'Components/HeartRating';
import useCountryName from 'Internationalization/useCountryName';
import Language from 'Language/Language';
import SeriesIndexTags from 'Series/Index/SeriesIndexTags';
import { Ratings } from 'Series/Series';
import { QualityProfileModel } from 'Settings/Profiles/Quality/useQualityProfiles';
import formatDateTime from 'Utilities/Date/formatDateTime';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './SeriesIndexPosterInfo.module.css';

interface SeriesIndexPosterInfoProps {
  originalCountry?: string;
  originalLanguage?: Language;
  publisher?: string;
  showQualityProfile: boolean;
  qualityProfile?: QualityProfileModel;
  previousReleasing?: string;
  added?: string;
  volumeCount: number;
  path: string;
  sizeOnDisk?: number;
  ratings: Ratings;
  tags: number[];
  sortKey: string;
  showRelativeDates: boolean;
  shortDateFormat: string;
  longDateFormat: string;
  timeFormat: string;
  showTags: boolean;
}

function SeriesIndexPosterInfo(props: SeriesIndexPosterInfoProps) {
  const {
    originalCountry,
    originalLanguage,
    publisher,
    qualityProfile,
    showQualityProfile,
    previousReleasing,
    added,
    volumeCount,
    path,
    sizeOnDisk = 0,
    ratings,
    tags,
    sortKey,
    showRelativeDates,
    shortDateFormat,
    longDateFormat,
    timeFormat,
    showTags,
  } = props;

  const originalCountryName = useCountryName(originalCountry);

  if (sortKey === 'publishers' && publisher) {
    return (
      <div className={styles.info} title={translate('Publisher')}>
        {publisher}
      </div>
    );
  }

  if (sortKey === 'originalCountry' && !!originalCountryName) {
    return (
      <div className={styles.info} title={translate('OriginalCountry')}>
        {originalCountryName}
      </div>
    );
  }

  if (sortKey === 'originalLanguage' && !!originalLanguage?.name) {
    return (
      <div className={styles.info} title={translate('OriginalLanguage')}>
        {originalLanguage.name}
      </div>
    );
  }

  if (
    sortKey === 'qualityProfileId' &&
    !showQualityProfile &&
    !!qualityProfile?.name
  ) {
    return (
      <div className={styles.info} title={translate('QualityProfile')}>
        {qualityProfile.name}
      </div>
    );
  }

  if (sortKey === 'previousReleasing' && previousReleasing) {
    return (
      <div
        className={styles.info}
        title={`${translate('PreviousRelease')}: ${formatDateTime(
          previousReleasing,
          longDateFormat,
          timeFormat
        )}`}
      >
        {getRelativeDate({
          date: previousReleasing,
          shortDateFormat,
          showRelativeDates,
          timeFormat,
          timeForToday: true,
        })}
      </div>
    );
  }

  if (sortKey === 'added' && added) {
    const addedDate = getRelativeDate({
      date: added,
      shortDateFormat,
      showRelativeDates,
      timeFormat,
      timeForToday: false,
    });

    return (
      <div
        className={styles.info}
        title={formatDateTime(added, longDateFormat, timeFormat)}
      >
        {translate('Added')}: {addedDate}
      </div>
    );
  }

  if (sortKey === 'volumeCount') {
    let volumes = translate('OneVolume');

    if (volumeCount === 0) {
      volumes = translate('NoVolumes');
    } else if (volumeCount > 1) {
      volumes = translate('CountVolumes', { count: volumeCount });
    }

    return <div className={styles.info}>{volumes}</div>;
  }

  if (!showTags && sortKey === 'tags' && tags.length) {
    return (
      <div className={styles.tags}>
        <SeriesIndexTags tags={tags} />
      </div>
    );
  }

  if (sortKey === 'path') {
    return (
      <div className={styles.info} title={translate('Path')}>
        {path}
      </div>
    );
  }

  if (sortKey === 'sizeOnDisk') {
    return (
      <div className={styles.info} title={translate('SizeOnDisk')}>
        {formatBytes(sizeOnDisk)}
      </div>
    );
  }

  if (sortKey === 'ratings' && ratings.value) {
    return (
      <div className={styles.info} title={translate('Rating')}>
        <HeartRating rating={ratings.value} votes={ratings.votes} />
      </div>
    );
  }

  return null;
}

export default SeriesIndexPosterInfo;
