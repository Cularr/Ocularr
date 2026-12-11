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

function formatChapterRange(chapterNumbers: number[]) {
  if (chapterNumbers.length > 1) {
    return `${chapterNumbers[0]}-${chapterNumbers[chapterNumbers.length - 1]}`;
  }

  return `${chapterNumbers[0]}`;
}

function formatReleaseNumber(
  volumeNumbers: number[],
  chapterNumbers: number[] | undefined,
  absoluteChapterNumbers: number[] | undefined
) {
  if (chapterNumbers && chapterNumbers.length) {
    const chapter = translate('WorkNumberChapter', {
      chapterNumber: formatChapterRange(chapterNumbers),
    });

    if (volumeNumbers.length === 1) {
      return `${translate('WorkNumberVolume', {
        volumeNumber: volumeNumbers[0],
      })} ${chapter}`;
    }

    return chapter;
  }

  if (absoluteChapterNumbers && absoluteChapterNumbers.length) {
    return translate('WorkNumberChapter', {
      chapterNumber: formatChapterRange(absoluteChapterNumbers),
    });
  }

  if (volumeNumbers.length) {
    return formatVolumeNumbers(volumeNumbers);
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
  packChapterNumbers: number[];
  isChapterPart: boolean;
  chapterPart?: number;
  chapterPartTotal?: number;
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
    packChapterNumbers,
    isChapterPart,
    chapterPart,
    chapterPartTotal,
    workRequested,
    isChronological,
  } = props;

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

  const hasPackChapters = packChapterNumbers.length > 0;

  if (
    !mappingDifferent &&
    workRequested &&
    !hasPackChapters &&
    !isChapterPart
  ) {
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

  let level = mappingDifferent ? styles.levelMapped : styles.levelNormal;

  if (!workRequested) {
    level = styles.levelNotRequested;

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
          title={translate('Library')}
          data={mappedNumber ?? 'unknown'}
        />
      )}

      {hasPackChapters ? (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('PackChapters')}
          data={formatChapterRange(packChapterNumbers)}
        />
      ) : null}

      {isChapterPart && chapterPart ? (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('ChapterPart')}
          data={
            chapterPartTotal
              ? `${chapterPart}/${chapterPartTotal}`
              : chapterPart
          }
        />
      ) : null}
    </DescriptionList>
  );

  return (
    <Popover
      anchor={
        <div className={classNames(level, styles.container, className)}>
          <Icon name={icons.SCENE_MAPPING} />
        </div>
      }
      title={translate('Numbering')}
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
