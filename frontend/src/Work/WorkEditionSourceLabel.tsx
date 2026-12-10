import React from 'react';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import { icons, kinds, sizes } from 'Helpers/Props';
import { Size } from 'Helpers/Props/sizes';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import Series from 'Series/Series';
import translate from 'Utilities/String/translate';
import getEditionSource, { EditionWork } from './getEditionSource';
import useWorks from './useWorks';
import styles from './WorkEditionSourceLabel.module.css';

interface WorkEditionSourceLabelProps {
  className?: string;
  size?: Extract<Size, 'medium' | 'large'>;
  isCompact?: boolean;
  work: EditionWork | undefined;
  series: Series;
}

function WorkEditionSourceLabel({
  className,
  size = sizes.MEDIUM,
  isCompact = false,
  work,
  series,
}: WorkEditionSourceLabelProps) {
  const isCandidate =
    work?.kind === 'volume' &&
    work.fileState === 'indirect' &&
    !work.workFileIds.length;

  const { data: works } = useWorks(
    { seriesId: isCandidate ? series.id : undefined },
    { isShared: false }
  );

  const edition = isCandidate
    ? getEditionSource(series, works, work)
    : undefined;

  if (!edition) {
    return null;
  }

  const text = translate('FromAnotherEdition');
  const editionName = getEditionName(edition, series.chapterTerm);

  return (
    <Label
      className={className ?? (isCompact ? undefined : styles.label)}
      kind={kinds.DEFAULT}
      size={size}
      dot={false}
      title={editionName}
      aria-label={text}
    >
      <Icon name={icons.EDITIONS} size={12} />
      {isCompact ? null : <span className={styles.text}>{text}</span>}
    </Label>
  );
}

export default WorkEditionSourceLabel;
