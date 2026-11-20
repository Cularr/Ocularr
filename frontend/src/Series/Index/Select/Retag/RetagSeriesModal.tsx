import React from 'react';
import Modal from 'Components/Modal/Modal';
import RetagSeriesModalContent, {
  RetagSeriesModalContentProps,
} from './RetagSeriesModalContent';

interface RetagSeriesModalProps extends RetagSeriesModalContentProps {
  isOpen: boolean;
}

function RetagSeriesModal({
  isOpen,
  onModalClose,
  ...otherProps
}: RetagSeriesModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <RetagSeriesModalContent {...otherProps} onModalClose={onModalClose} />
    </Modal>
  );
}

export default RetagSeriesModal;
