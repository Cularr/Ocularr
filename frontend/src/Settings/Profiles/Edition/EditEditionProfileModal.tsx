import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import EditEditionProfileModalContent, {
  EditEditionProfileModalContentProps,
} from './EditEditionProfileModalContent';

interface EditEditionProfileModalProps
  extends EditEditionProfileModalContentProps {
  isOpen: boolean;
}

function EditEditionProfileModal({
  isOpen,
  onModalClose,
  ...otherProps
}: EditEditionProfileModalProps) {
  return (
    <Modal size={sizes.EXTRA_LARGE} isOpen={isOpen} onModalClose={onModalClose}>
      <EditEditionProfileModalContent
        {...otherProps}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default EditEditionProfileModal;
