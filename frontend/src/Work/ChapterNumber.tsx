import React from 'react';
import Icon from 'Components/Icon';
import { icons, kinds } from 'Helpers/Props';
import { Order } from 'Series/Series';
import translate from 'Utilities/String/translate';
import formatWorkNumber from './formatWorkNumber';
import { WorkKind } from './Work';
import styles from './ChapterNumber.module.css';

export interface ChapterNumberProps {
  kind: WorkKind;
  volumeNumber?: number;
  number?: number;
  numberLabel?: string;
  absoluteNumber?: number;
  ordering?: Order;
  showVolumeNumber?: boolean;
}

function ChapterNumber({
  kind,
  volumeNumber,
  number,
  numberLabel,
  absoluteNumber,
  ordering,
  showVolumeNumber = false,
}: ChapterNumberProps) {
  const isSequentialChapter = ordering === 'sequential' && kind === 'chapter';

  return (
    <span className={styles.chapterNumber}>
      <span>
        {formatWorkNumber(
          { kind, volumeNumber, number, numberLabel },
          showVolumeNumber
        )}

        {isSequentialChapter && absoluteNumber ? (
          <span className={styles.absoluteChapterNumber}>
            ({absoluteNumber})
          </span>
        ) : null}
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
