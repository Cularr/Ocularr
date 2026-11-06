import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import AddPluginSourceModalContent, {
  AddPluginSourceModalContentProps,
} from './AddPluginSourceModalContent';

interface AddPluginSourceModalProps extends AddPluginSourceModalContentProps {
  isOpen: boolean;
}

function AddPluginSourceModal({
  isOpen,
  onModalClose,
  ...otherProps
}: AddPluginSourceModalProps) {
  return (
    <Modal isOpen={isOpen} size={sizes.MEDIUM} onModalClose={onModalClose}>
      <AddPluginSourceModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default AddPluginSourceModal;
