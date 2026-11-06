import React, { useCallback, useState } from 'react';
import Label from 'Components/Label';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import SettingsCard from 'Components/SettingsCard/SettingsCard';
import settingsCardStyles from 'Components/SettingsCard/SettingsCard.module.css';
import SettingsCardStatus from 'Components/SettingsCard/SettingsCardStatus';
import { kinds, sizes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import { PluginModel, useDeletePlugin } from '../usePlugins';
import EditPluginModal from './EditPluginModal';
import getPluginStateLabel from './getPluginStateLabel';

function Plugin({
  id,
  name,
  state,
  installedVersion,
  pendingVersion,
  pendingRemoval,
  availableVersion,
  updateAvailable,
  updateError,
  rollbackReason,
  autoUpdate,
  sourceName,
  unknownSource,
}: PluginModel) {
  const { deletePlugin } = useDeletePlugin(id);

  const [isEditPluginModalOpen, setIsEditPluginModalOpen] = useState(false);
  const [isDeletePluginModalOpen, setIsDeletePluginModalOpen] = useState(false);

  const handleEditPluginPress = useCallback(() => {
    setIsEditPluginModalOpen(true);
  }, []);

  const handleEditPluginModalClose = useCallback(() => {
    setIsEditPluginModalOpen(false);
  }, []);

  const handleDeletePluginPress = useCallback(() => {
    setIsEditPluginModalOpen(false);
    setIsDeletePluginModalOpen(true);
  }, []);

  const handleDeletePluginModalClose = useCallback(() => {
    setIsDeletePluginModalOpen(false);
  }, []);

  const handleConfirmDeletePlugin = useCallback(() => {
    deletePlugin();
  }, [deletePlugin]);

  return (
    <SettingsCard
      name={name}
      aria-label={translate('EditPluginName', { name })}
      onPress={handleEditPluginPress}
    >
      <SettingsCardStatus
        dot={state === 'loaded' ? 'active' : 'muted'}
        segments={[getPluginStateLabel(state), installedVersion]}
      />

      <div className={settingsCardStyles.labels}>
        <Label dot={false} kind={kinds.DEFAULT} size={sizes.MEDIUM}>
          {unknownSource ? translate('UnknownSource') : sourceName}
        </Label>

        {autoUpdate ? (
          <Label dot={false} kind={kinds.DEFAULT} size={sizes.MEDIUM}>
            {translate('PluginSettingsAutoUpdate')}
          </Label>
        ) : null}

        {updateAvailable && availableVersion ? (
          <Label dot={false} kind={kinds.INFO} size={sizes.MEDIUM}>
            {translate('PluginUpdateAvailable', { version: availableVersion })}
          </Label>
        ) : null}

        {pendingVersion || pendingRemoval ? (
          <Label dot={false} kind={kinds.WARNING} size={sizes.MEDIUM}>
            {translate('PluginPendingRestart')}
          </Label>
        ) : null}

        {rollbackReason ? (
          <Label
            dot={false}
            kind={kinds.WARNING}
            size={sizes.MEDIUM}
            title={rollbackReason}
          >
            {translate('PluginRolledBack')}
          </Label>
        ) : null}

        {updateError ? (
          <Label
            dot={false}
            kind={kinds.DANGER}
            size={sizes.MEDIUM}
            title={updateError}
          >
            {translate('PluginUpdateCheckFailed')}
          </Label>
        ) : null}
      </div>

      <EditPluginModal
        id={id}
        isOpen={isEditPluginModalOpen}
        onModalClose={handleEditPluginModalClose}
        onDeletePluginPress={handleDeletePluginPress}
      />

      <ConfirmModal
        isOpen={isDeletePluginModalOpen}
        kind={kinds.DANGER}
        title={translate('DeletePlugin')}
        message={translate('DeletePluginMessageText', { name })}
        confirmLabel={translate('Delete')}
        onConfirm={handleConfirmDeletePlugin}
        onCancel={handleDeletePluginModalClose}
      />
    </SettingsCard>
  );
}

export default Plugin;
