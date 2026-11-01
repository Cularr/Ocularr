import React, { useMemo } from 'react';
import Label from 'Components/Label';
import { kinds } from 'Helpers/Props';
import getLastChapterTypeName from './getLastChapterTypeName';
import styles from './LastChapterType.module.css';

interface SeriesStatusCellProps {
  lastChapterType: string;
}

function LastChapterType(props: SeriesStatusCellProps) {
  const { lastChapterType } = props;

  const lastChapterText = useMemo(() => {
    return getLastChapterTypeName(lastChapterType);
  }, [lastChapterType]);

  if (lastChapterType == null || lastChapterText == null) {
    return null;
  }

  return (
    <Label className={styles.label} kind={kinds.INFO}>
      {lastChapterText}
    </Label>
  );
}

export default LastChapterType;
