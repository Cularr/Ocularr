import React, { useCallback, useMemo, useState } from 'react';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import { Volume } from 'Series/Series';
import { useSingleSeries } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import SelectVolumeRow from './SelectVolumeRow';

interface SelectVolumeModalContentProps {
  seriesId?: number;
  modalTitle: string;
  selectedVolumeNumbers?: number[];
  onVolumeSelect?(volumeNumber: number): void;
  onVolumesSelect?(volumeNumbers: number[]): void;
  onModalClose(): void;
}

function SelectVolumeModalContent(props: SelectVolumeModalContentProps) {
  const {
    seriesId,
    modalTitle,
    selectedVolumeNumbers = [],
    onVolumeSelect,
    onVolumesSelect,
    onModalClose,
  } = props;
  const series = useSingleSeries(seriesId);
  const [selected, setSelected] = useState(selectedVolumeNumbers);
  const volumes = useMemo<Volume[]>(() => {
    return series?.volumes.slice(0).reverse() || [];
  }, [series]);

  const handleVolumePress = useCallback(
    (volumeNumber: number) => {
      if (!onVolumesSelect) {
        onVolumeSelect?.(volumeNumber);
        return;
      }

      setSelected((current) =>
        current.includes(volumeNumber)
          ? current.filter((s) => s !== volumeNumber)
          : [...current, volumeNumber]
      );
    },
    [onVolumeSelect, onVolumesSelect]
  );

  const handleVolumesSelectPress = useCallback(() => {
    onVolumesSelect?.([...selected].sort((a, b) => a - b));
  }, [selected, onVolumesSelect]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate(
          onVolumesSelect
            ? 'SelectSeasonsModalTitle'
            : 'SelectSeasonModalTitle',
          { modalTitle }
        )}
      </ModalHeader>

      <ModalBody>
        {volumes.map((item) => {
          return (
            <SelectVolumeRow
              key={item.volumeNumber}
              volumeNumber={item.volumeNumber}
              isSelected={
                onVolumesSelect
                  ? selected.includes(item.volumeNumber)
                  : undefined
              }
              onVolumeSelect={handleVolumePress}
            />
          );
        })}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        {onVolumesSelect ? (
          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selected.length}
            onPress={handleVolumesSelectPress}
          >
            {translate('SelectSeasons')}
          </Button>
        ) : null}
      </ModalFooter>
    </ModalContent>
  );
}

export default SelectVolumeModalContent;
