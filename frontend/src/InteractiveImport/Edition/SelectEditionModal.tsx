import React from 'react';
import Modal from 'Components/Modal/Modal';
import SelectEditionModalContent, {
  SelectEditionModalContentProps,
} from './SelectEditionModalContent';

interface SelectEditionModalProps extends SelectEditionModalContentProps {
  isOpen: boolean;
}

function SelectEditionModal({
  isOpen,
  onModalClose,
  ...otherProps
}: SelectEditionModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <SelectEditionModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default SelectEditionModal;
