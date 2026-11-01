import React from 'react';
import Modal from 'Components/Modal/Modal';
import SelectVolumeModalContent from './SelectVolumeModalContent';

interface SelectVolumeModalProps {
  isOpen: boolean;
  modalTitle: string;
  seriesId?: number;
  selectedVolumeNumbers?: number[];
  onVolumeSelect?(volumeNumber: number): void;
  onVolumesSelect?(volumeNumbers: number[]): void;
  onModalClose(): void;
}

function SelectVolumeModal(props: SelectVolumeModalProps) {
  const {
    isOpen,
    modalTitle,
    seriesId,
    selectedVolumeNumbers,
    onVolumeSelect,
    onVolumesSelect,
    onModalClose,
  } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectVolumeModalContent
        modalTitle={modalTitle}
        seriesId={seriesId}
        selectedVolumeNumbers={selectedVolumeNumbers}
        onVolumeSelect={onVolumeSelect}
        onVolumesSelect={onVolumesSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectVolumeModal;
