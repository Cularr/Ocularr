import React, { useCallback, useState } from 'react';
import PageSectionContent from 'Components/Page/PageSectionContent';
import AddCard from 'Components/SettingsCard/AddCard';
import settingsCardStyles from 'Components/SettingsCard/SettingsCard.module.css';
import { SelectedSchema } from 'Settings/useProviderSchema';
import translate from 'Utilities/String/translate';
import { useSortedPlugins } from '../usePlugins';
import AddPluginModal from './AddPluginModal';
import EditPluginModal from './EditPluginModal';
import Plugin from './Plugin';

function Plugins() {
  const { isFetching, isFetched, data, error } = useSortedPlugins();

  const [isAddPluginModalOpen, setIsAddPluginModalOpen] = useState(false);
  const [isEditPluginModalOpen, setIsEditPluginModalOpen] = useState(false);

  const [selectedSchema, setSelectedSchema] = useState<
    SelectedSchema | undefined
  >(undefined);

  const handleAddPluginPress = useCallback(() => {
    setIsAddPluginModalOpen(true);
  }, []);

  const handlePluginSelect = useCallback((selected: SelectedSchema) => {
    setSelectedSchema(selected);
    setIsAddPluginModalOpen(false);
    setIsEditPluginModalOpen(true);
  }, []);

  const handleAddPluginModalClose = useCallback(() => {
    setIsAddPluginModalOpen(false);
  }, []);

  const handleEditPluginModalClose = useCallback(() => {
    setIsEditPluginModalOpen(false);
  }, []);

  return (
    <PageSectionContent
      errorMessage={translate('PluginsLoadError')}
      error={error}
      isFetching={isFetching}
      isPopulated={isFetched}
    >
      <div className={settingsCardStyles.grid}>
        {data.map((item) => {
          return <Plugin key={item.id} {...item} />;
        })}

        <AddCard
          label={translate('AddPlugin')}
          onPress={handleAddPluginPress}
        />
      </div>

      <AddPluginModal
        isOpen={isAddPluginModalOpen}
        onPluginSelect={handlePluginSelect}
        onModalClose={handleAddPluginModalClose}
      />

      <EditPluginModal
        isOpen={isEditPluginModalOpen}
        selectedSchema={selectedSchema}
        onModalClose={handleEditPluginModalClose}
      />
    </PageSectionContent>
  );
}

export default Plugins;
