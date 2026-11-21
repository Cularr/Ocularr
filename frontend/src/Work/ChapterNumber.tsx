import React from 'react';
import Icon from 'Components/Icon';
import { icons, kinds } from 'Helpers/Props';
import { Order } from 'Series/Series';
import translate from 'Utilities/String/translate';
import formatWorkNumber from './formatWorkNumber';
import getChapterLabel from './getChapterLabel';
import { WorkKind } from './Work';
import styles from './ChapterNumber.module.css';

export interface ChapterNumberProps {
  kind: WorkKind;
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  absoluteNumber?: number;
  ordering?: Order;
  chapterTerm?: string;
  showVolumeNumber?: boolean;
  fallback?: string;
}

function ChapterNumber({
  kind,
  volumeNumber,
  number,
  numberLabel,
  absoluteNumber,
  ordering,
  chapterTerm,
  showVolumeNumber = false,
  fallback,
}: ChapterNumberProps) {
  const isSequentialChapter = ordering === 'sequential' && kind === 'chapter';

  return (
    <span className={styles.chapterNumber}>
      <span>
        {showVolumeNumber || kind === 'volume'
          ? formatWorkNumber(
              { kind, volumeNumber, number, numberLabel },
              true,
              chapterTerm,
              fallback
            )
          : getChapterLabel({ number, numberLabel }) || fallback}
      </span>

      {isSequentialChapter && !absoluteNumber ? (
        <Icon
          titleWrapperClassName={styles.warning}
          name={icons.WARNING}
          kind={kinds.WARNING}
          title={translate('EpisodeMissingAbsoluteNumber')}
        />
      ) : null}
    </span>
  );
}

export default ChapterNumber;
