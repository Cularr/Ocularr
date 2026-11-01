import React, { useMemo } from 'react';
import Icon from 'Components/Icon';
import Label from 'Components/Label';
import StatusIndicator from 'Components/StatusIndicator';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import getChildWorks from 'Work/getChildWorks';
import getSplitProgress from 'Work/getSplitProgress';
import useWorks from 'Work/useWorks';
import Work from 'Work/Work';
import { WorkFile } from 'WorkFile/WorkFile';
import styles from './WorkStatus.module.css';

interface PartialWorkStatusProps {
  work: Pick<
    Work,
    'id' | 'seriesId' | 'expectedSplitTotal' | 'importedSplitParts'
  >;
  hasParts: boolean;
  workFiles: WorkFile[];
}

function PartialWorkStatus({
  work,
  hasParts,
  workFiles,
}: PartialWorkStatusProps) {
  const { data: seriesWorks } = useWorks(
    { seriesId: hasParts ? work.seriesId : undefined },
    { isShared: false }
  );

  const parts = useMemo(() => {
    return getChildWorks(seriesWorks, work.id).filter(
      ({ kind }) => kind === 'partialChapter'
    );
  }, [seriesWorks, work.id]);

  const isParts = parts.length > 0 && !workFiles.length;
  const { imported, total } = isParts
    ? {
        imported: parts.filter(
          ({ fileState }) => fileState === 'direct' || fileState === 'indirect'
        ).length,
        total: parts.length,
      }
    : getSplitProgress(work, workFiles);

  const label = total
    ? translate(
        isParts
          ? 'PartiallyImportedPartialChapters'
          : 'PartiallyImportedSplitFiles',
        { imported, total }
      )
    : translate('PartiallyImported');

  return (
    <StatusIndicator className={styles.center} label={label} title={label}>
      {total ? (
        <Label kind={kinds.WARNING} icon={icons.MISSING}>
          {`${imported} / ${total}`}
        </Label>
      ) : (
        <Icon name={icons.MISSING} kind={kinds.WARNING} />
      )}
    </StatusIndicator>
  );
}

export default PartialWorkStatus;
