import React from 'react';
import Icon from 'Components/Icon';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import { AlternateTitle, Order } from 'Series/Series';
import padNumber from 'Utilities/Number/padNumber';
import filterAlternateTitles from 'Utilities/Series/filterAlternateTitles';
import translate from 'Utilities/String/translate';
import SceneInfo from './SceneInfo';
import styles from './ChapterNumber.module.css';

function getWarningMessage(
  unverifiedSceneNumbering: boolean,
  ordering: Order | undefined,
  absoluteChapterNumber: number | undefined
) {
  const messages = [];

  if (unverifiedSceneNumbering) {
    messages.push(translate('SceneNumberNotVerified'));
  }

  if (ordering === 'sequential' && !absoluteChapterNumber) {
    messages.push(translate('EpisodeMissingAbsoluteNumber'));
  }

  return messages.join('\n');
}

export interface ChapterNumberProps {
  volumeNumber: number;
  chapterNumber: number;
  absoluteChapterNumber?: number;
  sceneVolumeNumber?: number;
  sceneChapterNumber?: number;
  sceneAbsoluteChapterNumber?: number;
  useSceneNumbering?: boolean;
  unverifiedSceneNumbering?: boolean;
  alternateTitles?: AlternateTitle[];
  ordering?: Order;
  showVolumeNumber?: boolean;
}

function ChapterNumber(props: ChapterNumberProps) {
  const {
    volumeNumber,
    chapterNumber,
    absoluteChapterNumber,
    sceneVolumeNumber,
    sceneChapterNumber,
    sceneAbsoluteChapterNumber,
    useSceneNumbering = false,
    unverifiedSceneNumbering = false,
    alternateTitles: seriesAlternateTitles = [],
    ordering,
    showVolumeNumber = false,
  } = props;

  const alternateTitles = filterAlternateTitles(
    seriesAlternateTitles,
    null,
    useSceneNumbering,
    volumeNumber,
    sceneVolumeNumber
  );

  const hasSceneInformation =
    sceneVolumeNumber !== undefined ||
    sceneChapterNumber !== undefined ||
    (ordering === 'sequential' && sceneAbsoluteChapterNumber !== undefined) ||
    !!alternateTitles.length;

  const warningMessage = getWarningMessage(
    unverifiedSceneNumbering,
    ordering,
    absoluteChapterNumber
  );

  return (
    <span className={styles.chapterNumber}>
      {hasSceneInformation ? (
        <Popover
          anchor={
            <span>
              {showVolumeNumber && volumeNumber != null && (
                <>
                  {volumeNumber}
                  <span className={styles.separator}>x</span>
                </>
              )}

              {showVolumeNumber ? padNumber(chapterNumber, 2) : chapterNumber}

              {ordering === 'sequential' && !!absoluteChapterNumber && (
                <span className={styles.absoluteChapterNumber}>
                  ({absoluteChapterNumber})
                </span>
              )}
            </span>
          }
          title={translate('SceneInformation')}
          body={
            <SceneInfo
              volumeNumber={volumeNumber}
              chapterNumber={chapterNumber}
              sceneVolumeNumber={sceneVolumeNumber}
              sceneChapterNumber={sceneChapterNumber}
              sceneAbsoluteChapterNumber={sceneAbsoluteChapterNumber}
              alternateTitles={alternateTitles}
              ordering={ordering}
            />
          }
          position={tooltipPositions.RIGHT}
        />
      ) : (
        <span>
          {showVolumeNumber && volumeNumber != null && (
            <>
              {volumeNumber}
              <span className={styles.separator}>x</span>
            </>
          )}

          {showVolumeNumber ? padNumber(chapterNumber, 2) : chapterNumber}

          {ordering === 'sequential' && !!absoluteChapterNumber && (
            <span className={styles.absoluteChapterNumber}>
              ({absoluteChapterNumber})
            </span>
          )}
        </span>
      )}

      {warningMessage ? (
        <Icon
          titleWrapperClassName={styles.warning}
          name={icons.WARNING}
          kind={kinds.WARNING}
          title={warningMessage}
        />
      ) : null}
    </span>
  );
}

export default ChapterNumber;
