import React from 'react';
import Label from 'Components/Label';
import { icons, sizes } from 'Helpers/Props';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import { getSelectedEdition } from 'Series/getSeriesMonitored';
import Series from 'Series/Series';
import translate from 'Utilities/String/translate';

interface SeriesDetailsEditionLabelProps {
  className: string;
  series: Series;
  chapterTerm?: string;
}

function SeriesDetailsEditionLabel({
  className,
  series,
  chapterTerm,
}: SeriesDetailsEditionLabelProps) {
  const edition = getSelectedEdition(series);

  if (!edition) {
    return null;
  }

  return (
    <Label
      className={className}
      title={translate('Edition')}
      size={sizes.LARGE}
      icon={icons.VOLUME_TYPE}
    >
      {getEditionName(edition, chapterTerm)}
    </Label>
  );
}

export default SeriesDetailsEditionLabel;
