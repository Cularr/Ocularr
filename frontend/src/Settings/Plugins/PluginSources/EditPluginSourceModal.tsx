import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import EditPluginSourceModalContent, {
  EditPluginSourceModalContentProps,
} from './EditPluginSourceModalContent';

interface EditPluginSourceModalProps extends EditPluginSourceModalContentProps {
  isOpen: boolean;
}

function EditPluginSourceModal({
  isOpen,
  onModalClose,
  ...otherProps
}: EditPluginSourceModalProps) {
  return (
    <Modal size={sizes.MEDIUM} isOpen={isOpen} onModalClose={onModalClose}>
      <EditPluginSourceModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default EditPluginSourceModal;
