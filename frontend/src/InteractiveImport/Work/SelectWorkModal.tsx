import React from 'react';
import Modal from 'Components/Modal/Modal';
import SelectWorkModalContent, { SelectedWork } from './SelectWorkModalContent';

interface SelectWorkModalProps {
  isOpen: boolean;
  selectedIds: number[] | string[];
  seriesId?: number;
  volumeNumbers?: number[];
  selectedDetails?: string;
  isSequential: boolean;
  modalTitle: string;
  onWorksSelect(selectedWorks: SelectedWork[]): void;
  onModalClose(): void;
}

function SelectWorkModal(props: SelectWorkModalProps) {
  const {
    isOpen,
    selectedIds,
    seriesId,
    volumeNumbers,
    selectedDetails,
    isSequential,
    modalTitle,
    onWorksSelect,
    onModalClose,
  } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectWorkModalContent
        selectedIds={selectedIds}
        seriesId={seriesId}
        volumeNumbers={volumeNumbers}
        selectedDetails={selectedDetails}
        isSequential={isSequential}
        modalTitle={modalTitle}
        onWorksSelect={onWorksSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectWorkModal;
