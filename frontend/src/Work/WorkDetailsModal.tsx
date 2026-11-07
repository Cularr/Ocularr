import React, { useCallback, useState } from 'react';
import Modal from 'Components/Modal/Modal';
import { sizes } from 'Helpers/Props';
import { WorkEntity } from 'Work/useWork';
import WorkDetailsTab from 'Work/WorkDetailsTab';
import WorkDetailsModalContent from './WorkDetailsModalContent';

interface WorkDetailsModalProps {
  isOpen: boolean;
  workId: number;
  workEntity: WorkEntity;
  seriesId: number;
  chapterTitle?: string;
  isSaving?: boolean;
  selectedTab?: WorkDetailsTab;
  startInteractiveSearch?: boolean;
  onModalClose(): void;
}

function WorkDetailsModal(props: WorkDetailsModalProps) {
  const { selectedTab, isOpen, onModalClose, ...otherProps } = props;

  const [closeOnBackgroundClick, setCloseOnBackgroundClick] = useState(
    selectedTab !== 'search'
  );

  const handleTabChange = useCallback(
    (isSearch: boolean) => {
      setCloseOnBackgroundClick(!isSearch);
    },
    [setCloseOnBackgroundClick]
  );

  return (
    <Modal
      isOpen={isOpen}
      size={sizes.EXTRA_EXTRA_LARGE}
      closeOnBackgroundClick={closeOnBackgroundClick}
      onModalClose={onModalClose}
    >
      <WorkDetailsModalContent
        {...otherProps}
        selectedTab={selectedTab}
        onTabChange={handleTabChange}
        onModalClose={onModalClose}
      />
    </Modal>
  );
}

export default WorkDetailsModal;
