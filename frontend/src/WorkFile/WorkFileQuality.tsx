import React from 'react';
import Label from 'Components/Label';
import translate from 'Utilities/String/translate';
import WorkQuality from 'Work/WorkQuality';
import { useWorkFile } from './WorkFileProvider';

interface WorkFileQualityProps {
  workFileId: number | undefined;
}

function WorkFileQuality({ workFileId }: WorkFileQualityProps) {
  const workFile = useWorkFile(workFileId);

  if (!workFile?.quality) {
    return <Label>{translate('Unknown')}</Label>;
  }

  return <WorkQuality quality={workFile.quality} />;
}

export default WorkFileQuality;
