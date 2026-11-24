import React from 'react';
import Modal from 'Components/Modal/Modal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalHeader from 'Components/Modal/ModalHeader';
import styles from './ImportSeriesCard.module.css';

interface ImportSeriesFileListModalProps {
  isOpen: boolean;
  title: string;
  files: string[];
  onModalClose: () => void;
}

function ImportSeriesFileListModal({
  isOpen,
  title,
  files,
  onModalClose,
}: ImportSeriesFileListModalProps) {
  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>{title}</ModalHeader>

        <ModalBody>
          <ul className={styles.fileList}>
            {files.map((file) => (
              <li key={file}>{file}</li>
            ))}
          </ul>
        </ModalBody>
      </ModalContent>
    </Modal>
  );
}

export default ImportSeriesFileListModal;
