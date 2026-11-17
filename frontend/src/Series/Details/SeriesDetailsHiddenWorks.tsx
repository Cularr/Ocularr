import { QueryKey } from '@tanstack/react-query';
import React, { useCallback } from 'react';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import translate from 'Utilities/String/translate';
import { useToggleWorksMonitored } from 'Work/useWork';
import { WorkKind } from 'Work/Work';
import { getWorkTerm } from 'Work/workTerms';
import {
  HiddenMonitoredEntry,
  WorkKindCounts,
} from './getHiddenMonitoredWorks';
import styles from './SeriesDetailsHiddenWorks.module.css';

function formatCounts(counts: WorkKindCounts, chapterTerm?: string) {
  return Object.entries(counts)
    .map(([kind, count]) => {
      const term = getWorkTerm(
        kind === 'unknown' ? 'chapter' : (kind as WorkKind),
        chapterTerm
      );

      return translate('WorkKindCount', {
        count,
        kind: term.pluralLowercase(),
      });
    })
    .join(', ');
}

interface HiddenWorksRowProps extends HiddenMonitoredEntry {
  chapterTerm?: string;
  isToggling: boolean;
  onUnmonitor: (workIds: number[]) => void;
}

function HiddenWorksRow({
  collection,
  workIds,
  counts,
  chapterTerm,
  isToggling,
  onUnmonitor,
}: HiddenWorksRowProps) {
  const handlePress = useCallback(() => {
    onUnmonitor(workIds);
  }, [workIds, onUnmonitor]);

  return (
    <div className={styles.collection}>
      <div className={styles.info}>
        <span className={styles.name}>
          {collection
            ? getEditionName(collection, chapterTerm)
            : translate('Other')}
        </span>

        <span className={styles.counts}>
          {formatCounts(counts, chapterTerm)}
        </span>
      </div>

      <Link
        className={styles.monitoredToggle}
        isDisabled={isToggling}
        title={translate('UnmonitorHiddenWorks')}
        onPress={handlePress}
      >
        <Label icon={icons.MONITORED} iconFilled={true} interactive={true}>
          {translate('Monitored')}
        </Label>
      </Link>
    </div>
  );
}

interface SeriesDetailsHiddenWorksProps {
  seriesId: number;
  entries: HiddenMonitoredEntry[];
  chapterTerm?: string;
  worksQueryKey: QueryKey;
}

function SeriesDetailsHiddenWorks({
  seriesId,
  entries,
  chapterTerm,
  worksQueryKey,
}: SeriesDetailsHiddenWorksProps) {
  const { toggleWorksMonitored, isToggling } =
    useToggleWorksMonitored(worksQueryKey);

  const handleUnmonitor = useCallback(
    (workIds: number[]) => {
      toggleWorksMonitored({
        seriesId,
        workIds,
        monitored: false,
        includeBoundWorks: false,
      });
    },
    [seriesId, toggleWorksMonitored]
  );

  return (
    <div className={styles.hiddenWorks}>
      <div className={styles.title}>
        {translate('HiddenMonitoredWorksHelpText')}
      </div>

      {entries.map((entry) => (
        <HiddenWorksRow
          key={entry.collection?.id ?? 'other'}
          {...entry}
          chapterTerm={chapterTerm}
          isToggling={isToggling}
          onUnmonitor={handleUnmonitor}
        />
      ))}
    </div>
  );
}

export default SeriesDetailsHiddenWorks;
