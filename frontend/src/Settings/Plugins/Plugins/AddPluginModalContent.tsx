import React from 'react';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import { SelectedSchema } from 'Settings/useProviderSchema';
import translate from 'Utilities/String/translate';
import { usePluginSchema } from '../usePlugins';
import AddPluginItem from './AddPluginItem';
import styles from './AddPluginModalContent.module.css';

export interface AddPluginModalContentProps {
  onPluginSelect: (selectedSchema: SelectedSchema) => void;
  onModalClose: () => void;
}

function AddPluginModalContent({
  onPluginSelect,
  onModalClose,
}: AddPluginModalContentProps) {
  const { isSchemaLoading, isSchemaFetched, schemaError, schema } =
    usePluginSchema();

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('AddPlugin')}</ModalHeader>

      <ModalBody>
        {isSchemaLoading && !isSchemaFetched ? <LoadingIndicator /> : null}

        {!isSchemaLoading && !!schemaError ? (
          <Alert kind={kinds.DANGER}>{translate('AddPluginError')}</Alert>
        ) : null}

        {isSchemaFetched && !schemaError && !schema.length ? (
          <Alert kind={kinds.INFO}>{translate('AddPluginSourceFirst')}</Alert>
        ) : null}

        {isSchemaFetched && !schemaError && schema.length ? (
          <div className={styles.plugins}>
            {schema.map((plugin) => {
              return (
                <AddPluginItem
                  key={plugin.implementation}
                  {...plugin}
                  implementation={plugin.implementation}
                  onPluginSelect={onPluginSelect}
                />
              );
            })}
          </div>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default AddPluginModalContent;
