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
import { usePluginSourceSchema } from '../usePluginSources';
import AddPluginSourceItem from './AddPluginSourceItem';
import styles from './AddPluginSourceModalContent.module.css';

export interface AddPluginSourceModalContentProps {
  onPluginSourceSelect: (selectedSchema: SelectedSchema) => void;
  onModalClose: () => void;
}

function AddPluginSourceModalContent({
  onPluginSourceSelect,
  onModalClose,
}: AddPluginSourceModalContentProps) {
  const { isSchemaLoading, isSchemaFetched, schemaError, schema } =
    usePluginSourceSchema();

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('AddPluginSource')}</ModalHeader>

      <ModalBody>
        {isSchemaLoading && !isSchemaFetched ? <LoadingIndicator /> : null}

        {!isSchemaLoading && !!schemaError ? (
          <Alert kind={kinds.DANGER}>{translate('AddPluginSourceError')}</Alert>
        ) : null}

        {isSchemaFetched && !schemaError ? (
          <div className={styles.pluginSources}>
            {schema.map((pluginSource) => {
              return (
                <AddPluginSourceItem
                  key={pluginSource.implementation}
                  {...pluginSource}
                  implementation={pluginSource.implementation}
                  onPluginSourceSelect={onPluginSourceSelect}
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

export default AddPluginSourceModalContent;
