import React, { useMemo } from 'react';
import ProtocolLabel from 'Activity/Queue/ProtocolLabel';
import Link from 'Components/Link/Link';
import Tooltip from 'Components/Tooltip/Tooltip';
import { tooltipPositions } from 'Helpers/Props';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatAge from 'Utilities/Number/formatAge';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import ChapterFormats from 'Work/ChapterFormats';
import WorkLanguages from 'Work/WorkLanguages';
import WorkQuality from 'Work/WorkQuality';
import Peers from './Peers';
import ReleaseSceneIndicator from './ReleaseSceneIndicator';
import ReleaseStatusIcons from './ReleaseStatusIcons';
import ReleaseTitle from './ReleaseTitle';
import { Release } from './useReleases';
import styles from './InteractiveSearchReleaseRow.module.css';

interface InteractiveSearchReleaseRowProps extends Release {
  actions: React.ReactNode;
}

function InteractiveSearchReleaseRow(props: InteractiveSearchReleaseRowProps) {
  const {
    decision,
    history,
    parsedInfo,
    release,
    languages,
    customFormatScore,
    customFormats,
    mappedChapterNumbers,
    mappedAbsoluteChapterNumbers,
    mappedWorkInfo,
    workRequested,
    actions,
  } = props;

  const {
    absoluteChapterNumbers,
    chapterNumbers,
    packChapterNumbers,
    isChronological,
    isChapterPart,
    chapterPart,
    chapterPartTotal,
    volumeNumbers,
    quality,
  } = parsedInfo;

  const {
    age,
    ageHours,
    ageMinutes,
    publishDate,
    title,
    infoUrl,
    indexer,
    size,
    seeders,
    leechers,
    protocol,
  } = release;

  const { longDateFormat, timeFormat } = useUiSettingsValues();

  const customFormatScoreText = formatCustomFormatScore(
    customFormatScore,
    customFormats.length
  );

  const mappedVolumeNumbers = useMemo(() => {
    return [
      ...new Set(
        mappedWorkInfo
          .map((e) => e.volumeNumber)
          .filter((n): n is number => n != null)
      ),
    ].sort((a, b) => a - b);
  }, [mappedWorkInfo]);

  return (
    <div className={styles.row}>
      <div className={styles.release}>
        <div className={styles.title}>
          <Link to={infoUrl}>
            <ReleaseTitle title={title} />
          </Link>
          <ReleaseSceneIndicator
            className={styles.sceneMapping}
            volumeNumbers={mappedVolumeNumbers}
            chapterNumbers={mappedChapterNumbers}
            absoluteChapterNumbers={mappedAbsoluteChapterNumbers}
            sceneVolumeNumbers={volumeNumbers}
            sceneChapterNumbers={chapterNumbers}
            sceneAbsoluteChapterNumbers={absoluteChapterNumbers}
            packChapterNumbers={packChapterNumbers}
            isChapterPart={isChapterPart}
            chapterPart={chapterPart}
            chapterPartTotal={chapterPartTotal}
            workRequested={workRequested}
            isChronological={isChronological}
          />
        </div>

        <div className={styles.details}>
          <WorkLanguages languages={languages} />
          <ProtocolLabel protocol={protocol} />
          <span className={styles.indexer} title={indexer}>
            {indexer}
          </span>

          <ReleaseStatusIcons
            decision={decision}
            history={history}
            release={release}
          />
        </div>
      </div>

      <div
        className={styles.age}
        title={formatDateTime(publishDate, longDateFormat, timeFormat, {
          includeSeconds: true,
        })}
      >
        {formatAge(age, ageHours, ageMinutes)}
      </div>

      <div className={styles.size}>{formatBytes(size)}</div>

      <div className={styles.peers}>
        {protocol === 'torrent' ? (
          <Peers seeders={seeders} leechers={leechers} />
        ) : null}
      </div>

      <div className={styles.quality}>
        <WorkQuality
          className={styles.qualityLabel}
          quality={quality}
          showRevision={true}
        />
      </div>

      <div className={styles.score}>
        {customFormatScoreText ? (
          <Tooltip
            anchor={customFormatScoreText}
            tooltip={<ChapterFormats formats={customFormats} />}
            position={tooltipPositions.BOTTOM}
          />
        ) : null}
      </div>

      <div className={styles.actions}>{actions}</div>
    </div>
  );
}

export default InteractiveSearchReleaseRow;
