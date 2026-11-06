import React, { useCallback, useState } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { inputTypes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import styles from './ManagePluginsEditModalContent.module.css';

interface SavePayload {
  autoUpdate?: boolean;
}

interface ManagePluginsEditModalContentProps {
  pluginIds: number[];
  onSavePress(payload: object): void;
  onModalClose(): void;
}

const NO_CHANGE = 'noChange';

const enableOptions: EnhancedSelectInputValue<string>[] = [
  {
    key: NO_CHANGE,
    get value() {
      return translate('NoChange');
    },
    isDisabled: true,
  },
  {
    key: 'enabled',
    get value() {
      return translate('Enabled');
    },
  },
  {
    key: 'disabled',
    get value() {
      return translate('Disabled');
    },
  },
];

function ManagePluginsEditModalContent(
  props: ManagePluginsEditModalContentProps
) {
  const { pluginIds, onSavePress, onModalClose } = props;

  const [autoUpdate, setAutoUpdate] = useState(NO_CHANGE);

  const save = useCallback(() => {
    let hasChanges = false;
    const payload: SavePayload = {};

    if (autoUpdate !== NO_CHANGE) {
      hasChanges = true;
      payload.autoUpdate = autoUpdate === 'enabled';
    }

    if (hasChanges) {
      onSavePress(payload);
    }

    onModalClose();
  }, [autoUpdate, onSavePress, onModalClose]);

  const onInputChange = useCallback(({ name, value }: InputChanged) => {
    switch (name) {
      case 'autoUpdate':
        setAutoUpdate(value as string);
        break;
      default:
        console.warn(`EditPluginsModalContent Unknown Input: '${name}'`);
    }
  }, []);

  const selectedCount = pluginIds.length;

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('EditSelectedPlugins')}</ModalHeader>
      <ModalBody>
        <FormRow>
          <FormLabel>{translate('PluginSettingsAutoUpdate')}</FormLabel>

          <FormInput
            type={inputTypes.SELECT}
            name="autoUpdate"
            value={autoUpdate}
            values={enableOptions}
            onChange={onInputChange}
          />
        </FormRow>
      </ModalBody>

      <ModalFooter className={styles.modalFooter}>
        <div className={styles.selected}>
          {translate('CountPluginsSelected', {
            count: selectedCount,
          })}
        </div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <Button onPress={save}>{translate('ApplyChanges')}</Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

export default ManagePluginsEditModalContent;
