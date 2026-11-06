import React, { useCallback, useState } from 'react';
import PageSectionContent from 'Components/Page/PageSectionContent';
import AddCard from 'Components/SettingsCard/AddCard';
import settingsCardStyles from 'Components/SettingsCard/SettingsCard.module.css';
import { SelectedSchema } from 'Settings/useProviderSchema';
import translate from 'Utilities/String/translate';
import { usePluginSources, useSortedPluginSources } from '../usePluginSources';
import AddPluginSourceModal from './AddPluginSourceModal';
import EditPluginSourceModal from './EditPluginSourceModal';
import PluginSource from './PluginSource';

function PluginSources() {
  const { error, isFetching, isFetched } = usePluginSources();
  const items = useSortedPluginSources();

  const [selectedSchema, setSelectedSchema] = useState<
    SelectedSchema | undefined
  >(undefined);

  const [isAddPluginSourceModalOpen, setIsAddPluginSourceModalOpen] =
    useState(false);

  const [isEditPluginSourceModalOpen, setIsEditPluginSourceModalOpen] =
    useState(false);

  const handleAddPluginSourcePress = useCallback(() => {
    setIsAddPluginSourceModalOpen(true);
  }, []);

  const handlePluginSourceSelect = useCallback((selected: SelectedSchema) => {
    setSelectedSchema(selected);
    setIsAddPluginSourceModalOpen(false);
    setIsEditPluginSourceModalOpen(true);
  }, []);

  const handleAddPluginSourceModalClose = useCallback(() => {
    setIsAddPluginSourceModalOpen(false);
  }, []);

  const handleEditPluginSourceModalClose = useCallback(() => {
    setIsEditPluginSourceModalOpen(false);
  }, []);

  return (
    <PageSectionContent
      errorMessage={translate('PluginSourcesLoadError')}
      error={error}
      isFetching={isFetching}
      isPopulated={isFetched}
    >
      <div className={settingsCardStyles.grid}>
        {items.map((item) => (
          <PluginSource key={item.id} {...item} />
        ))}

        <AddCard
          label={translate('AddPluginSource')}
          onPress={handleAddPluginSourcePress}
        />
      </div>

      <AddPluginSourceModal
        isOpen={isAddPluginSourceModalOpen}
        onPluginSourceSelect={handlePluginSourceSelect}
        onModalClose={handleAddPluginSourceModalClose}
      />

      <EditPluginSourceModal
        isOpen={isEditPluginSourceModalOpen}
        selectedSchema={selectedSchema}
        onModalClose={handleEditPluginSourceModalClose}
      />
    </PageSectionContent>
  );
}

export default PluginSources;
