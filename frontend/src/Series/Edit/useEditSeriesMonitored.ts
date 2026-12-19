import { useCallback, useMemo, useState } from 'react';
import Series, { Collection } from 'Series/Series';
import { useToggleSeriesMonitored } from 'Series/useSeries';
import { InputChanged } from 'typings/inputs';
import { ApiError } from 'Utilities/Fetch/fetchJson';

type MonitoredByEdition = Record<number, boolean>;

function getExpectedMonitored(
  collections: Collection[],
  previousId: number | undefined,
  selectedId: number | undefined
): MonitoredByEdition {
  const previous = collections.find((c) => c.id === previousId);
  const othersMonitored = collections.some(
    (c) => c.monitored && c.id !== previousId
  );
  const moves = selectedId !== previousId && previous?.monitored;

  return collections.reduce<MonitoredByEdition>((result, c) => {
    result[c.id] =
      moves && !othersMonitored ? c.id === selectedId : c.monitored;

    return result;
  }, {});
}

function useEditSeriesMonitored(
  series: Series,
  collectionId: number | undefined,
  isEditionProfileChanged: boolean,
  onSaved: () => void
) {
  const [choices, setChoices] = useState<MonitoredByEdition>({});
  const [isSavingMonitored, setIsSavingMonitored] = useState(false);
  const [saveMonitoredError, setSaveMonitoredError] = useState<ApiError | null>(
    null
  );
  const { toggleSeriesMonitoredAsync } = useToggleSeriesMonitored(series.id);

  const { collections, selectedCollectionId } = series;

  const expected = useMemo(
    () => getExpectedMonitored(collections, selectedCollectionId, collectionId),
    [collections, selectedCollectionId, collectionId]
  );

  const editionsMonitored = useMemo(
    () => ({ ...expected, ...choices }),
    [expected, choices]
  );

  const changedIds = useMemo(
    () =>
      collections
        .map(({ id }) => id)
        .filter((id) => editionsMonitored[id] !== expected[id]),
    [collections, editionsMonitored, expected]
  );

  const monitored = collectionId ? !!editionsMonitored[collectionId] : false;
  const isMonitoredChanged = changedIds.length > 0;

  const handleEditionsMonitoredChange = useCallback(
    (ids: number[], monitoredIds: number[]) => {
      setChoices((current) =>
        ids.reduce<MonitoredByEdition>(
          (result, id) => {
            const monitored = monitoredIds.includes(id);

            if (monitored === expected[id]) {
              delete result[id];
            } else {
              result[id] = monitored;
            }

            return result;
          },
          { ...current }
        )
      );
    },
    [expected]
  );

  const handleMonitoredChange = useCallback(
    ({ value }: InputChanged) => {
      if (collectionId) {
        handleEditionsMonitoredChange(
          [collectionId],
          value ? [collectionId] : []
        );
      }
    },
    [collectionId, handleEditionsMonitoredChange]
  );

  const resetEditionsMonitored = useCallback(() => {
    setChoices((current) =>
      selectedCollectionId &&
      selectedCollectionId === collectionId &&
      selectedCollectionId in current
        ? { [selectedCollectionId]: current[selectedCollectionId] }
        : {}
    );
  }, [collectionId, selectedCollectionId]);

  const saveMonitored = useMemo(() => {
    if (!isMonitoredChanged && !isEditionProfileChanged) {
      return undefined;
    }

    return async (updatedSeries: Series) => {
      setIsSavingMonitored(true);
      setSaveMonitoredError(null);

      const shownId = updatedSeries.selectedCollectionId;
      const choice =
        isEditionProfileChanged && shownId
          ? { [shownId]: monitored }
          : editionsMonitored;

      try {
        for (const value of [true, false]) {
          const collectionIds = updatedSeries.collections
            .filter((c) => choice[c.id] === value && c.monitored !== value)
            .map(({ id }) => id);

          if (collectionIds.length) {
            await toggleSeriesMonitoredAsync({
              monitored: value,
              collectionIds,
            });
          }
        }

        onSaved();
      } catch (error) {
        setSaveMonitoredError(error as ApiError);
      } finally {
        setIsSavingMonitored(false);
      }
    };
  }, [
    monitored,
    isMonitoredChanged,
    isEditionProfileChanged,
    editionsMonitored,
    toggleSeriesMonitoredAsync,
    onSaved,
  ]);

  return {
    monitored,
    editionsMonitored,
    isMonitoredChanged,
    isSavingMonitored,
    saveMonitoredError,
    handleMonitoredChange,
    handleEditionsMonitoredChange,
    resetEditionsMonitored,
    saveMonitored,
  };
}

export default useEditSeriesMonitored;
