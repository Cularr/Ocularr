import React, { useCallback, useEffect } from 'react';
import Alert from 'Components/Alert';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import ModalSection from 'Components/ModalSection';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { inputTypes, kinds } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import DownloadProtocolItems from './DownloadProtocolItems';
import {
  DelayProfile,
  DelayProfileItem,
  useManageDelayProfile,
} from './useDelayProfiles';
import styles from './EditDelayProfileModalContent.module.css';

export interface EditDelayProfileModalContentProps {
  id?: number;
  onDeleteDelayProfilePress?: () => void;
  onModalClose: () => void;
}

function EditDelayProfileModalContent({
  id,
  onModalClose,
  onDeleteDelayProfilePress,
  ...otherProps
}: EditDelayProfileModalContentProps) {
  const {
    item,
    validationErrors,
    validationWarnings,
    updateValue,
    saveProvider,
    isSaving,
    saveError,
    isSchemaLoading,
    isSchemaFetched,
    schemaError,
  } = useManageDelayProfile(id);

  const {
    items,
    bypassIfHighestQuality,
    bypassIfAboveCustomFormatScore,
    minimumCustomFormatScore,
    tags,
  } = item;

  const wasSaving = usePrevious(isSaving);

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged) => {
      updateValue(
        name as keyof DelayProfile,
        value as DelayProfile[keyof DelayProfile]
      );
    },
    [updateValue]
  );

  const handleItemsChange = useCallback(
    (value: DelayProfileItem[]) => {
      updateValue('items', value);
    },
    [updateValue]
  );

  const handleSavePress = useCallback(() => {
    saveProvider();
  }, [saveProvider]);

  useEffect(() => {
    if (wasSaving && !isSaving && !saveError) {
      onModalClose();
    }
  }, [isSaving, wasSaving, saveError, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {id ? translate('EditDelayProfile') : translate('AddDelayProfile')}
      </ModalHeader>
      <ModalBody>
        {isSchemaFetched ? null : <LoadingIndicator />}

        {!isSchemaLoading && schemaError ? (
          <Alert kind={kinds.DANGER}>{translate('AddDelayProfileError')}</Alert>
        ) : null}

        {isSchemaFetched && !schemaError ? (
          <Form
            {...otherProps}
            validationErrors={validationErrors}
            validationWarnings={validationWarnings}
          >
            <ModalSection title={translate('Protocol')}>
              <DownloadProtocolItems
                items={items.value}
                errors={items.errors}
                warnings={items.warnings}
                onChange={handleItemsChange}
              />
            </ModalSection>

            <ModalSection title={translate('ProfileSectionBypass')}>
              <FormRow>
                <FormLabel>
                  {translate('BypassDelayIfHighestQuality')}
                </FormLabel>
                <FormInputHelpText
                  text={translate('BypassDelayIfHighestQualityHelpText')}
                />
                <FormInput
                  type={inputTypes.CHECK}
                  name="bypassIfHighestQuality"
                  {...bypassIfHighestQuality}
                  onChange={handleInputChange}
                />
              </FormRow>

              <FormRow>
                <FormLabel>
                  {translate('BypassDelayIfAboveCustomFormatScore')}
                </FormLabel>
                <FormInputHelpText
                  text={translate(
                    'BypassDelayIfAboveCustomFormatScoreHelpText'
                  )}
                />
                <FormInput
                  type={inputTypes.CHECK}
                  name="bypassIfAboveCustomFormatScore"
                  {...bypassIfAboveCustomFormatScore}
                  onChange={handleInputChange}
                />
              </FormRow>

              {bypassIfAboveCustomFormatScore.value ? (
                <FormRow>
                  <FormLabel>
                    {translate(
                      'BypassDelayIfAboveCustomFormatScoreMinimumScore'
                    )}
                  </FormLabel>
                  <FormInputHelpText
                    text={translate(
                      'BypassDelayIfAboveCustomFormatScoreMinimumScoreHelpText'
                    )}
                  />
                  <FormInput
                    type={inputTypes.NUMBER}
                    name="minimumCustomFormatScore"
                    {...minimumCustomFormatScore}
                    onChange={handleInputChange}
                  />
                </FormRow>
              ) : null}
            </ModalSection>

            {id === 1 ? (
              <Alert className={styles.intro}>
                {translate('DefaultDelayProfileSeries')}
              </Alert>
            ) : (
              <FormRow>
                <FormLabel>{translate('Tags')}</FormLabel>
                <FormInputHelpText
                  text={translate('DelayProfileSeriesTagsHelpText')}
                />
                <FormInput
                  type={inputTypes.TAG}
                  name="tags"
                  {...tags}
                  onChange={handleInputChange}
                />
              </FormRow>
            )}
          </Form>
        ) : null}
      </ModalBody>
      <ModalFooter>
        {id && id > 1 ? (
          <Button
            className={styles.deleteButton}
            kind={kinds.DANGER}
            onPress={onDeleteDelayProfilePress}
          >
            {translate('Delete')}
          </Button>
        ) : null}

        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <SpinnerErrorButton
          isSpinning={isSaving}
          error={saveError}
          onPress={handleSavePress}
        >
          {translate('Save')}
        </SpinnerErrorButton>
      </ModalFooter>
    </ModalContent>
  );
}

export default EditDelayProfileModalContent;
