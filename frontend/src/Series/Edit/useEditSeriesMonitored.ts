import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import usePrevious from 'Helpers/Hooks/usePrevious';
import getSeriesMonitored from 'Series/getSeriesMonitored';
import Series from 'Series/Series';
import { useToggleSeriesMonitored } from 'Series/useSeries';
import { InputChanged } from 'typings/inputs';

function useEditSeriesMonitored(
  series: Series,
  collectionId: number | undefined,
  onSaved: () => void
) {
  const initial = useRef({
    selectedCollectionId: series.selectedCollectionId,
    monitored: getSeriesMonitored(series),
    collections: series.collections,
  }).current;
  const [choice, setChoice] = useState<{ id?: number; value: boolean }>();
  const {
    toggleSeriesMonitored,
    isTogglingSeriesMonitored,
    toggleSeriesMonitoredError,
  } = useToggleSeriesMonitored(series.id);
  const wasToggling = usePrevious(isTogglingSeriesMonitored);

  const expected =
    collectionId === initial.selectedCollectionId
      ? initial.monitored
      : initial.monitored ||
        !!initial.collections.find((c) => c.id === collectionId)?.monitored;
  const chosen = choice?.id === collectionId ? choice?.value : undefined;
  const monitored = chosen ?? expected;
  const isMonitoredChanged = chosen !== undefined && chosen !== expected;

  const handleMonitoredChange = useCallback(
    ({ value }: InputChanged) => {
      setChoice({ id: collectionId, value: value as boolean });
    },
    [collectionId]
  );

  const saveMonitored = useMemo(() => {
    if (!isMonitoredChanged || !collectionId) {
      return undefined;
    }

    return () =>
      toggleSeriesMonitored({ monitored, collectionIds: [collectionId] });
  }, [isMonitoredChanged, collectionId, monitored, toggleSeriesMonitored]);

  useEffect(() => {
    if (
      !isTogglingSeriesMonitored &&
      wasToggling &&
      !toggleSeriesMonitoredError
    ) {
      onSaved();
    }
  }, [
    isTogglingSeriesMonitored,
    wasToggling,
    toggleSeriesMonitoredError,
    onSaved,
  ]);

  return {
    monitored,
    isMonitoredChanged,
    isSavingMonitored: isTogglingSeriesMonitored,
    saveMonitoredError: toggleSeriesMonitoredError,
    handleMonitoredChange,
    saveMonitored,
  };
}

export default useEditSeriesMonitored;
