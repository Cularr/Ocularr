import React, { useCallback } from 'react';
import Alert from 'Components/Alert';
import Form from 'Components/Form/Form';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import SectionHeading from 'Components/SectionHeading';
import { kinds } from 'Helpers/Props';
import {
  MetadataSourceSettingsModel,
  useManageMetadataSourceSettings,
} from 'Settings/MetadataSource/useMetadataSourceSettings';
import settingsStyles from 'Settings/Settings.module.css';
import SettingsPage from 'Settings/SettingsPage';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import Metadatas from './Metadata/Metadatas';
import WriteComicTagsSettings from './WriteComicTagsSettings';

function MetadataSettings() {
  const {
    isFetching,
    isFetched,
    error,
    hasPendingChanges,
    hasSettings,
    settings,
    isSaving,
    validationErrors,
    validationWarnings,
    saveSettings,
    updateSetting,
  } = useManageMetadataSourceSettings();

  const handleInputChange = useCallback(
    (change: InputChanged) => {
      updateSetting(
        change.name as keyof MetadataSourceSettingsModel,
        change.value as MetadataSourceSettingsModel[keyof MetadataSourceSettingsModel]
      );
    },
    [updateSetting]
  );

  const handleSavePress = useCallback(() => {
    saveSettings();
  }, [saveSettings]);

  return (
    <SettingsPage
      title={translate('MetadataSettings')}
      hasPendingChanges={hasPendingChanges}
      isSaving={isSaving}
      onSavePress={handleSavePress}
    >
      <PageContentBody>
        <div className={settingsStyles.section}>
          <PageHeading
            scope={translate('Settings')}
            title={translate('Metadata')}
          />

          {isFetching && !isFetched ? <LoadingIndicator /> : null}

          {!isFetching && error ? (
            <Alert kind={kinds.DANGER}>
              {translate('MetadataSettingsLoadError')}
            </Alert>
          ) : null}

          {hasSettings && isFetched && !error ? (
            <Form
              id="metadataSettings"
              validationErrors={validationErrors}
              validationWarnings={validationWarnings}
            >
              <WriteComicTagsSettings
                writeComicTags={settings.writeComicTags}
                writeComicTagsFormat={settings.writeComicTagsFormat}
                scrubComicTags={settings.scrubComicTags}
                onInputChange={handleInputChange}
              />
            </Form>
          ) : null}

          <div className={settingsStyles.pageSection}>
            <SectionHeading
              title={translate('Metadata')}
              description={translate('MetadataSectionDescription')}
            />

            <Metadatas />
          </div>
        </div>
      </PageContentBody>
    </SettingsPage>
  );
}

export default MetadataSettings;
