import { uniqBy } from 'lodash';
import React from 'react';
import Label from 'Components/Label';
import { QualityModel } from 'Quality/Quality';
import translate from 'Utilities/String/translate';
import WorkQuality from 'Work/WorkQuality';
import { useWorkFilesById } from './WorkFileProvider';

function getQualityKey({ quality, revision }: QualityModel) {
  return `${quality.id}-${revision.version}-${revision.real}-${revision.isRepack}`;
}

interface WorkFileQualityProps {
  workFileIds: number[];
}

function WorkFileQuality({ workFileIds }: WorkFileQualityProps) {
  const workFiles = useWorkFilesById(workFileIds);

  const qualities = uniqBy(
    workFiles.map(({ quality }) => quality),
    getQualityKey
  );

  if (!qualities.length) {
    return <Label>{translate('Unknown')}</Label>;
  }

  return (
    <>
      {qualities.map((quality) => (
        <WorkQuality key={getQualityKey(quality)} quality={quality} />
      ))}
    </>
  );
}

export default WorkFileQuality;
