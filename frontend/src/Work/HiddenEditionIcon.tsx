import React from 'react';
import Icon from 'Components/Icon';
import { icons } from 'Helpers/Props';
import Series from 'Series/Series';
import getHiddenEditionTooltip from './getHiddenEditionTooltip';
import getHiddenWorkEditions, { HiddenWork } from './getHiddenWorkEditions';
import styles from './HiddenEditionIcon.module.css';

interface HiddenEditionIconProps {
  titleWrapperClassName?: string;
  works: HiddenWork[];
  series: Series;
}

function HiddenEditionIcon({
  titleWrapperClassName = styles.wrapper,
  works,
  series,
}: HiddenEditionIconProps) {
  const editions = getHiddenWorkEditions(series, works);

  if (!editions.length) {
    return null;
  }

  return (
    <Icon
      titleWrapperClassName={titleWrapperClassName}
      name={icons.EDITIONS}
      title={getHiddenEditionTooltip(editions, series.chapterTerm)}
    />
  );
}

export default HiddenEditionIcon;
