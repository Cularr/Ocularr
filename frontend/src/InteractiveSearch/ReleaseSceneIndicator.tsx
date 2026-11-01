import classNames from 'classnames';
import _ from 'lodash';
import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import Icon from 'Components/Icon';
import Popover from 'Components/Tooltip/Popover';
import { icons, tooltipPositions } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import formatVolumeNumbers from 'Volume/formatVolumeNumbers';
import styles from './ReleaseSceneIndicator.module.css';

function formatReleaseNumber(
  volumeNumbers: number[],
  chapterNumbers: number[] | undefined,
  absoluteChapterNumbers: number[] | undefined
) {
  if (chapterNumbers && chapterNumbers.length) {
    if (chapterNumbers.length > 1) {
      return `${volumeNumbers[0]}x${chapterNumbers[0]}-${
        chapterNumbers[chapterNumbers.length - 1]
      }`;
    }

    return `${volumeNumbers[0]}x${chapterNumbers[0]}`;
  }

  if (absoluteChapterNumbers && absoluteChapterNumbers.length) {
    if (absoluteChapterNumbers.length > 1) {
      return `${absoluteChapterNumbers[0]}-${
        absoluteChapterNumbers[absoluteChapterNumbers.length - 1]
      }`;
    }

    return absoluteChapterNumbers[0];
  }

  if (volumeNumbers.length > 1) {
    return formatVolumeNumbers(volumeNumbers);
  }

  if (volumeNumbers.length === 1) {
    return translate('SeasonNumberToken', { volumeNumber: volumeNumbers[0] });
  }

  return null;
}

interface ReleaseSceneIndicatorProps {
  className: string;
  volumeNumbers: number[];
  chapterNumbers?: number[];
  absoluteChapterNumbers?: number[];
  sceneVolumeNumbers: number[];
  sceneChapterNumbers?: number[];
  sceneAbsoluteChapterNumbers?: number[];
  sceneMapping?: {
    sceneOrigin?: string;
    title?: string;
    comment?: string;
  };
  workRequested: boolean;
  isChronological: boolean;
}

function ReleaseSceneIndicator(props: ReleaseSceneIndicatorProps) {
  const {
    className,
    volumeNumbers,
    chapterNumbers,
    absoluteChapterNumbers,
    sceneVolumeNumbers,
    sceneChapterNumbers,
    sceneAbsoluteChapterNumbers,
    sceneMapping = {},
    workRequested,
    isChronological,
  } = props;

  const { sceneOrigin, title, comment } = sceneMapping;

  if (isChronological) {
    return null;
  }

  let mappingDifferent = !_.isEqual(sceneVolumeNumbers, volumeNumbers);

  if (sceneChapterNumbers !== undefined) {
    mappingDifferent =
      mappingDifferent || !_.isEqual(sceneChapterNumbers, chapterNumbers);
  } else if (sceneAbsoluteChapterNumbers !== undefined) {
    mappingDifferent =
      mappingDifferent ||
      !_.isEqual(sceneAbsoluteChapterNumbers, absoluteChapterNumbers);
  }

  if (!sceneMapping && !mappingDifferent) {
    return null;
  }

  const releaseNumber = formatReleaseNumber(
    sceneVolumeNumbers,
    sceneChapterNumbers,
    sceneAbsoluteChapterNumbers
  );
  const mappedNumber = formatReleaseNumber(
    volumeNumbers,
    chapterNumbers,
    absoluteChapterNumbers
  );
  const messages = [];

  const isMixed = sceneOrigin === 'mixed';
  const isUnknown = sceneOrigin === 'unknown' || sceneOrigin === 'unknown:tvdb';

  let level = styles.levelNone;

  if (isMixed) {
    level = styles.levelMixed;
    messages.push(
      <div key="source">
        {translate('ReleaseSceneIndicatorSourceMessage', {
          message: comment ?? 'Source',
        })}
      </div>
    );
  } else if (isUnknown) {
    level = styles.levelUnknown;
    messages.push(
      <div key="unknown">
        {translate('ReleaseSceneIndicatorUnknownMessage')}
      </div>
    );

    if (sceneOrigin === 'unknown') {
      messages.push(
        <div key="origin">
          {translate('ReleaseSceneIndicatorAssumingScene')}.
        </div>
      );
    } else if (sceneOrigin === 'unknown:tvdb') {
      messages.push(
        <div key="origin">{translate('ReleaseSceneIndicatorAssumingTvdb')}</div>
      );
    }
  } else if (mappingDifferent) {
    level = styles.levelMapped;
  } else if (sceneOrigin) {
    level = styles.levelNormal;
  }

  if (!workRequested) {
    if (!isMixed && !isUnknown) {
      level = styles.levelNotRequested;
    }

    if (mappedNumber) {
      messages.push(
        <div key="not-requested">
          {translate('ReleaseSceneIndicatorMappedNotRequested')}
        </div>
      );
    } else {
      messages.push(
        <div key="unknown-series">
          {translate('ReleaseSceneIndicatorUnknownSeries')}
        </div>
      );
    }
  }

  const table = (
    <DescriptionList className={styles.descriptionList}>
      {comment !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Mapping')}
          data={comment}
        />
      )}

      {title !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Title')}
          data={title}
        />
      )}

      {releaseNumber !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Release')}
          data={releaseNumber ?? 'unknown'}
        />
      )}

      {releaseNumber !== undefined && (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('TheTvdb')}
          data={mappedNumber ?? 'unknown'}
        />
      )}
    </DescriptionList>
  );

  return (
    <Popover
      anchor={
        <div className={classNames(level, styles.container, className)}>
          <Icon name={icons.SCENE_MAPPING} />
        </div>
      }
      title={translate('SceneInfo')}
      body={
        <div>
          {table}
          {(messages.length && (
            <div className={styles.messages}>{messages}</div>
          )) ||
            null}
        </div>
      }
      position={tooltipPositions.RIGHT}
    />
  );
}

export default ReleaseSceneIndicator;
