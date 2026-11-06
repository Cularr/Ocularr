import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import AddPluginModalContent, {
  AddPluginModalContentProps,
} from './AddPluginModalContent';

interface AddPluginModalProps extends AddPluginModalContentProps {
  isOpen: boolean;
}

function AddPluginModal({
  isOpen,
  onPluginSelect,
  onModalClose,
}: AddPluginModalProps) {
  return (
    <Modal isOpen={isOpen} size={sizes.MEDIUM} onModalClose={onModalClose}>
      <AddPluginModalContent
        onPluginSelect={onPluginSelect}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default AddPluginModal;
