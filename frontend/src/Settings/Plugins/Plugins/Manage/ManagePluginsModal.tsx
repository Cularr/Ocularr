import React from 'react';
import Modal from 'Components/Modal/Modal';
import ManagePluginsModalContent from './ManagePluginsModalContent';

interface ManagePluginsModalProps {
  isOpen: boolean;
  onModalClose(): void;
}

function ManagePluginsModal(props: ManagePluginsModalProps) {
  const { isOpen, onModalClose } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <ManagePluginsModalContent onModalClose={onModalClose} />
    </Modal>
  );
}

export default ManagePluginsModal;
