import React, { memo, MutableRefObject, useCallback } from 'react';
import IconButton from 'Components/Link/IconButton';
import Column from 'Components/Table/Column';
import { icons } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import getToggledRange from 'Utilities/Table/getToggledRange';
import formatWorkNumber from 'Work/formatWorkNumber';
import { getQueryKey, useToggleWorksMonitored } from 'Work/useWork';
import { useSortedWorks } from 'Work/useWorks';
import Work from 'Work/Work';
import { getWorkTerm } from 'Work/workTerms';
import WorkRow from './WorkRow';
import styles from './WorkRowGroup.module.css';

interface WorkRowGroupProps extends Work {
  columns: Column[];
  sizerColumns?: string[];
  childWorks: Work[];
  isExpanded: boolean;
  isSaving?: boolean;
  lastToggledChildWorks: MutableRefObject<Map<number, number>>;
  onExpandPress: (workId: number) => void;
  onMonitorWorkPress: (
    workId: number,
    value: boolean,
    { shiftKey }: { shiftKey: boolean }
  ) => void;
}

function WorkRowGroup({
  childWorks,
  isExpanded,
  lastToggledChildWorks,
  onExpandPress,
  ...props
}: WorkRowGroupProps) {
  const { id, seriesId, columns } = props;
  const { ordering, chapterTerm } = useSingleSeries(seriesId)!;
  const items = useSortedWorks(
    childWorks,
    childWorks.some((work) => work.kind === 'partialChapter')
      ? 'hierarchical'
      : ordering
  );

  const { toggleWorksMonitored, isToggling, togglingWorkIds } =
    useToggleWorksMonitored(getQueryKey('works')!);

  const handleExpandPress = useCallback(() => {
    onExpandPress(id);
  }, [id, onExpandPress]);

  const handleMonitorChildPress = useCallback(
    (workId: number, value: boolean, { shiftKey }: { shiftKey: boolean }) => {
      const lastToggled = lastToggledChildWorks.current.get(id);
      const workIds = new Set([workId]);

      if (
        shiftKey &&
        lastToggled &&
        items.some(({ id }) => id === lastToggled)
      ) {
        const { lower, upper } = getToggledRange(items, workId, lastToggled);

        for (let i = lower; i < upper; i++) {
          workIds.add(items[i].id);
        }
      }

      lastToggledChildWorks.current.set(id, workId);

      toggleWorksMonitored({
        seriesId,
        workIds: Array.from(workIds),
        monitored: value,
      });
    },
    [id, seriesId, items, lastToggledChildWorks, toggleWorksMonitored]
  );

  const openLabel = items.length
    ? translate(
        isExpanded ? 'HideEpisodesForSeason' : 'ShowEpisodesForSeason',
        {
          kind: getWorkTerm(items[0].kind, chapterTerm).pluralLowercase(),
          volume: formatWorkNumber(props, false, chapterTerm),
        }
      )
    : '';

  return (
    <>
      <WorkRow
        {...props}
        isClosedParent={!isExpanded && items.length > 0}
        numberAction={
          items.length ? (
            <IconButton
              className={styles.toggle}
              name={isExpanded ? icons.COLLAPSE : icons.EXPAND}
              title={openLabel}
              aria-label={openLabel}
              onPress={handleExpandPress}
            />
          ) : null
        }
        onExpandPress={handleExpandPress}
      />

      {isExpanded
        ? items.map((item, index) => {
            return (
              <WorkRow
                key={item.id}
                columns={columns}
                {...item}
                isChild={true}
                isFirstChild={index === 0}
                isLastChild={index === items.length - 1}
                isSaving={isToggling && togglingWorkIds.includes(item.id)}
                onExpandPress={handleExpandPress}
                onMonitorWorkPress={handleMonitorChildPress}
              />
            );
          })
        : null}
    </>
  );
}

export default memo(WorkRowGroup);
