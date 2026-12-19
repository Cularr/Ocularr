import React, { useCallback, useState } from 'react';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import SettingsCard from 'Components/SettingsCard/SettingsCard';
import SettingsCardAction from 'Components/SettingsCard/SettingsCardAction';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import EditEditionProfileModal from './EditEditionProfileModal';
import EditionProfileItemLabel from './EditionProfileItemLabel';
import {
  EditionProfileModel,
  useDeleteEditionProfile,
} from './useEditionProfiles';
import styles from './EditionProfile.module.css';

interface EditionProfileProps extends EditionProfileModel {
  onCloneEditionProfilePress: (id: number) => void;
}

function EditionProfile({
  id,
  name,
  items,
  onCloneEditionProfilePress,
}: EditionProfileProps) {
  const { deleteEditionProfile, isDeleting } = useDeleteEditionProfile(id);

  const [isEditModalOpen, setIsEditModalOpen] = useState(false);
  const [isDeleteModalOpen, setIsDeleteModalOpen] = useState(false);

  const handleEditPress = useCallback(() => {
    setIsEditModalOpen(true);
  }, []);

  const handleEditModalClose = useCallback(() => {
    setIsEditModalOpen(false);
  }, []);

  const handleDeletePress = useCallback(() => {
    setIsEditModalOpen(false);
    setIsDeleteModalOpen(true);
  }, []);

  const handleDeleteModalClose = useCallback(() => {
    setIsDeleteModalOpen(false);
  }, []);

  const handleConfirmDelete = useCallback(() => {
    deleteEditionProfile();
  }, [deleteEditionProfile]);

  const handleClonePress = useCallback(() => {
    onCloneEditionProfilePress(id);
  }, [id, onCloneEditionProfilePress]);

  return (
    <SettingsCard
      name={name}
      aria-label={translate('EditEditionProfileName', { name })}
      actions={
        <SettingsCardAction
          title={translate('CloneProfile')}
          aria-label={translate('CloneProfile')}
          name={icons.CLONE}
          onPress={handleClonePress}
        />
      }
      onPress={handleEditPress}
    >
      <div className={styles.chips}>
        {items.map((item) => (
          <EditionProfileItemLabel key={item.type} {...item} />
        ))}
      </div>

      <EditEditionProfileModal
        id={id}
        isOpen={isEditModalOpen}
        onModalClose={handleEditModalClose}
        onDeleteEditionProfilePress={handleDeletePress}
      />

      <ConfirmModal
        isOpen={isDeleteModalOpen}
        kind={kinds.DANGER}
        title={translate('DeleteEditionProfile')}
        message={translate('DeleteEditionProfileMessageText', { name })}
        confirmLabel={translate('Delete')}
        isSpinning={isDeleting}
        onConfirm={handleConfirmDelete}
        onCancel={handleDeleteModalClose}
      />
    </SettingsCard>
  );
}

export default EditionProfile;
