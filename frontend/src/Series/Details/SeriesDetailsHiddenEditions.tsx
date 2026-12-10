import React, { useCallback, useEffect, useMemo, useState } from 'react';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import Tooltip from 'Components/Tooltip/Tooltip';
import { icons, kinds, sizes, tooltipPositions } from 'Helpers/Props';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import Series from 'Series/Series';
import { useSaveSeries, useToggleSeriesMonitored } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import Work from 'Work/Work';
import getHiddenEditions, {
  getMonitoredHiddenEditionIds,
  HiddenEdition,
} from './getHiddenEditions';
import styles from './SeriesDetailsHiddenEditions.module.css';

interface HiddenEditionRowProps extends HiddenEdition {
  chapterTerm?: string;
  isSaving: boolean;
  onSelect: (collectionId: number) => void;
  onToggle: (collectionId: number, monitored: boolean) => void;
}

function HiddenEditionRow({
  collection,
  have,
  total,
  chapterTerm,
  isSaving,
  onSelect,
  onToggle,
}: HiddenEditionRowProps) {
  const { id, monitored } = collection;

  const handleSelectPress = useCallback(() => {
    onSelect(id);
  }, [id, onSelect]);

  const handleTogglePress = useCallback(() => {
    onToggle(id, !monitored);
  }, [id, monitored, onToggle]);

  return (
    <div className={styles.collection}>
      <div className={styles.info}>
        <Link
          className={styles.name}
          isDisabled={isSaving}
          onPress={handleSelectPress}
        >
          {getEditionName(collection, chapterTerm)}
        </Link>

        <span className={styles.counts}>{`${have}/${total}`}</span>
      </div>

      <Link
        className={styles.monitoredToggle}
        isDisabled={isSaving}
        aria-pressed={monitored}
        onPress={handleTogglePress}
      >
        <Label icon={icons.MONITORED} iconFilled={monitored} interactive={true}>
          {monitored ? translate('Monitored') : translate('Unmonitored')}
        </Label>
      </Link>
    </div>
  );
}

function mergeIds(ids: number[], otherIds: number[]) {
  return [...new Set([...ids, ...otherIds])];
}

interface SeriesDetailsHiddenEditionsProps {
  className: string;
  series: Series;
  works: readonly Work[];
  chapterTerm?: string;
}

function HiddenEditions({
  className,
  series,
  works,
  chapterTerm,
}: SeriesDetailsHiddenEditionsProps) {
  const { collections, selectedCollectionId } = series;
  const [openIds, setOpenIds] = useState<number[] | null>(null);

  const { saveSeries, isSaving } = useSaveSeries();
  const { toggleSeriesMonitored, isTogglingSeriesMonitored } =
    useToggleSeriesMonitored(series.id);

  const monitoredIds = useMemo(
    () => getMonitoredHiddenEditionIds(collections, selectedCollectionId),
    [collections, selectedCollectionId]
  );

  const hiddenEditions = useMemo(
    () =>
      getHiddenEditions(
        collections,
        openIds ? mergeIds(openIds, monitoredIds) : monitoredIds,
        works,
        selectedCollectionId
      ),
    [collections, openIds, monitoredIds, works, selectedCollectionId]
  );

  useEffect(() => {
    setOpenIds((ids) => (ids ? mergeIds(ids, monitoredIds) : ids));
  }, [monitoredIds]);

  useEffect(() => {
    if (openIds && !hiddenEditions.length) {
      setOpenIds(null);
    }
  }, [openIds, hiddenEditions]);

  const handleOpenChange = useCallback(
    (isOpen: boolean) => {
      setOpenIds((ids) => (isOpen ? ids ?? monitoredIds : null));
    },
    [monitoredIds]
  );

  const handleSelect = useCallback(
    (collectionId: number) => {
      saveSeries({ ...series, selectedCollectionId: collectionId });
    },
    [series, saveSeries]
  );

  const handleToggle = useCallback(
    (collectionId: number, monitored: boolean) => {
      toggleSeriesMonitored({ monitored, collectionIds: [collectionId] });
    },
    [toggleSeriesMonitored]
  );

  if (!hiddenEditions.length) {
    return null;
  }

  return (
    <Tooltip
      anchor={
        <Label
          className={className}
          size={sizes.LARGE}
          icon={icons.EDITIONS}
          interactive={true}
        >
          {translate('Hidden')}
        </Label>
      }
      contentRole="dialog"
      tooltip={
        <div className={styles.hiddenEditions}>
          {hiddenEditions.map((hiddenEdition) => (
            <HiddenEditionRow
              key={hiddenEdition.collection.id}
              {...hiddenEdition}
              chapterTerm={chapterTerm}
              isSaving={isSaving || isTogglingSeriesMonitored}
              onSelect={handleSelect}
              onToggle={handleToggle}
            />
          ))}
        </div>
      }
      kind={kinds.DEFAULT}
      position={tooltipPositions.BOTTOM}
      onOpenChange={handleOpenChange}
    />
  );
}

function SeriesDetailsHiddenEditions(props: SeriesDetailsHiddenEditionsProps) {
  return <HiddenEditions key={props.series.id} {...props} />;
}

export default SeriesDetailsHiddenEditions;
