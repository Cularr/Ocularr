import React from 'react';
import Modal from 'Components/Modal/Modal';
import ManagePluginsEditModalContent from './ManagePluginsEditModalContent';

interface ManagePluginsEditModalProps {
  isOpen: boolean;
  pluginIds: number[];
  onSavePress(payload: object): void;
  onModalClose(): void;
}

function ManagePluginsEditModal(props: ManagePluginsEditModalProps) {
  const { isOpen, pluginIds, onSavePress, onModalClose } = props;

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <ManagePluginsEditModalContent
        pluginIds={pluginIds}
        onSavePress={onSavePress}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default ManagePluginsEditModal;
