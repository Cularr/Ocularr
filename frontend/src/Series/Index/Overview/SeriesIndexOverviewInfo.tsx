import classNames from 'classnames';
import React, { forwardRef, ReactNode } from 'react';
import EditionProfileName from 'Settings/Profiles/Edition/EditionProfileName';
import { QualityProfileModel } from 'Settings/Profiles/Quality/useQualityProfiles';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import { useTagList } from 'Tags/useTags';
import sortByProp from 'Utilities/Array/sortByProp';
import formatDateTime from 'Utilities/Date/formatDateTime';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import HiddenEditionsIcon from '../HiddenEditionsIcon';
import styles from './SeriesIndexOverviewInfo.module.css';

interface SeriesIndexOverviewInfoProps {
  showPublisher: boolean;
  showMonitored: boolean;
  showQualityProfile: boolean;
  showPreviousReleasing: boolean;
  showAdded: boolean;
  showVolumeCount: boolean;
  showPath: boolean;
  showSizeOnDisk: boolean;
  showTags: boolean;
  monitoredLabel: string;
  hiddenEditionsMonitored?: number;
  nextReleasing?: string;
  publisher?: string;
  qualityProfile?: QualityProfileModel;
  editionProfileId: number;
  previousReleasing?: string;
  added?: string;
  volumeCount: number;
  path: string;
  sizeOnDisk?: number;
  tags: number[];
  sortKey: string;
}

const SeriesIndexOverviewInfo = forwardRef<
  HTMLDivElement,
  SeriesIndexOverviewInfoProps
>((props, ref) => {
  const {
    showPublisher,
    showMonitored,
    showQualityProfile,
    showPreviousReleasing,
    showAdded,
    showVolumeCount,
    showPath,
    showSizeOnDisk,
    showTags,
    monitoredLabel,
    hiddenEditionsMonitored,
    nextReleasing,
    publisher,
    qualityProfile,
    editionProfileId,
    previousReleasing,
    added,
    volumeCount,
    path,
    sizeOnDisk = 0,
    tags,
    sortKey,
  } = props;

  const uiSettings = useUiSettingsValues();
  const { shortDateFormat, showRelativeDates, longDateFormat, timeFormat } =
    uiSettings;
  const tagList = useTagList();

  const chips: ReactNode[] = [];

  if (nextReleasing) {
    chips.push(
      <span
        key="nextReleasing"
        className={classNames(styles.chip, styles.chipReleasing)}
        title={formatDateTime(nextReleasing, longDateFormat, timeFormat)}
      >
        {getRelativeDate({
          date: nextReleasing,
          shortDateFormat,
          showRelativeDates,
          timeFormat,
          timeForToday: true,
        })}
      </span>
    );
  }

  if (publisher && (showPublisher || sortKey === 'publishers')) {
    chips.push(
      <span key="publisher" className={styles.chip}>
        {publisher}
      </span>
    );
  }

  const showMonitoredChip = showMonitored || sortKey === 'monitored';

  if (showMonitoredChip) {
    chips.push(
      <span key="monitored" className={styles.chip}>
        <HiddenEditionsIcon count={hiddenEditionsMonitored} />
        {monitoredLabel}
      </span>
    );
  }

  if (
    qualityProfile?.name &&
    (showQualityProfile || sortKey === 'qualityProfileId')
  ) {
    chips.push(
      <span key="qualityProfile" className={styles.chip}>
        {qualityProfile.name}
      </span>
    );
  }

  if (sortKey === 'editionProfileId') {
    chips.push(
      <span key="editionProfile" className={styles.chip}>
        <EditionProfileName editionProfileId={editionProfileId} />
      </span>
    );
  }

  if (
    previousReleasing &&
    (showPreviousReleasing || sortKey === 'previousReleasing')
  ) {
    chips.push(
      <span
        key="previousReleasing"
        className={styles.chip}
        title={formatDateTime(previousReleasing, longDateFormat, timeFormat)}
      >
        <span className={styles.dateLabel}>{translate('Released')}</span>
        {getRelativeDate({
          date: previousReleasing,
          shortDateFormat,
          showRelativeDates,
          timeFormat,
          timeForToday: true,
        })}
      </span>
    );
  }

  if (added && (showAdded || sortKey === 'added')) {
    chips.push(
      <span
        key="added"
        className={styles.chip}
        title={formatDateTime(added, longDateFormat, timeFormat)}
      >
        <span className={styles.dateLabel}>{translate('Added')}</span>
        {getRelativeDate({
          date: added,
          shortDateFormat,
          showRelativeDates,
          timeFormat,
          timeForToday: true,
        })}
      </span>
    );
  }

  if (showVolumeCount || sortKey === 'volumeCount') {
    let volumes = translate('OneVolume');

    if (volumeCount === 0) {
      volumes = translate('NoVolumes');
    } else if (volumeCount > 1) {
      volumes = translate('CountVolumes', { count: volumeCount });
    }

    chips.push(
      <span key="volumeCount" className={styles.chip}>
        {volumes}
      </span>
    );
  }

  if (sizeOnDisk > 0 && (showSizeOnDisk || sortKey === 'sizeOnDisk')) {
    chips.push(
      <span key="sizeOnDisk" className={styles.chip}>
        {formatBytes(sizeOnDisk)}
      </span>
    );
  }

  if (showTags && tags.length > 0) {
    tags
      .map((id) => tagList.find((tag) => tag.id === id))
      .filter((tag): tag is NonNullable<typeof tag> => !!tag)
      .sort(sortByProp('label'))
      .forEach((tag) => {
        chips.push(
          <span
            key={`tag-${tag.id}`}
            className={classNames(styles.chip, styles.chipTag)}
          >
            {tag.label}
          </span>
        );
      });
  }

  if (path && (showPath || sortKey === 'path')) {
    chips.push(
      <span key="path" className={styles.chipPath}>
        {path}
      </span>
    );
  }

  if (chips.length === 0) {
    return null;
  }

  return (
    <div ref={ref} className={styles.chipStrip}>
      {chips}
    </div>
  );
});

export default SeriesIndexOverviewInfo;
