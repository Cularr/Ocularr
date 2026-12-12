import React, { useCallback, useMemo, useState } from 'react';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import { useSingleSeries } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import formatWorkNumber from 'Work/formatWorkNumber';
import { getYearVolumeIds } from 'Work/getChildWorks';
import getEffectiveNumber from 'Work/getEffectiveNumber';
import useWorks from 'Work/useWorks';
import Work from 'Work/Work';
import getVolumeSelection, {
  getVolumeFallbackLabel,
  VolumeSelection,
} from './getVolumeSelection';
import SelectVolumeRow from './SelectVolumeRow';

interface VolumeGroup {
  key: string;
  volume: Work;
  workIds: number[];
}

function getGroupKey(volume: Work) {
  const number = getEffectiveNumber(volume);

  return number === undefined
    ? volume.numberLabel || volume.title || `${volume.id}`
    : `${number}`;
}

interface SelectVolumeModalContentProps {
  seriesId?: number;
  modalTitle: string;
  selectedVolumeNumbers?: number[];
  selectedWorkIds?: number[];
  editionId?: number;
  onVolumesSelect(
    selection: VolumeSelection,
    pick: (editionId?: number) => VolumeSelection
  ): void;
  onModalClose(): void;
}

function SelectVolumeModalContent(props: SelectVolumeModalContentProps) {
  const {
    seriesId,
    modalTitle,
    selectedVolumeNumbers = [],
    selectedWorkIds = [],
    editionId,
    onVolumesSelect,
    onModalClose,
  } = props;
  const series = useSingleSeries(seriesId);
  const { data: works } = useWorks({ seriesId }, { isShared: false });

  const groups = useMemo(() => {
    const yearVolumeIds = getYearVolumeIds(works);
    const result = new Map<string, VolumeGroup>();

    works
      .filter(({ id, kind }) => kind === 'volume' && !yearVolumeIds.has(id))
      .forEach((volume) => {
        const key = getGroupKey(volume);
        const group = result.get(key);
        const isPreferred = series?.collections.some(
          ({ id, workIds }) =>
            id === (editionId ?? series.selectedCollectionId) &&
            workIds.includes(volume.id)
        );

        if (!group) {
          result.set(key, { key, volume, workIds: [volume.id] });
          return;
        }

        group.workIds.push(volume.id);
        group.volume = isPreferred ? volume : group.volume;
      });

    return [...result.values()].sort(
      (a, b) => (b.volume.number ?? -Infinity) - (a.volume.number ?? -Infinity)
    );
  }, [works, series, editionId]);

  const [changed, setChanged] = useState<string[]>();

  const initial = useMemo(
    () =>
      groups
        .filter(
          ({ volume, workIds }) =>
            workIds.some((id) => selectedWorkIds.includes(id)) ||
            selectedVolumeNumbers.includes(getEffectiveNumber(volume) ?? NaN)
        )
        .map(({ key }) => key),
    [groups, selectedWorkIds, selectedVolumeNumbers]
  );

  const selected = changed ?? initial;

  const handleVolumePress = useCallback(
    (key: string) => {
      setChanged(
        selected.includes(key)
          ? selected.filter((s) => s !== key)
          : [...selected, key]
      );
    },
    [selected]
  );

  const handleVolumesSelectPress = useCallback(() => {
    if (!series) {
      return;
    }

    const volumes = groups
      .filter(({ key }) => selected.includes(key))
      .map(({ volume }) => volume)
      .reverse();

    onVolumesSelect(
      getVolumeSelection(series, works, volumes, editionId),
      (itemEditionId) =>
        getVolumeSelection(series, works, volumes, itemEditionId)
    );
  }, [series, works, groups, selected, editionId, onVolumesSelect]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('SelectVolumesModalTitle', { modalTitle })}
      </ModalHeader>

      <ModalBody>
        {groups.map(({ key, volume }) => {
          return (
            <SelectVolumeRow
              key={key}
              volumeKey={key}
              label={formatWorkNumber(
                volume,
                true,
                undefined,
                getVolumeFallbackLabel(series, volume)
              )}
              isSelected={selected.includes(key)}
              onVolumeSelect={handleVolumePress}
            />
          );
        })}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <Button
          kind={kinds.SUCCESS}
          isDisabled={!selected.length}
          onPress={handleVolumesSelectPress}
        >
          {translate('SelectVolumes')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default SelectVolumeModalContent;
