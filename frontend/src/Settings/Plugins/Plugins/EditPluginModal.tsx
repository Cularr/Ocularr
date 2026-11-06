import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import EditPluginModalContent, {
  EditPluginModalContentProps,
} from './EditPluginModalContent';

interface EditPluginModalProps extends EditPluginModalContentProps {
  isOpen: boolean;
}

function EditPluginModal({
  isOpen,
  onModalClose,
  ...otherProps
}: EditPluginModalProps) {
  return (
    <Modal size={sizes.MEDIUM} isOpen={isOpen} onModalClose={onModalClose}>
      <EditPluginModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default EditPluginModal;
