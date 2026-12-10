import React from 'react';
import Label from 'Components/Label';
import { kinds, sizes } from 'Helpers/Props';
import Series from 'Series/Series';
import formatBytes from 'Utilities/Number/formatBytes';
import Work from 'Work/Work';
import WorkEditionSourceLabel from 'Work/WorkEditionSourceLabel';

interface VolumeStatsLabelsProps {
  className: string;
  series: Series;
  volumeWork?: Work;
  sizeOnDisk: number;
}

function VolumeStatsLabels({
  className,
  series,
  volumeWork,
  sizeOnDisk,
}: VolumeStatsLabelsProps) {
  return (
    <>
      {sizeOnDisk ? (
        <Label className={className} kind={kinds.DEFAULT} size={sizes.LARGE}>
          {formatBytes(sizeOnDisk)}
        </Label>
      ) : null}

      <WorkEditionSourceLabel
        className={className}
        size={sizes.LARGE}
        isCompact={true}
        work={volumeWork}
        series={series}
      />
    </>
  );
}

export default VolumeStatsLabels;
