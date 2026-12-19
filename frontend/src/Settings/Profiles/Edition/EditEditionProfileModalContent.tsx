import React, { useCallback, useEffect } from 'react';
import Alert from 'Components/Alert';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import ModalSection from 'Components/ModalSection';
import Popover from 'Components/Tooltip/Popover';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { icons, inputTypes, kinds } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import EditionProfileItems from './EditionProfileItems';
import useEditionProfileInUse from './useEditionProfileInUse';
import {
  EditionProfileItemModel,
  useManageEditionProfile,
} from './useEditionProfiles';
import styles from './EditEditionProfileModalContent.module.css';

export interface EditEditionProfileModalContentProps {
  id?: number;
  cloneId?: number;
  onDeleteEditionProfilePress?: () => void;
  onModalClose: () => void;
}

function EditEditionProfileModalContent({
  id,
  cloneId,
  onModalClose,
  onDeleteEditionProfilePress,
  ...otherProps
}: EditEditionProfileModalContentProps) {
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
  } = useManageEditionProfile(id, cloneId);

  const { name, items } = item;

  const { seriesCount, importListCount, rootFolderCount } =
    useEditionProfileInUse(id);
  const isInUse =
    seriesCount !== 0 || importListCount !== 0 || rootFolderCount !== 0;

  const wasSaving = usePrevious(isSaving);

  const handleNameChange = useCallback(
    ({ value }: InputChanged<string>) => {
      updateValue('name', value);
    },
    [updateValue]
  );

  const handleItemsChange = useCallback(
    (value: EditionProfileItemModel[]) => {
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
      <ModalHeader subtitle={id ? name.previousValue ?? name.value : undefined}>
        {id ? translate('EditEditionProfile') : translate('AddEditionProfile')}
      </ModalHeader>
      <ModalBody>
        {isSchemaFetched ? null : <LoadingIndicator />}

        {!isSchemaLoading && schemaError ? (
          <Alert kind={kinds.DANGER}>
            {translate('AddEditionProfileError')}
          </Alert>
        ) : null}

        {isSchemaFetched && !schemaError ? (
          <Form
            {...otherProps}
            validationErrors={validationErrors}
            validationWarnings={validationWarnings}
          >
            <FormRow>
              <FormLabel>{translate('Name')}</FormLabel>

              <FormInput
                type={inputTypes.TEXT}
                name="name"
                {...name}
                onChange={handleNameChange}
              />
            </FormRow>

            <ModalSection title={translate('Criteria')}>
              <EditionProfileItems
                items={items.value}
                errors={items.errors}
                warnings={items.warnings}
                onChange={handleItemsChange}
              />
            </ModalSection>
          </Form>
        ) : null}
      </ModalBody>
      <ModalFooter>
        {id ? (
          <div
            className={styles.deleteButtonContainer}
            title={isInUse ? translate('EditionProfileInUse') : undefined}
          >
            <Button
              kind={kinds.DANGER}
              isDisabled={isInUse}
              onPress={onDeleteEditionProfilePress}
            >
              {translate('Delete')}
            </Button>

            {isInUse ? (
              <Popover
                title={translate('EditionProfileUsage')}
                body={
                  <div>
                    {seriesCount ? (
                      <div>
                        {translate('QualityProfileUsedInCountSeries', {
                          count: seriesCount,
                        })}
                      </div>
                    ) : null}
                    {importListCount ? (
                      <div>
                        {translate('QualityProfileUsedInCountImportLists', {
                          count: importListCount,
                        })}
                      </div>
                    ) : null}
                    {rootFolderCount ? (
                      <div>
                        {translate('QualityProfileUsedInCountRootFolders', {
                          count: rootFolderCount,
                        })}
                      </div>
                    ) : null}
                  </div>
                }
                anchor={
                  <Icon
                    className={styles.deleteButtonInfoIcon}
                    name={icons.INFO}
                  />
                }
              />
            ) : null}
          </div>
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

export default EditEditionProfileModalContent;
