import React from 'react';
import Modal from 'Components/Modal/Modal';
import { QualityModel, Revision } from 'Quality/Quality';
import SelectQualityModalContent from './SelectQualityModalContent';

interface SelectQualityModalProps {
  isOpen: boolean;
  qualityId: number;
  proper: boolean;
  real: boolean;
  revision?: Revision;
  modalTitle: string;
  onQualitySelect(quality: QualityModel): void;
  onModalClose(): void;
}

function SelectQualityModal(props: SelectQualityModalProps) {
  const {
    isOpen,
    qualityId,
    proper,
    real,
    revision,
    modalTitle,
    onQualitySelect,
    onModalClose,
  } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectQualityModalContent
        qualityId={qualityId}
        proper={proper}
        real={real}
        revision={revision}
        modalTitle={modalTitle}
        onQualitySelect={onQualitySelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default SelectQualityModal;
