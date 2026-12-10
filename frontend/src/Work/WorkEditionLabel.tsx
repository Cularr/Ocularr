import React from 'react';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import { icons, kinds, sizes } from 'Helpers/Props';
import Series from 'Series/Series';
import translate from 'Utilities/String/translate';
import getHiddenEditionTooltip from './getHiddenEditionTooltip';
import getHiddenWorkEditions, { HiddenWork } from './getHiddenWorkEditions';

interface WorkEditionLabelProps {
  work: HiddenWork;
  series: Series;
}

function WorkEditionLabel({ work, series }: WorkEditionLabelProps) {
  const editions = getHiddenWorkEditions(series, [work]);

  if (!editions.length) {
    return null;
  }

  return (
    <Label
      kind={kinds.DEFAULT}
      size={sizes.MEDIUM}
      dot={false}
      title={getHiddenEditionTooltip(editions, series.chapterTerm)}
    >
      <Icon name={icons.EDITIONS} size={12} />
      {translate('Hidden')}
    </Label>
  );
}

export default WorkEditionLabel;
