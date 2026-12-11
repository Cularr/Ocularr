import React, { useMemo } from 'react';
import ProtocolLabel from 'Activity/Queue/ProtocolLabel';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import Tooltip from 'Components/Tooltip/Tooltip';
import { kinds, tooltipPositions } from 'Helpers/Props';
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
import styles from './InteractiveSearchCard.module.css';

function getScoreKind(score: number) {
  if (score > 0) {
    return kinds.SUCCESS;
  }

  if (score < 0) {
    return kinds.DANGER;
  }

  return kinds.DEFAULT;
}

interface InteractiveSearchCardProps extends Release {
  actions: React.ReactNode;
}

function InteractiveSearchCard(props: InteractiveSearchCardProps) {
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
    <div className={styles.card}>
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
        <div className={styles.group}>
          <WorkQuality
            className={styles.qualityLabel}
            quality={quality}
            showRevision={true}
          />
          <WorkLanguages languages={languages} />

          {customFormatScoreText ? (
            <Tooltip
              className={styles.score}
              anchor={
                <Label kind={getScoreKind(customFormatScore)} dot={false}>
                  {customFormatScoreText}
                </Label>
              }
              tooltip={<ChapterFormats formats={customFormats} />}
              position={tooltipPositions.BOTTOM}
            />
          ) : null}

          <ReleaseStatusIcons
            decision={decision}
            history={history}
            release={release}
          />
        </div>

        <div className={styles.group}>
          <span className={styles.size}>{formatBytes(size)}</span>
          <span className={styles.separator}>·</span>

          <span
            className={styles.age}
            title={formatDateTime(publishDate, longDateFormat, timeFormat, {
              includeSeconds: true,
            })}
          >
            {formatAge(age, ageHours, ageMinutes)}
          </span>

          {protocol === 'torrent' ? (
            <Peers seeders={seeders} leechers={leechers} />
          ) : null}
        </div>

        <div className={styles.source}>
          <ProtocolLabel protocol={protocol} />

          <span className={styles.indexer} title={indexer}>
            {indexer}
          </span>

          <div className={styles.actions}>{actions}</div>
        </div>
      </div>
    </div>
  );
}

export default InteractiveSearchCard;
