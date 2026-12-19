import React, { useCallback, useState } from 'react';
import PageSectionContent from 'Components/Page/PageSectionContent';
import AddCard from 'Components/SettingsCard/AddCard';
import settingsCardStyles from 'Components/SettingsCard/SettingsCard.module.css';
import sortByProp from 'Utilities/Array/sortByProp';
import translate from 'Utilities/String/translate';
import EditEditionProfileModal from './EditEditionProfileModal';
import EditionProfile from './EditionProfile';
import { useEditionProfiles } from './useEditionProfiles';

function EditionProfiles() {
  const { data, error, isFetching, isFetched } = useEditionProfiles();

  const sortedItems = data ? [...data].sort(sortByProp('name')) : [];

  const [isEditionProfileModalOpen, setIsEditionProfileModalOpen] =
    useState(false);
  const [cloneProfileId, setCloneProfileId] = useState<number | null>(null);

  const handleAddEditionProfilePress = useCallback(() => {
    setCloneProfileId(null);
    setIsEditionProfileModalOpen(true);
  }, []);

  const handleAddEditionProfileClosePress = useCallback(() => {
    setCloneProfileId(null);
    setIsEditionProfileModalOpen(false);
  }, []);

  const handleCloneEditionProfilePress = useCallback((id: number) => {
    setCloneProfileId(id);
    setIsEditionProfileModalOpen(true);
  }, []);

  return (
    <PageSectionContent
      errorMessage={translate('EditionProfilesLoadError')}
      error={error}
      isFetching={isFetching}
      isPopulated={isFetched}
    >
      <div className={settingsCardStyles.grid}>
        {sortedItems.map((item) => {
          return (
            <EditionProfile
              key={item.id}
              {...item}
              onCloneEditionProfilePress={handleCloneEditionProfilePress}
            />
          );
        })}

        <AddCard
          label={translate('AddEditionProfile')}
          onPress={handleAddEditionProfilePress}
        />
      </div>

      <EditEditionProfileModal
        isOpen={isEditionProfileModalOpen}
        cloneId={cloneProfileId ?? undefined}
        onModalClose={handleAddEditionProfileClosePress}
      />
    </PageSectionContent>
  );
}

export default EditionProfiles;
