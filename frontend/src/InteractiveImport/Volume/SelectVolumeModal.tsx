import React from 'react';
import Modal from 'Components/Modal/Modal';
import { VolumeSelection } from './getVolumeSelection';
import SelectVolumeModalContent from './SelectVolumeModalContent';

interface SelectVolumeModalProps {
  isOpen: boolean;
  modalTitle: string;
  seriesId?: number;
  selectedVolumeNumbers?: number[];
  selectedWorkIds?: number[];
  editionId?: number;
  onVolumesSelect(
    selection: VolumeSelection,
    pick: (editionId?: number) => VolumeSelection
  ): void;
  onModalClose(): void;
}

function SelectVolumeModal(props: SelectVolumeModalProps) {
  const {
    isOpen,
    modalTitle,
    seriesId,
    selectedVolumeNumbers,
    selectedWorkIds,
    editionId,
    onVolumesSelect,
    onModalClose,
  } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectVolumeModalContent
        modalTitle={modalTitle}
        seriesId={seriesId}
        selectedVolumeNumbers={selectedVolumeNumbers}
        selectedWorkIds={selectedWorkIds}
        editionId={editionId}
        onVolumesSelect={onVolumesSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectVolumeModal;
