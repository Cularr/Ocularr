import React, { useCallback, useEffect } from 'react';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { inputTypes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import { useManageRootFolder } from './useRootFolders';

export interface EditRootFolderModalContentProps {
  id: number;
  onModalClose: () => void;
}

function EditRootFolderModalContent({
  id,
  onModalClose,
}: EditRootFolderModalContentProps) {
  const {
    item,
    isSaving,
    saveError,
    validationErrors,
    validationWarnings,
    updateValue,
    saveProvider,
  } = useManageRootFolder(id);

  const {
    defaultQualityProfileId,
    defaultEditionProfileId,
    defaultMonitorOption,
    defaultNewItemMonitorOption,
    defaultTags,
  } = item;
  const wasSaving = usePrevious(isSaving);

  const handleInputChange = useCallback(
    (change: InputChanged) => {
      // @ts-expect-error - change is not yet typed
      updateValue(change.name, change.value);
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
      <ModalHeader>{translate('EditRootFolder')}</ModalHeader>

      <ModalBody>
        <Form
          validationErrors={validationErrors}
          validationWarnings={validationWarnings}
        >
          <FormRow>
            <FormInputHelpText text={translate('RootFolderDefaultsHelpText')} />
          </FormRow>

          <FormRow>
            <FormLabel>{translate('Monitor')}</FormLabel>
            <FormInput
              type={inputTypes.MONITOR_WORKS_SELECT}
              name="defaultMonitorOption"
              {...defaultMonitorOption}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow>
            <FormLabel>{translate('MonitorNewItems')}</FormLabel>
            <FormInput
              type={inputTypes.MONITOR_NEW_ITEMS_SELECT}
              name="defaultNewItemMonitorOption"
              {...defaultNewItemMonitorOption}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow>
            <FormLabel>{translate('QualityProfile')}</FormLabel>
            <FormInput
              type={inputTypes.QUALITY_PROFILE_SELECT}
              name="defaultQualityProfileId"
              {...defaultQualityProfileId}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow>
            <FormLabel>{translate('EditionProfile')}</FormLabel>
            <FormInput
              type={inputTypes.EDITION_PROFILE_SELECT}
              name="defaultEditionProfileId"
              {...defaultEditionProfileId}
              onChange={handleInputChange}
            />
          </FormRow>

          <FormRow>
            <FormLabel>{translate('Tags')}</FormLabel>
            <FormInput
              type={inputTypes.TAG}
              name="defaultTags"
              {...defaultTags}
              onChange={handleInputChange}
            />
          </FormRow>
        </Form>
      </ModalBody>

      <ModalFooter>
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

export default EditRootFolderModalContent;
