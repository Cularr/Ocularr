import React, { useCallback, useState } from 'react';
import Label from 'Components/Label';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import SettingsCard from 'Components/SettingsCard/SettingsCard';
import settingsCardStyles from 'Components/SettingsCard/SettingsCard.module.css';
import SettingsCardStatus, {
  SettingsCardStatusValue,
} from 'Components/SettingsCard/SettingsCardStatus';
import { kinds, sizes } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import { usePluginsData } from '../usePlugins';
import { PluginSourceModel, useDeletePluginSource } from '../usePluginSources';
import EditPluginSourceModal from './EditPluginSourceModal';

function PluginSource({
  id,
  name,
  implementationName,
  pluginOwner,
  pluginName,
  pluginId,
}: PluginSourceModel) {
  const { deletePluginSource } = useDeletePluginSource(id);
  const isInstalled = usePluginsData().some(
    (plugin) => plugin.id === pluginId && !!plugin.installedVersion
  );

  const [isEditPluginSourceModalOpen, setIsEditPluginSourceModalOpen] =
    useState(false);
  const [isDeletePluginSourceModalOpen, setIsDeletePluginSourceModalOpen] =
    useState(false);

  const handleEditPluginSourcePress = useCallback(() => {
    setIsEditPluginSourceModalOpen(true);
  }, []);

  const handleEditPluginSourceModalClose = useCallback(() => {
    setIsEditPluginSourceModalOpen(false);
  }, []);

  const handleDeletePluginSourcePress = useCallback(() => {
    setIsEditPluginSourceModalOpen(false);
    setIsDeletePluginSourceModalOpen(true);
  }, []);

  const handleDeletePluginSourceModalClose = useCallback(() => {
    setIsDeletePluginSourceModalOpen(false);
  }, []);

  const handleConfirmDeletePluginSource = useCallback(() => {
    deletePluginSource();
  }, [deletePluginSource]);

  return (
    <SettingsCard
      name={name}
      aria-label={translate('EditPluginSourceName', { name })}
      onPress={handleEditPluginSourcePress}
    >
      <SettingsCardStatus
        dot={pluginName ? 'active' : 'muted'}
        segments={[
          pluginName ? (
            <SettingsCardStatusValue>
              {pluginOwner}/{pluginName}
            </SettingsCardStatusValue>
          ) : (
            translate('NoPluginFound')
          ),
        ]}
      />

      <div className={settingsCardStyles.labels}>
        <Label dot={false} kind={kinds.DEFAULT} size={sizes.MEDIUM}>
          {implementationName}
        </Label>

        {isInstalled ? (
          <Label dot={false} kind={kinds.SUCCESS} size={sizes.MEDIUM}>
            {translate('Installed')}
          </Label>
        ) : null}
      </div>

      <EditPluginSourceModal
        id={id}
        isOpen={isEditPluginSourceModalOpen}
        onModalClose={handleEditPluginSourceModalClose}
        onDeletePluginSourcePress={handleDeletePluginSourcePress}
      />

      <ConfirmModal
        isOpen={isDeletePluginSourceModalOpen}
        kind={kinds.DANGER}
        title={translate('DeletePluginSource')}
        message={translate('DeletePluginSourceMessageText', { name })}
        confirmLabel={translate('Delete')}
        onConfirm={handleConfirmDeletePluginSource}
        onCancel={handleDeletePluginSourceModalClose}
      />
    </SettingsCard>
  );
}

export default PluginSource;
