import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import RetagPreviewModalContent, {
  RetagPreviewModalContentProps,
} from './RetagPreviewModalContent';

interface RetagPreviewModalProps extends RetagPreviewModalContentProps {
  isOpen: boolean;
  onModalClose: () => void;
}

function RetagPreviewModal({
  isOpen,
  onModalClose,
  ...otherProps
}: RetagPreviewModalProps) {
  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      onModalClose={onModalClose}
    >
      {isOpen ? (
        <RetagPreviewModalContent {...otherProps} onModalClose={onModalClose} />
      ) : null}
    </Modal>
  );
}

export default RetagPreviewModal;
