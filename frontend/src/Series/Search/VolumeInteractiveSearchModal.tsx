import React from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import VolumeInteractiveSearchModalContent, {
  VolumeInteractiveSearchModalContentProps,
} from './VolumeInteractiveSearchModalContent';

interface VolumeInteractiveSearchModalProps
  extends VolumeInteractiveSearchModalContentProps {
  isOpen: boolean;
}

function VolumeInteractiveSearchModal(
  props: VolumeInteractiveSearchModalProps
) {
  const {
    isOpen,
    chapterCount,
    seriesId,
    volumeWorkId,
    volumeNumber,
    workKind,
    onModalClose,
  } = props;

  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      closeOnBackgroundClick={false}
      onModalClose={onModalClose}
    >
      <VolumeInteractiveSearchModalContent
        chapterCount={chapterCount}
        seriesId={seriesId}
        volumeWorkId={volumeWorkId}
        volumeNumber={volumeNumber}
        workKind={workKind}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default VolumeInteractiveSearchModal;
